namespace EcommerceRealtimeSystem.Models
{
    public class LoadTestRequest
    {
        public int NumberOfOrders { get; set; } = 100;
        public int DelayBetweenBatchesMs { get; set; } = 100;
        public int BatchSize { get; set; } = 10;
    }

    public class LoadTestResult
    {
        public bool Success { get; set; }
        public int TotalOrdersGenerated { get; set; }
        public int TotalOrdersSent { get; set; }
        public int FailedOrders { get; set; }
        public double DurationSeconds { get; set; }
        public double OrdersPerSecond { get; set; }
        public string Message { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
    }
}