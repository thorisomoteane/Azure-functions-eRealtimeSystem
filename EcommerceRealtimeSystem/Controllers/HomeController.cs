using EcommerceRealtimeSystem.Models;
using EcommerceRealtimeSystem.Services;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace EcommerceRealtimeSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IDatabaseService _databaseService;
        private readonly IQueueService _queueService;

        public HomeController(
            ILogger<HomeController> logger,
            IDatabaseService databaseService,
            IQueueService queueService)
        {
            _logger = logger;
            _databaseService = databaseService;
            _queueService = queueService;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var metrics = await _databaseService.GetDashboardMetricsAsync();
                var queueLength = await _queueService.GetQueueLengthAsync();

                ViewBag.QueueLength = queueLength ?? 0;

                return View(metrics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard");
                ViewBag.Error = "Error loading dashboard data. Please check your connection settings.";
                return View(new DashboardMetrics());
            }
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}