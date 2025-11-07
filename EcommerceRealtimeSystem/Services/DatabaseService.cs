using EcommerceRealtimeSystem.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace EcommerceRealtimeSystem.Services
{
    public class DatabaseService : IDatabaseService
    {
        private readonly string _connectionString;
        private readonly ILogger<DatabaseService> _logger;

        public DatabaseService(IConfiguration configuration, ILogger<DatabaseService> logger)
        {
            _connectionString = configuration.GetConnectionString("SqlDatabase")
                ?? throw new ArgumentNullException("SqlDatabase connection string not found");
            _logger = logger;
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Database connection test failed");
                return false;
            }
        }

        public async Task<List<Order>> GetRecentOrdersAsync(int count = 50)
        {
            var orders = new List<Order>();

            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var sql = $@"SELECT TOP {count} 
                    OrderId, CustomerId, ProductId, ProductName, 
                    Quantity, Price, TotalAmount, OrderDate, 
                    ProcessedDate, Status
                FROM Orders 
                ORDER BY OrderDate DESC";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    orders.Add(MapOrderFromReader(reader));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting recent orders");
                throw;
            }

            return orders;
        }

        public async Task<List<Order>> GetAllOrdersAsync()
        {
            var orders = new List<Order>();

            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var sql = @"SELECT OrderId, CustomerId, ProductId, ProductName, 
                    Quantity, Price, TotalAmount, OrderDate, 
                    ProcessedDate, Status
                FROM Orders 
                ORDER BY OrderDate DESC";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    orders.Add(MapOrderFromReader(reader));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all orders");
                throw;
            }

            return orders;
        }

        public async Task<Order?> GetOrderByIdAsync(int orderId)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var sql = @"SELECT OrderId, CustomerId, ProductId, ProductName, 
                    Quantity, Price, TotalAmount, OrderDate, 
                    ProcessedDate, Status
                FROM Orders 
                WHERE OrderId = @OrderId";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@OrderId", orderId);

                using var reader = await command.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    return MapOrderFromReader(reader);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting order by ID: {OrderId}", orderId);
                throw;
            }

            return null;
        }

        public async Task<int> CreateOrderAsync(Order order)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var sql = @"INSERT INTO Orders 
                    (CustomerId, ProductId, ProductName, Quantity, Price, TotalAmount, OrderDate, Status)
                OUTPUT INSERTED.OrderId
                VALUES 
                    (@CustomerId, @ProductId, @ProductName, @Quantity, @Price, @TotalAmount, @OrderDate, @Status)";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@CustomerId", order.CustomerId);
                command.Parameters.AddWithValue("@ProductId", order.ProductId);
                command.Parameters.AddWithValue("@ProductName", order.ProductName);
                command.Parameters.AddWithValue("@Quantity", order.Quantity);
                command.Parameters.AddWithValue("@Price", order.Price);
                command.Parameters.AddWithValue("@TotalAmount", order.TotalAmount);
                command.Parameters.AddWithValue("@OrderDate", order.OrderDate);
                command.Parameters.AddWithValue("@Status", order.Status);

                var orderId = await command.ExecuteScalarAsync();
                return Convert.ToInt32(orderId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating order");
                throw;
            }
        }

        public async Task<bool> UpdateOrderStatusAsync(int orderId, string status)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var sql = @"UPDATE Orders 
                    SET Status = @Status, ProcessedDate = GETUTCDATE()
                    WHERE OrderId = @OrderId";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@OrderId", orderId);
                command.Parameters.AddWithValue("@Status", status);

                var rowsAffected = await command.ExecuteNonQueryAsync();
                return rowsAffected > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating order status");
                throw;
            }
        }

        public async Task<DashboardMetrics> GetDashboardMetricsAsync()
        {
            var metrics = new DashboardMetrics();

            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                // Get overall metrics
                var sql = @"
                    SELECT 
                        COUNT(*) as TotalOrders,
                        ISNULL(SUM(TotalAmount), 0) as TotalRevenue,
                        ISNULL(AVG(TotalAmount), 0) as AvgOrderValue
                    FROM Orders 
                    WHERE CAST(OrderDate AS DATE) = CAST(GETUTCDATE() AS DATE);

                    SELECT COUNT(*) FROM Orders 
                    WHERE OrderDate >= DATEADD(HOUR, -1, GETUTCDATE());

                    SELECT COUNT(*) FROM Orders WHERE Status = 'Pending';
                    SELECT COUNT(*) FROM Orders WHERE Status = 'Processed';
                ";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                // First result set - today's metrics
                if (await reader.ReadAsync())
                {
                    metrics.TotalOrdersToday = reader.GetInt32(0);
                    metrics.TotalRevenueToday = reader.GetDecimal(1);
                    metrics.AverageOrderValue = reader.GetDecimal(2);
                }

                // Second result set - last hour
                if (await reader.NextResultAsync() && await reader.ReadAsync())
                {
                    metrics.OrdersLastHour = reader.GetInt32(0);
                }

                // Third result set - pending
                if (await reader.NextResultAsync() && await reader.ReadAsync())
                {
                    metrics.PendingOrders = reader.GetInt32(0);
                }

                // Fourth result set - processed
                if (await reader.NextResultAsync() && await reader.ReadAsync())
                {
                    metrics.ProcessedOrders = reader.GetInt32(0);
                }

                reader.Close();

                // Get hourly trends
                metrics.HourlyTrends = await GetHourlyTrendsAsync(connection);

                // Get top products
                metrics.TopProducts = await GetTopProductsAsync(connection);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting dashboard metrics");
                throw;
            }

            return metrics;
        }

        private async Task<List<HourlyOrderCount>> GetHourlyTrendsAsync(SqlConnection connection)
        {
            var trends = new List<HourlyOrderCount>();

            var sql = @"
                SELECT 
                    DATEPART(HOUR, OrderDate) as Hour,
                    COUNT(*) as OrderCount,
                    SUM(TotalAmount) as Revenue
                FROM Orders
                WHERE OrderDate >= DATEADD(HOUR, -24, GETUTCDATE())
                GROUP BY DATEPART(HOUR, OrderDate)
                ORDER BY Hour";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                trends.Add(new HourlyOrderCount
                {
                    Hour = reader.GetInt32(0).ToString("D2") + ":00",
                    OrderCount = reader.GetInt32(1),
                    Revenue = reader.GetDecimal(2)
                });
            }

            return trends;
        }

        private async Task<List<TopProduct>> GetTopProductsAsync(SqlConnection connection)
        {
            var products = new List<TopProduct>();

            var sql = @"
                SELECT TOP 5
                    ProductName,
                    SUM(Quantity) as TotalQuantity,
                    SUM(TotalAmount) as TotalRevenue,
                    COUNT(*) as OrderCount
                FROM Orders
                WHERE CAST(OrderDate AS DATE) = CAST(GETUTCDATE() AS DATE)
                GROUP BY ProductName
                ORDER BY TotalRevenue DESC";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                products.Add(new TopProduct
                {
                    ProductName = reader.GetString(0),
                    TotalQuantity = reader.GetInt32(1),
                    TotalRevenue = reader.GetDecimal(2),
                    OrderCount = reader.GetInt32(3)
                });
            }

            return products;
        }

        public async Task<int> GetOrderCountAsync()
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var sql = "SELECT COUNT(*) FROM Orders";
                using var command = new SqlCommand(sql, connection);

                var result = await command.ExecuteScalarAsync();
                return Convert.ToInt32(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting order count");
                throw;
            }
        }

        private Order MapOrderFromReader(SqlDataReader reader)
        {
            return new Order
            {
                OrderId = reader.GetInt32(reader.GetOrdinal("OrderId")),
                CustomerId = reader.GetInt32(reader.GetOrdinal("CustomerId")),
                ProductId = reader.GetInt32(reader.GetOrdinal("ProductId")),
                ProductName = reader.GetString(reader.GetOrdinal("ProductName")),
                Quantity = reader.GetInt32(reader.GetOrdinal("Quantity")),
                Price = reader.GetDecimal(reader.GetOrdinal("Price")),
                TotalAmount = reader.GetDecimal(reader.GetOrdinal("TotalAmount")),
                OrderDate = reader.GetDateTime(reader.GetOrdinal("OrderDate")),
                ProcessedDate = reader.IsDBNull(reader.GetOrdinal("ProcessedDate"))
                    ? null
                    : reader.GetDateTime(reader.GetOrdinal("ProcessedDate")),
                Status = reader.GetString(reader.GetOrdinal("Status"))
            };
        }
    }
}