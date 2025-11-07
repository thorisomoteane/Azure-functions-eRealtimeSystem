using EcommerceRealtimeSystem.Models;

namespace EcommerceRealtimeSystem.Services
{
    public interface IQueueService
    {
        Task<bool> SendOrderToQueueAsync(Order order);
        Task<int> SendOrdersToQueueAsync(List<Order> orders);
        Task<long?> GetQueueLengthAsync();
    }
}