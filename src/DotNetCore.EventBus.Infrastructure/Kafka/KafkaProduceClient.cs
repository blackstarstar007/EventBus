// using Confluent.Kafka;
// using DotNetCore.EventBus.Infrastructure.Dto;
// using DotNetCore.EventBus.Infrastructure.Json;
// using DotNetCore.EventBus.Infrastructure.Options;
// using Microsoft.Extensions.Logging;
// using Microsoft.Extensions.Options;

// namespace DotNetCore.EventBus.Infrastructure.Kafka;
// /// <summary>
// /// kafka生产者客户端
// /// </summary>
// public class KafkaProduceClient : IDisposable
// {
//     private readonly ILogger<KafkaProduceClient> _logger;
//     private readonly IOptions<EventbusOptions> _kafkaOptions;
//     private readonly object _producerLock = new();
//     private IProducer<Null, string> _producer;

//     /// <summary>
//     /// 构造函数
//     /// </summary>
//     /// <param name="logger"></param>
//     /// <param name="options"></param>
//     public KafkaProduceClient(ILogger<KafkaProduceClient> logger, IOptions<EventbusOptions> kafkaOptions)
//     {
//         _logger = logger;
//         _kafkaOptions = kafkaOptions;
//     }

//     private IProducer<Null, string> GetProducer()
//     {
//         if (_producer != null)
//             return _producer;

//         lock (_producerLock)
//         {
//             if (_producer == null)
//             {
//                 var config = new ProducerConfig
//                 {
//                     BootstrapServers = _kafkaOptions.Value.BootstrapServers,
//                     QueueBufferingMaxMessages = 10000,
//                     MessageTimeoutMs = 5000,
//                     RequestTimeoutMs = 3000
//                 };
//                 _producer = new ProducerBuilder<Null, string>(config).Build();
//             }
//         }
//         return _producer;
//     }

//     /// <summary>
//     /// 生产消息
//     /// </summary>
//     /// <param name="topic"></param>
//     /// <param name="message"></param>
//     /// <returns></returns>
//     public async Task<bool> Produce(string topic, EventBusPublishRequest request)
//     {
//         try
//         {
//             var value = request.ToJson();
//             var dr = await GetProducer().ProduceAsync(topic, new Message<Null, string> { Value = value });
//             _logger.LogDebug($"【事件总线】，生产消息，Delivered '{dr.Value}' to '{dr.TopicPartitionOffset}'");
//             return true;
//         }
//         catch (ProduceException<Null, string> e)
//         {
//             _logger.LogError(e, $"【事件总线】，Delivery failed: {e.Error.Reason}");
//             return false;
//         }
//         catch (KafkaException e)
//         {
//             _logger.LogError(e, "【事件总线】，生产消息异常");
//             return false;
//         }
//     }

//     public void Dispose()
//     {
//         _producer?.Dispose();
//     }
// }
