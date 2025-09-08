using BakeryShop.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BakeryShop.ViewModels;

namespace BakeryShop.Models
{
    public class OrderRepository : IOrderRepository
    {
        private readonly AppDbContext _context;
        private readonly ILogger<OrderRepository> _logger;

        public OrderRepository(AppDbContext context, ILogger<OrderRepository> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<Order> CreateOrder(int userId, CartViewModel cart)
        {
            try
            {
                if (cart == null || cart.Items == null || !cart.Items.Any())
                {
                    throw new ArgumentException("Giỏ hàng không hợp lệ.");
                }

                var order = new Order
                {
                    UserId = userId,
                    OrderDate = DateTime.Now,
                    TotalAmount = cart.Items.Sum(item => item.Quantity * (item.Product?.Price ?? 0)),
                    Status = "Pending",
                    OrderItems = new List<OrderItem>()
                };

                foreach (var item in cart.Items)
                {
                    if (item.Product == null)
                    {
                        throw new Exception($"Sản phẩm với ID {item.ProductId} không tồn tại.");
                    }

                    order.OrderItems.Add(new OrderItem
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        Price = item.Product.Price
                    });

                    var product = await _context.Products.FindAsync(item.ProductId);
                    if (product == null)
                    {
                        throw new Exception($"Sản phẩm với ID {item.ProductId} không tồn tại trong kho.");
                    }
                    product.Stock -= item.Quantity;
                    _context.Entry(product).State = EntityState.Modified;
                }

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();
                return order;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo đơn hàng: {Message}", ex.Message);
                throw;
            }
        }
        public async Task<Order> GetOrderById(int id)
        {
            return await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .Include(o => o.User) // Thêm Include để lấy thông tin User
                .FirstOrDefaultAsync(o => o.Id == id)
                ?? throw new ArgumentNullException(nameof(id));
        }

        public async Task<List<Order>> GetOrdersByUserId(int userId)
        {
            return await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .Where(o => o.UserId == userId)
                .ToListAsync();
        }

        public async Task<List<Order>> GetAllOrders()
        {
            return await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .Include(o => o.User)
                .ToListAsync();
        }

        public async Task UpdateOrderStatus(int orderId, string status)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null)
            {
                throw new ArgumentException("Không tìm thấy đơn hàng.");
            }

            order.Status = status;
            await _context.SaveChangesAsync();
        }
        public async Task<List<Order>> GetOrdersByDateRange(DateTime startDate, DateTime endDate)
        {
            return await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate)
                .ToListAsync();
        }
    }
}