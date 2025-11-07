namespace EcommerceRealtimeSystem.Models
{
    public class OrderMetrics
    {
        public int MetricId { get; set; }
        public DateTime MetricDate { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal AverageOrderValue { get; set; }
        public int PeakOrdersPerMinute { get; set; }
    }

    public class DashboardMetrics
    {
        public int TotalOrdersToday { get; set; }
        public decimal TotalRevenueToday { get; set; }
        public decimal AverageOrderValue { get; set; }
        public int OrdersLastHour { get; set; }
        public int PendingOrders { get; set; }
        public int ProcessedOrders { get; set; }
        public List<HourlyOrderCount> HourlyTrends { get; set; } = new();
        public List<TopProduct> TopProducts { get; set; } = new();
    }

    public class HourlyOrderCount
    {
        public string Hour { get; set; } = string.Empty;
        public int OrderCount { get; set; }
        public decimal Revenue { get; set; }
    }

    public class TopProduct
    {
        public string ProductName { get; set; } = string.Empty;
        public int TotalQuantity { get; set; }
        public decimal TotalRevenue { get; set; }
        public int OrderCount { get; set; }
    }
}