using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TradingMessageConsumer;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        services.Configure<KafkaSettings>(context.Configuration.GetSection("Kafka"));
        services.AddHostedService<TradeConsumerService>();
    })
    .Build();

await host.RunAsync();
