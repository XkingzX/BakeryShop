using BakeryShop.Data;
using BakeryShop.Models;
using BakeryShop.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Test.Models;

namespace BakeryShop.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(
            AppDbContext context,
            ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var categories = await _context.Categories.ToListAsync();
                ViewBag.Categories = categories;

                // Lấy danh sách sản phẩm, bao gồm Ratings
                var products = await _context.Products
                    .Include(p => p.Ratings) // Tải Ratings
                    .ToListAsync();

                // Tính TotalSold từ OrderItems và gán vào sản phẩm gốc
                var orderItems = await _context.OrderItems
                    .GroupBy(oi => oi.ProductId)
                    .Select(g => new { ProductId = g.Key, TotalSold = g.Sum(oi => oi.Quantity) })
                    .ToListAsync();

                foreach (var product in products)
                {
                    var orderItem = orderItems.FirstOrDefault(oi => oi.ProductId == product.Id);
                    product.TotalSold = orderItem?.TotalSold ?? 0;
                }

                // Lấy danh sách sản phẩm nổi bật
                var featuredProducts = products
                    .Where(p => p.IsFeatured)
                    .Take(6)
                    .ToList();

                // Lấy danh sách sản phẩm mới nhất
                var latestProducts = products
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(6)
                    .ToList();

                // Lấy danh sách sản phẩm bán chạy nhất (dựa trên TotalSold)
                var bestSellingProducts = products
                    .OrderByDescending(p => p.TotalSold)
                    .Take(6)
                    .ToList();

                // Lấy danh sách sản phẩm đánh giá cao nhất
                var topRatedProducts = products
                    .Where(p => p.Ratings != null && p.Ratings.Any())
                    .OrderByDescending(p => p.AverageRating)
                    .Take(8)
                    .ToList();

                var viewModel = new HomeViewModel
                {
                    FeaturedProducts = featuredProducts,
                    LatestProducts = latestProducts,
                    Categories = categories,
                    BestSellingProducts = bestSellingProducts,
                    TopRatedProducts = topRatedProducts
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải trang chủ: {Message}", ex.Message);

                // Trả về một model tối thiểu nếu có lỗi
                return View(new HomeViewModel
                {
                    FeaturedProducts = new List<Product>(),
                    LatestProducts = new List<Product>(),
                    Categories = await _context.Categories.ToListAsync()
                });
            }
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult Contact()
        {
            return View();
        }
        public async Task<IActionResult> Search(string query)
        {
            try
            {
                // Nếu query rỗng hoặc null, trả về trang tìm kiếm với danh sách rỗng
                if (string.IsNullOrWhiteSpace(query))
                {
                    ViewBag.Query = query;
                    return View(new List<Product>());
                }

                // Tìm kiếm sản phẩm theo tên (không phân biệt hoa thường)
                var products = await _context.Products
                    .Include(p => p.Category)
                    .Where(p => p.Name.ToLower().Contains(query.ToLower()))
                    .ToListAsync();

                ViewBag.Query = query; // Truyền query để hiển thị trên giao diện
                return View(products);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tìm kiếm sản phẩm: {Message}", ex.Message);
                TempData["Error"] = "Có lỗi xảy ra khi tìm kiếm sản phẩm.";
                return View(new List<Product>());
            }
        }

        [HttpPost]
        public IActionResult Contact(string name, string email, string message)
        {
            _logger.LogInformation($"Nhận được tin nhắn từ {name} ({email}): {message}");
            TempData["Success"] = "Cảm ơn bạn đã liên hệ! Chúng tôi sẽ phản hồi sớm nhất có thể.";
            return RedirectToAction("Contact");
        }

        public IActionResult About()
        {
            return View();
        }
    }
}