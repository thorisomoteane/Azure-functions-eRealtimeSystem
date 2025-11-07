using EcommerceRealtimeSystem.Models;
using EcommerceRealtimeSystem.Services;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace EcommerceRealtimeSystem.Controllers
{
    public class LoadTestController : Controller
    {
        private readonly IDatabaseService _databaseService;
        private readonly IQueueService _queueService;
        private readonly ILogger<LoadTestController> _logger;

        public LoadTestController(
            IDatabaseService databaseService,
            IQueueService queueService,
            ILogger<LoadTestController> logger)
        {
            _databaseService = databaseService;
            _queueService = queueService;
            _logger = logger;
        }

        // GET: LoadTest
        public IActionResult Index()
        {
            return View(new LoadTestRequest());
        }

        // POST: LoadTest/Run
        [HttpPost]
        public async Task<IActionResult> Run([FromBody] LoadTestRequest request)
        {
            var stopwatch = Stopwatch.StartNew();
            var result = new LoadTestResult
            {
                StartTime = DateTime.UtcNow,
                Success = false
            };

            try
            {
                _logger.LogInformation("Starting load test: {Orders} orders, {BatchSize} batch size",
                    request.NumberOfOrders, request.BatchSize);

                var random = new Random();
                var products = new[]
                {
                    new { Name = "Laptop Pro 15", Price = 1299.99m },
                    new { Name = "Wireless Mouse", Price = 29.99m },
                    new { Name = "Mechanical Keyboard", Price = 89.99m },
                    new { Name = "4K Monitor", Price = 449.99m },
                    new { Name = "USB-C Hub", Price = 49.99m },
                    new { Name = "Webcam HD", Price = 79.99m },
                    new { Name = "Gaming Headset", Price = 129.99m },
                    new { Name = "Desk Lamp LED", Price = 39.99m },
                    new { Name = "Ergonomic Chair", Price = 299.99m },
                    new { Name = "Standing Desk", Price = 599.99m }
                };

                var totalBatches = (int)Math.Ceiling((double)request.NumberOfOrders / request.BatchSize);
                int ordersGenerated = 0;
                int ordersSent = 0;
                int failedOrders = 0;

                for (int batch = 0; batch < totalBatches; batch++)
                {
                    var batchOrders = new List<Order>();
                    var ordersInThisBatch = Math.Min(request.BatchSize,
                        request.NumberOfOrders - ordersGenerated);

                    // Generate batch of orders
                    for (int i = 0; i < ordersInThisBatch; i++)
                    {
                        var product = products[random.Next(products.Length)];
                        var quantity = random.Next(1, 5);

                        var order = new Order
                        {
                            CustomerId = random.Next(1000, 9999),
                            ProductId = random.Next(100, 999),
                            ProductName = product.Name,
                            Quantity = quantity,
                            Price = product.Price,
                            TotalAmount = quantity * product.Price,
                            OrderDate = DateTime.UtcNow,
                            Status = "Pending"
                        };

                        batchOrders.Add(order);
                        ordersGenerated++;
                    }

                    // Create orders in database
                    foreach (var order in batchOrders)
                    {
                        try
                        {
                            var orderId = await _databaseService.CreateOrderAsync(order);
                            order.OrderId = orderId;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Failed to create order in database");
                            failedOrders++;
                        }
                    }

                    // Orders will be processed automatically by background service
                    ordersSent += batchOrders.Count(o => o.OrderId > 0);
                    _logger.LogInformation($"Batch {batch + 1}: {batchOrders.Count} orders created, will be processed automatically");

                    // Delay between batches (except last batch)
                    if (batch < totalBatches - 1 && request.DelayBetweenBatchesMs > 0)
                    {
                        await Task.Delay(request.DelayBetweenBatchesMs);
                    }

                    _logger.LogInformation("Batch {Batch}/{TotalBatches} completed. " +
                        "Generated: {BatchSize} orders",
                        batch + 1, totalBatches, ordersInThisBatch);
                }

                stopwatch.Stop();

                result.Success = true;
                result.TotalOrdersGenerated = ordersGenerated;
                result.TotalOrdersSent = ordersSent;
                result.FailedOrders = failedOrders;
                result.EndTime = DateTime.UtcNow;
                result.DurationSeconds = stopwatch.Elapsed.TotalSeconds;
                result.OrdersPerSecond = ordersGenerated / stopwatch.Elapsed.TotalSeconds;
                result.Message = $"Successfully generated {ordersGenerated} orders " +
                    $"in {stopwatch.Elapsed.TotalSeconds:F2} seconds " +
                    $"({result.OrdersPerSecond:F2} orders/sec)";

                _logger.LogInformation("Load test completed: {Result}", result.Message);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(ex, "Load test failed");

                result.Success = false;
                result.EndTime = DateTime.UtcNow;
                result.DurationSeconds = stopwatch.Elapsed.TotalSeconds;
                result.Message = $"Load test failed: {ex.Message}";
            }

            return Json(result);
        }

        // GET: LoadTest/Status
        [HttpGet]
        public async Task<IActionResult> Status()
        {
            try
            {
                var orderCount = await _databaseService.GetOrderCountAsync();
                var queueLength = await _queueService.GetQueueLengthAsync();

                return Json(new
                {
                    success = true,
                    totalOrders = orderCount,
                    queueLength = queueLength ?? 0,
                    timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting load test status");
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}