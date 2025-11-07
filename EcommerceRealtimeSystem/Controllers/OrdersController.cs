using EcommerceRealtimeSystem.Models;
using EcommerceRealtimeSystem.Services;
using Microsoft.AspNetCore.Mvc;

namespace EcommerceRealtimeSystem.Controllers
{
    public class OrdersController : Controller
    {
        private readonly IDatabaseService _databaseService;
        private readonly IQueueService _queueService;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(
            IDatabaseService databaseService,
            IQueueService queueService,
            ILogger<OrdersController> logger)
        {
            _databaseService = databaseService;
            _queueService = queueService;
            _logger = logger;
        }

        // GET: Orders
        public async Task<IActionResult> Index()
        {
            try
            {
                var orders = await _databaseService.GetRecentOrdersAsync(100);
                return View(orders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving orders");
                ViewBag.Error = "Error loading orders";
                return View(new List<Order>());
            }
        }

        // GET: Orders/Details/5
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var order = await _databaseService.GetOrderByIdAsync(id);
                if (order == null)
                {
                    return NotFound();
                }
                return View(order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving order details for OrderId: {OrderId}", id);
                return NotFound();
            }
        }

        // GET: Orders/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Orders/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Order order)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    order.OrderDate = DateTime.UtcNow;
                    order.TotalAmount = order.Quantity * order.Price;
                    order.Status = "Pending";

                    var orderId = await _databaseService.CreateOrderAsync(order);
                    order.OrderId = orderId;

                    // Note: Orders are automatically processed by background service
                    _logger.LogInformation($"Order {orderId} created, will be processed automatically");

                    TempData["Success"] = $"Order #{orderId} created successfully and will be processed shortly!";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating order");
                ModelState.AddModelError("", "Error creating order: " + ex.Message);
            }

            return View(order);
        }

        // POST: Orders/CreateQuick
        [HttpPost]
        public async Task<IActionResult> CreateQuick()
        {
            try
            {
                var random = new Random();
                var products = new[]
                {
                    new { Name = "Laptop Pro 15", Price = 1299.99m },
                    new { Name = "Wireless Mouse", Price = 29.99m },
                    new { Name = "Mechanical Keyboard", Price = 89.99m },
                    new { Name = "4K Monitor", Price = 449.99m },
                    new { Name = "USB-C Hub", Price = 49.99m },
                    new { Name = "Webcam HD", Price = 79.99m },
                    new { Name = "Desk Lamp", Price = 39.99m },
                    new { Name = "Ergonomic Chair", Price = 299.99m },
                    new { Name = "Standing Desk", Price = 599.99m },
                    new { Name = "Headphones Pro", Price = 199.99m }
                };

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

                var orderId = await _databaseService.CreateOrderAsync(order);
                order.OrderId = orderId;

                _logger.LogInformation($"Quick order {orderId} created, will be processed automatically");

                return Json(new { success = true, orderId = orderId, message = "Order created and will be processed shortly" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating quick order");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: API endpoint for order count
        [HttpGet]
        public async Task<IActionResult> GetOrderCount()
        {
            try
            {
                var count = await _databaseService.GetOrderCountAsync();
                var queueLength = await _queueService.GetQueueLengthAsync();

                return Json(new
                {
                    success = true,
                    orderCount = count,
                    queueLength = queueLength ?? 0
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting order count");
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}