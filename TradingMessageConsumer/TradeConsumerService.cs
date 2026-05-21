using Confluent.Kafka;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace TradingMessageConsumer
{
    public class TradeConsumerService : BackgroundService
    {
        private readonly KafkaSettings _kafka;
        private readonly ILogger<TradeConsumerService> _logger;

        private static readonly TimeSpan[] RetryDelays =
        [
            TimeSpan.FromSeconds(2),
            TimeSpan.FromSeconds(5),
            TimeSpan.FromSeconds(10),
            TimeSpan.FromSeconds(30)
        ];

        public TradeConsumerService(IOptions<KafkaSettings> kafkaOptions, ILogger<TradeConsumerService> logger)
        {
            _kafka = kafkaOptions.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var config = new ConsumerConfig
            {
                BootstrapServers = _kafka.BootstrapServers,
                GroupId = _kafka.GroupId,
                AutoOffsetReset = AutoOffsetReset.Earliest,
                EnableAutoCommit = true
            };

            using var consumer = new ConsumerBuilder<string, string>(config).Build();

            await ConnectWithRetryAsync(consumer, stoppingToken);

            _logger.LogInformation("Trade consumer started, listening on topic '{Topic}'", _kafka.TradesTopic);

            // Consume is a blocking call so we offload it to a thread-pool thread
            await Task.Run(() =>
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        var result = consumer.Consume(stoppingToken);
                        _logger.LogInformation("Trade received | Topic: {Topic} | Offset: {Offset} | Payload: {Payload}",
                            result.Topic, result.Offset, result.Message.Value);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (ConsumeException ex)
                    {
                        _logger.LogError(ex, "Kafka consume error: {Reason}", ex.Error.Reason);
                    }
                }

                consumer.Close();
                _logger.LogInformation("Trade consumer stopped");
            }, stoppingToken);
        }

        private async Task ConnectWithRetryAsync(IConsumer<string, string> consumer, CancellationToken ct)
        {
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    _logger.LogInformation("Subscribing to Kafka topic '{Topic}', attempt {Attempt}", _kafka.TradesTopic, attempt + 1);
                    consumer.Subscribe(_kafka.TradesTopic);

                    // Probe the connection with a short timeout — throws if Kafka is unreachable
                    consumer.Consume(TimeSpan.FromSeconds(3));
                    return;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    var delay = RetryDelays[Math.Min(attempt, RetryDelays.Length - 1)];
                    _logger.LogWarning(ex, "Failed to connect to Kafka on attempt {Attempt}, retrying in {DelaySeconds}s", attempt + 1, delay.TotalSeconds);
                    await Task.Delay(delay, ct);
                }
            }
        }
    }
}
