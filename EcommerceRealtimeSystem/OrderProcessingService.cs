using EcommerceRealtimeSystem.Services;

namespace EcommerceRealtimeSystem
{
    public class OrderProcessingService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<OrderProcessingService> _logger;
        private readonly TimeSpan _checkInterval = TimeSpan.FromSeconds(5);

        public OrderProcessingService(
            IServiceProvider serviceProvider,
            ILogger<OrderProcessingService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Order Processing Service started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessPendingOrdersAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing pending orders");
                }

                await Task.Delay(_checkInterval, stoppingToken);
            }
        }

        private async Task ProcessPendingOrdersAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var databaseService = scope.ServiceProvider.GetRequiredService<IDatabaseService>();

            try
            {
                // Get all pending orders
                var allOrders = await databaseService.GetAllOrdersAsync();
                var pendingOrders = allOrders.Where(o => o.Status == "Pending").ToList();

                if (pendingOrders.Any())
                {
                    _logger.LogInformation($"Found {pendingOrders.Count} pending orders to process");

                    foreach (var order in pendingOrders)
                    {
                        // Check if order is older than 3 seconds (simulate processing delay)
                        if ((DateTime.UtcNow - order.OrderDate).TotalSeconds >= 3)
                        {
                            _logger.LogInformation($"Processing order {order.OrderId}...");

                            // Simulate some processing time
                            await Task.Delay(100);

                            // Update status to Processed
                            await databaseService.UpdateOrderStatusAsync(order.OrderId, "Processed");

                            _logger.LogInformation($"✅ Order {order.OrderId} processed successfully!");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ProcessPendingOrdersAsync");
            }
        }
    }
}