using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Web;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using StackExchange.Redis;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Interfaces;
using TradingPlatform.Application.Services;
using TradingPlatform.Application.Validators;
using TradingPlatform.Filters;
using TradingPlatform.Infrastructure.Caching;
using TradingPlatform.Infrastructure.Identity;
using TradingPlatform.Infrastructure.Correlation;
using TradingPlatform.Infrastructure.Database;
using TradingPlatform.Infrastructure.Messaging;
using TradingPlatform.Middleware;
using TradingPlatform.ModelBinders;

namespace TradingPlatform
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            string? devSecretKey = null;
            if (builder.Environment.IsDevelopment())
            {
                devSecretKey = builder.Configuration["DevAuth:SecretKey"]
                    ?? throw new InvalidOperationException("DevAuth:SecretKey is required in Development.");

                builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                    .AddJwtBearer(options =>
                    {
                        options.MapInboundClaims = false;
                        options.TokenValidationParameters = new TokenValidationParameters
                        {
                            ValidateIssuer           = false,
                            ValidateAudience         = false,
                            ValidateLifetime         = true,
                            ValidateIssuerSigningKey = true,
                            IssuerSigningKey         = new SymmetricSecurityKey(
                                Encoding.UTF8.GetBytes(devSecretKey))
                        };
                    });
            }
            else
            {
                builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                    .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"));
            }
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("ClientOnly", policy => policy.RequireClaim("role", "client"));
                options.AddPolicy("ClientsAndAbove", policy => policy.RequireClaim("role", "client", "admin"));
                options.AddPolicy("AdminOnly", policy => policy.RequireClaim("role", "admin"));
            });

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter your JWT token. The 'Bearer ' prefix is added automatically."
                });
                options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });
            });
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ActionLoggingFilter>();
            builder.Services.AddScoped<GlobalExceptionFilter>();
            builder.Services.AddControllers(options =>
            {
                options.ModelBinderProviders.Insert(0, new PaginationParamsModelBinderProvider());
                options.Filters.AddService<ActionLoggingFilter>();
                options.Filters.AddService<GlobalExceptionFilter>();
            });

            builder.Services.AddDbContext<TradingDbContext>(options =>
                options.UseNpgsql(builder.Configuration.GetConnectionString("TradingDb")));

            builder.Services.AddDbContext<ReadOnlyTradingDbContext>(options =>
                options.UseNpgsql(builder.Configuration.GetConnectionString("TradingDbReadOnly"))
                       .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));

            builder.Services.Configure<PaginationSettings>(builder.Configuration.GetSection("Pagination"));
            builder.Services.Configure<TradingSettings>(builder.Configuration.GetSection("Trading"));
            builder.Services.Configure<KafkaSettings>(builder.Configuration.GetSection("Kafka"));
            builder.Services.Configure<CacheSettings>(builder.Configuration.GetSection("Cache"));

            var redisConnection = builder.Configuration["Redis:Connection"]
                ?? throw new InvalidOperationException("Redis:Connection is required.");

            builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
                ConnectionMultiplexer.Connect(redisConnection));

            builder.Services.AddScoped<CorrelationIdContext>();
            builder.Services.AddScoped<ICorrelationIdContext>(sp => sp.GetRequiredService<CorrelationIdContext>());
            builder.Services.AddSingleton<IDistributedLockService, RedisDistributedLockService>();
            builder.Services.AddSingleton<IEventPublisher, KafkaEventPublisher>();
            builder.Services.AddScoped<ICurrentUserContext, CurrentUserContext>();
            builder.Services.AddScoped<IInstrumentQueryService, InstrumentQueryService>();
            builder.Services.AddScoped<IInstrumentCommandService, InstrumentCommandService>();
            builder.Services.AddScoped<ITradeCommandService, TradeCommandService>();
            builder.Services.AddScoped<ITradeQueryService, TradeQueryService>();
            builder.Services.AddScoped<ICacheService, CacheService>();
            builder.Services.AddScoped<IValidator<ExecuteTradeRequest>, ExecuteTradeRequestValidator>();
            builder.Services.AddScoped<IValidator<AddInstrumentRequest>, AddInstrumentRequestValidator>();
            builder.Services.AddHostedService<OutboxProcessor>();

            builder.Services.AddHealthChecks()
                .AddNpgSql(
                    builder.Configuration.GetConnectionString("TradingDb")!,
                    name: "postgres",
                    tags: ["ready"])
                .AddRedis(redisConnection, name: "redis", tags: ["ready"]);

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                scope.ServiceProvider.GetRequiredService<TradingDbContext>().Database.Migrate();
            }

            app.UseSwagger();
            app.UseSwaggerUI();

            app.UseMiddleware<CorrelationIdMiddleware>();
            app.UseHttpsRedirection();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();

            if (app.Environment.IsDevelopment())
            {//Added so that tokens can be generated for testing
                app.MapPost("/dev/token", (string? clientId, string? role) =>
                {
                    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(devSecretKey!));

                    var token = new JwtSecurityToken(
                        claims:
                        [
                            new Claim("clientId", clientId ?? "clientId"),
                            new Claim("role", role ?? "client")
                        ],
                        expires: DateTime.UtcNow.AddHours(8),
                        signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

                    return Results.Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token) });
                })
                .WithSummary("Dev only — generate a signed JWT (role: client | admin)");
            }

            app.MapHealthChecks("/health/live", new HealthCheckOptions
            {
                Predicate = _ => false
            });
            app.MapHealthChecks("/health/ready", new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains("ready")
            });

            app.Run();
        }
    }
}
