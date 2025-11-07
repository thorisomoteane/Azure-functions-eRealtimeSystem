using Azure.Storage.Queues.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace EcommerceRealtimeSystem.Functions
{
    public class OrderProcessor
    {
        private readonly ILogger<OrderProcessor> _logger;
        private readonly string _sqlConnectionString;

        public OrderProcessor(ILogger<OrderProcessor> logger)
        {
            _logger = logger;
            _sqlConnectionString = Environment.GetEnvironmentVariable("SqlConnectionString")
                ?? throw new InvalidOperationException("SqlConnectionString not configured");
        }

        [Function("OrderProcessor")]
        public async Task Run(
    [QueueTrigger("order-queue", Connection = "AzureWebJobsStorage")] QueueMessage message)
        {
            _logger.LogInformation($"====== STARTING ORDER PROCESSING ======");
            _logger.LogInformation($"Processing order at: {DateTime.UtcNow}");
            _logger.LogInformation($"Message ID: {message.MessageId}");
            _logger.LogInformation($"Message content: {message.MessageText}");

            try
            {
                // Deserialize the order from queue message
                _logger.LogInformation("Attempting to deserialize order...");
                var order = JsonConvert.DeserializeObject<Order>(message.MessageText);

                if (order == null)
                {
                    _logger.LogError("❌ Failed to deserialize order - order is null");
                    return;
                }

                _logger.LogInformation($"✅ Order deserialized successfully. OrderId: {order.OrderId}");

                // Simulate processing time
                _logger.LogInformation("Simulating processing delay...");
                await Task.Delay(100);

                // Update order status in database
                _logger.LogInformation($"Attempting to update database for Order {order.OrderId}...");
                await UpdateOrderStatusAsync(order.OrderId);

                _logger.LogInformation($"✅✅✅ Order {order.OrderId} processed successfully! ✅✅✅");
            }
            catch (JsonException jsonEx)
            {
                _logger.LogError(jsonEx, "❌ JSON DESERIALIZATION ERROR");
                throw;
            }
            catch (SqlException sqlEx)
            {
                _logger.LogError(sqlEx, "❌ SQL DATABASE ERROR");
                _logger.LogError($"SQL Error Number: {sqlEx.Number}");
                _logger.LogError($"SQL Error Message: {sqlEx.Message}");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ UNEXPECTED ERROR processing order");
                _logger.LogError($"Error Type: {ex.GetType().Name}");
                _logger.LogError($"Error Message: {ex.Message}");
                _logger.LogError($"Stack Trace: {ex.StackTrace}");
                throw;
            }
        }

        private async Task UpdateOrderStatusAsync(int orderId)
        {
            try
            {
                _logger.LogInformation($"Opening SQL connection... Connection string starts with: {_sqlConnectionString.Substring(0, 30)}...");

                using var connection = new SqlConnection(_sqlConnectionString);
                await connection.OpenAsync();

                _logger.LogInformation("✅ SQL connection opened successfully!");

                var sql = @"UPDATE Orders 
                   SET Status = @Status, 
                       ProcessedDate = GETUTCDATE()
                   WHERE OrderId = @OrderId";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@OrderId", orderId);
                command.Parameters.AddWithValue("@Status", "Processed");

                _logger.LogInformation($"Executing UPDATE command for OrderId: {orderId}");
                var rowsAffected = await command.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    _logger.LogWarning($"⚠️ Order {orderId} not found in database (0 rows affected)");
                }
                else
                {
                    _logger.LogInformation($"✅ Order {orderId} status updated successfully ({rowsAffected} rows affected)");
                }
            }
            catch (SqlException sqlEx)
            {
                _logger.LogError(sqlEx, $"❌ SQL ERROR updating order {orderId}");
                _logger.LogError($"SQL State: {sqlEx.State}");
                _logger.LogError($"SQL Server: {sqlEx.Server}");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"❌ ERROR updating order status for OrderId: {orderId}");
                throw;
            }
        }
    }
} 