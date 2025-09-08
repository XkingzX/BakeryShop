using BakeryShop.ViewModels;
namespace BakeryShop.Models
{
    public interface IOrderRepository
    {
        Task<Order> CreateOrder(int userId, CartViewModel cart);
        Task<Order> GetOrderById(int id);
        Task<List<Order>> GetOrdersByUserId(int userId);
        Task<List<Order>> GetAllOrders(); // Thêm phương thức cho admin
        Task UpdateOrderStatus(int orderId, string status);
        Task<List<Order>> GetOrdersByDateRange(DateTime startDate, DateTime endDate);
    }
}
