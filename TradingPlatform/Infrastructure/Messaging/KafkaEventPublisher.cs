using Confluent.Kafka;
using Microsoft.Extensions.Options;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Interfaces;

namespace TradingPlatform.Infrastructure.Messaging
{
    public class KafkaEventPublisher : IEventPublisher, IDisposable
    {
        private readonly IProducer<string, string> _producer;
        private readonly ILogger<KafkaEventPublisher> _logger;

        public KafkaEventPublisher(IOptions<KafkaSettings> kafkaOptions, ILogger<KafkaEventPublisher> logger)
        {
            _logger = logger;
            var config = new ProducerConfig
            {
                BootstrapServers = kafkaOptions.Value.BootstrapServers
            };
            _producer = new ProducerBuilder<string, string>(config).Build();
        }

        public async Task PublishAsync(string topic, string eventType, string payload)
        {
            var message = new Message<string, string> { Key = eventType, Value = payload };
            var result = await _producer.ProduceAsync(topic, message);
            _logger.LogInformation("Event {EventType} published to {Topic} partition {Partition} offset {Offset}",
                eventType, topic, result.Partition, result.Offset);
        }

        public void Dispose() => _producer.Dispose();
    }
}
