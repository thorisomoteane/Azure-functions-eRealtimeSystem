using EcommerceRealtimeSystem.Models;

namespace EcommerceRealtimeSystem.Services
{
    public interface IDatabaseService
    {
        Task<List<Order>> GetRecentOrdersAsync(int count = 50);
        Task<List<Order>> GetAllOrdersAsync();
        Task<Order?> GetOrderByIdAsync(int orderId);
        Task<int> CreateOrderAsync(Order order);
        Task<bool> UpdateOrderStatusAsync(int orderId, string status);
        Task<DashboardMetrics> GetDashboardMetricsAsync();
        Task<int> GetOrderCountAsync();
        Task<bool> TestConnectionAsync();
    }
}