using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Threading.Tasks;
using BakeryShop.Repositories;
using BakeryShop.ViewModels;
using Microsoft.Extensions.Logging;
using BakeryShop.Models;
using BakeryShop.Areas.Owner.Models;
using Microsoft.AspNetCore.Authorization;

namespace BakeryShop.Areas.Owner.Controllers
{
    [Area("Owner")]
    [Authorize(Roles = "Owner")]
    public class ReportController : Controller
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IProductRepository _productRepository;
        private readonly ILogger<ReportController> _logger;

        public ReportController(
            IOrderRepository orderRepository,
            IProductRepository productRepository,
            ILogger<ReportController> logger)
        {
            _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
            _productRepository = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate)
        {
            try
            {
                // Nếu không có ngày được chọn, mặc định là 30 ngày gần nhất
                endDate = endDate ?? DateTime.Now;
                startDate = startDate ?? endDate.Value.AddDays(-30);

                // Lấy tất cả đơn hàng trong khoảng thời gian
                var orders = await _orderRepository.GetOrdersByDateRange(startDate.Value, endDate.Value);

                // Tính toán các chỉ số
                var reportViewModel = new ReportViewModel
                {
                    StartDate = startDate.Value,
                    EndDate = endDate.Value,
                    TotalRevenue = orders.Sum(o => o.TotalAmount),
                    TotalOrders = orders.Count,
                    AverageOrderValue = orders.Any() ? orders.Average(o => o.TotalAmount) : 0
                };

                // Doanh thu theo ngày (dùng để vẽ biểu đồ)
                var dailyRevenue = orders
                    .GroupBy(o => o.OrderDate.Date)
                    .Select(g => new DailyRevenueViewModel
                    {
                        Date = g.Key,
                        Revenue = g.Sum(o => o.TotalAmount)
                    })
                    .OrderBy(dr => dr.Date)
                    .ToList();
                reportViewModel.DailyRevenue = dailyRevenue;

                // Sản phẩm bán chạy nhất
                var topProducts = orders
                    .SelectMany(o => o.OrderItems)
                    .GroupBy(oi => oi.ProductId)
                    .Select(g => new ProductSalesViewModel
                    {
                        ProductId = g.Key,
                        ProductName = _productRepository.GetById(g.Key).Result?.Name ?? "Unknown",
                        TotalQuantity = g.Sum(oi => oi.Quantity),
                        TotalRevenue = g.Sum(oi => oi.Quantity * oi.Price)
                    })
                    .OrderByDescending(ps => ps.TotalRevenue)
                    .Take(5)
                    .ToList();
                reportViewModel.TopProducts = topProducts;

                // Doanh thu từ khách hàng vãng lai và khách hàng đăng nhập
                var guestOrders = orders.Where(o => o.UserId == 0).ToList();
                var registeredOrders = orders.Where(o => o.UserId != 0).ToList();
                reportViewModel.GuestRevenue = guestOrders.Sum(o => o.TotalAmount);
                reportViewModel.RegisteredRevenue = registeredOrders.Sum(o => o.TotalAmount);

                return View(reportViewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo báo cáo doanh thu: {Message}", ex.Message);
                TempData["Error"] = "Lỗi khi tạo báo cáo doanh thu.";
                return View(new ReportViewModel());
            }
        }
    }
}