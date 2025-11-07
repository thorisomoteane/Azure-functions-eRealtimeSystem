using Azure.Storage.Queues;
using EcommerceRealtimeSystem.Models;
using Newtonsoft.Json;

namespace EcommerceRealtimeSystem.Services
{
    public class QueueService : IQueueService
    {
        private readonly QueueClient _queueClient;
        private readonly ILogger<QueueService> _logger;

        public QueueService(IConfiguration configuration, ILogger<QueueService> logger)
        {
            var connectionString = configuration.GetConnectionString("StorageAccount")
                ?? throw new ArgumentNullException("StorageAccount connection string not found");

            var queueName = configuration["QueueName"] ?? "order-queue";

            _queueClient = new QueueClient(connectionString, queueName);
            _queueClient.CreateIfNotExists();

            _logger = logger;
        }

        public async Task<bool> SendOrderToQueueAsync(Order order)
        {
            try
            {
                var messageContent = JsonConvert.SerializeObject(order);
                await _queueClient.SendMessageAsync(messageContent);

                _logger.LogInformation("Order {OrderId} sent to queue", order.OrderId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending order to queue");
                return false;
            }
        }

        public async Task<int> SendOrdersToQueueAsync(List<Order> orders)
        {
            int successCount = 0;

            foreach (var order in orders)
            {
                if (await SendOrderToQueueAsync(order))
                {
                    successCount++;
                }
            }

            return successCount;
        }

        public async Task<long?> GetQueueLengthAsync()
        {
            try
            {
                var properties = await _queueClient.GetPropertiesAsync();
                return properties.Value.ApproximateMessagesCount;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting queue length");
                return null;
            }
        }
    }
}