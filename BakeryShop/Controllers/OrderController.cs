using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using BakeryShop.Models;
using BakeryShop.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using BakeryShop.Data;
using BakeryShop.ViewModels;

namespace BakeryShop.Controllers
{
    public class OrderController : Controller
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IRatingRepository _ratingRepository;
        private readonly AppDbContext _context;
        private readonly ILogger<OrderController> _logger;

        public OrderController(
            IOrderRepository orderRepository,
            IRatingRepository ratingRepository,
            AppDbContext context,
            ILogger<OrderController> logger)
        {
            _orderRepository = orderRepository;
            _ratingRepository = ratingRepository;
            _context = context;
            _logger = logger;
        }

        [Authorize]
        public async Task<IActionResult> Index(string status = null, string sortBy = "OrderDate", string sortOrder = "desc")
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
                var ordersQuery = _context.Orders
                    .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                    .Where(o => o.UserId == userId)
                    .AsQueryable();

                // Lọc theo trạng thái
                if (!string.IsNullOrEmpty(status) && status != "All")
                {
                    ordersQuery = ordersQuery.Where(o => o.Status == status);
                }

                // Sắp xếp
                switch (sortBy.ToLower())
                {
                    case "totalamount":
                        ordersQuery = sortOrder.ToLower() == "asc"
                            ? ordersQuery.OrderBy(o => o.TotalAmount)
                            : ordersQuery.OrderByDescending(o => o.TotalAmount);
                        break;
                    case "orderdate":
                    default:
                        ordersQuery = sortOrder.ToLower() == "asc"
                            ? ordersQuery.OrderBy(o => o.OrderDate)
                            : ordersQuery.OrderByDescending(o => o.OrderDate);
                        break;
                }

                var orders = await ordersQuery.ToListAsync();

                // Kiểm tra trạng thái đánh giá cho từng sản phẩm trong đơn hàng
                var orderViewModels = new List<OrderViewModel>();
                foreach (var order in orders)
                {
                    var orderViewModel = new OrderViewModel
                    {
                        Order = order,
                        OrderItemsWithRatingStatus = new List<OrderItemWithRatingStatus>()
                    };

                    if (order.OrderItems != null)
                    {
                        foreach (var item in order.OrderItems)
                        {
                            var hasRated = await _ratingRepository.HasUserRatedProductAsync(userId, item.ProductId);
                            orderViewModel.OrderItemsWithRatingStatus.Add(new OrderItemWithRatingStatus
                            {
                                OrderItem = item,
                                HasRated = hasRated
                            });
                        }
                    }

                    orderViewModels.Add(orderViewModel);
                }

                // Truyền các giá trị lọc và sắp xếp vào ViewBag để giữ trạng thái trong giao diện
                ViewBag.Status = status ?? "All";
                ViewBag.SortBy = sortBy;
                ViewBag.SortOrder = sortOrder;

                return View(orderViewModels);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải danh sách đơn hàng: {Message}", ex.Message);
                TempData["Error"] = "Có lỗi xảy ra khi tải danh sách đơn hàng.";
                return RedirectToAction("Index", "Home");
            }
        }

        [HttpPost]
        public async Task<IActionResult> CancelOrder(int orderId)
        {
            try
            {
                if (!User.Identity.IsAuthenticated)
                {
                    return RedirectToAction("Login", "Account");
                }

                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
                var order = await _orderRepository.GetOrderById(orderId);

                if (order == null)
                {
                    TempData["Error"] = "Không tìm thấy đơn hàng.";
                    return RedirectToAction("Index");
                }

                // Kiểm tra quyền sở hữu
                if (order.UserId != userId)
                {
                    TempData["Error"] = "Bạn không có quyền hủy đơn hàng này.";
                    return RedirectToAction("Index");
                }

                // Chỉ cho phép hủy khi trạng thái là "Pending"
                if (order.Status != "Pending" || order.Status != "Confirmed")
                {
                    TempData["Error"] = "Không thể hủy đơn hàng đã được xác nhận hoặc đang xử lý.";
                    return RedirectToAction("Index");
                }

                // Cập nhật trạng thái thành "Cancelled"
                await _orderRepository.UpdateOrderStatus(orderId, "Cancelled");

                // Hoàn lại tồn kho sản phẩm
                foreach (var item in order.OrderItems)
                {
                    var product = await _context.Products.FindAsync(item.ProductId);
                    if (product != null)
                    {
                        product.Stock += item.Quantity;
                        _context.Entry(product).State = EntityState.Modified;
                    }
                }
                await _context.SaveChangesAsync();

                TempData["Success"] = "Đơn hàng đã được hủy thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi hủy đơn hàng: {Message}", ex.Message);
                TempData["Error"] = "Có lỗi xảy ra khi hủy đơn hàng.";
                return RedirectToAction("Index");
            }
        }

        [Authorize(Roles = "Admin,Owner,Seller")]
        [HttpGet]
        public async Task<IActionResult> AdminOrders()
        {
            try
            {
                var orders = await _orderRepository.GetAllOrders();
                _logger.LogInformation("Tải thành công {Count} đơn hàng cho admin/owner.", orders.Count);
                return View(orders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải danh sách đơn hàng cho admin/owner: {Message}", ex.Message);
                TempData["Error"] = "Có lỗi xảy ra khi tải danh sách đơn hàng.";
                return RedirectToAction("Index", "Home");
            }
        }

        [Authorize]
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var order = await _orderRepository.GetOrderById(id);
                if (order == null)
                {
                    TempData["Error"] = "Không tìm thấy đơn hàng.";
                    return RedirectToAction("Index");
                }

                // Kiểm tra quyền truy cập
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
                var isAdmin = User.IsInRole("Admin");
                var isOwner = User.IsInRole("Owner");
                if (order.UserId != userId && !isAdmin && !isOwner)
                {
                    TempData["Error"] = "Bạn không có quyền xem đơn hàng này.";
                    return RedirectToAction("Index");
                }

                return View(order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải chi tiết đơn hàng: {Message}", ex.Message);
                TempData["Error"] = "Có lỗi xảy ra khi tải chi tiết đơn hàng.";
                return RedirectToAction("Index");
            }
        }
        [Authorize(Roles = "Admin,Owner")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int orderId, string status)
        {
            try
            {
                var validStatuses = new[] { "Pending", "Confirmed", "Shipped", "Delivered" };
                if (!validStatuses.Contains(status))
                {
                    TempData["Error"] = "Trạng thái không hợp lệ.";
                    return RedirectToAction("Details", new { id = orderId });
                }

                var order = await _orderRepository.GetOrderById(orderId);
                if (order == null)
                {
                    TempData["Error"] = "Không tìm thấy đơn hàng.";
                    return RedirectToAction("Details", new { id = orderId });
                }

                // Nếu trạng thái trước đó không phải Delivered và trạng thái mới là Delivered
                if (order.Status != "Delivered" && status == "Delivered")
                {
                    // Cập nhật TotalSold cho các sản phẩm trong đơn hàng
                    foreach (var item in order.OrderItems)
                    {
                        var product = await _context.Products.FindAsync(item.ProductId);
                        if (product != null)
                        {
                            product.TotalSold += item.Quantity;
                        }
                    }
                    await _context.SaveChangesAsync();
                }

                // Cập nhật trạng thái đơn hàng
                await _orderRepository.UpdateOrderStatus(orderId, status);
                TempData["Success"] = "Cập nhật trạng thái đơn hàng thành công!";
                return RedirectToAction("Details", new { id = orderId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật trạng thái đơn hàng: {Message}", ex.Message);
                TempData["Error"] = "Có lỗi xảy ra khi cập nhật trạng thái đơn hàng.";
                return RedirectToAction("Details", new { id = orderId });
            }
        }
    }
}