using BakeryShop.Data;
using BakeryShop.Models;
using BakeryShop.Repositories;
using BakeryShop.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace BakeryShop.Controllers
{
    public class ProductController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IRatingRepository _ratingRepository;
        private readonly ILogger<ProductController> _logger;

        public ProductController(
            AppDbContext context,
            IRatingRepository ratingRepository,
            ILogger<ProductController> logger)
        {
            _context = context;
            _ratingRepository = ratingRepository;
            _logger = logger;
        }

        public async Task<IActionResult> Index(string sortBy = "")
        {
            var allProductsQuery = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Ratings)
                .AsQueryable();

            // Áp dụng bộ lọc dựa trên sortBy
            switch (sortBy)
            {
                case "priceAsc":
                    allProductsQuery = allProductsQuery.OrderBy(p => p.Price);
                    break;
                case "priceDesc":
                    allProductsQuery = allProductsQuery.OrderByDescending(p => p.Price);
                    break;
                case "totalSold":
                    allProductsQuery = allProductsQuery.OrderByDescending(p => p.TotalSold)
                                                       .ThenByDescending(p => p.AverageRating);
                    break;
                case "rating":
                    allProductsQuery = allProductsQuery.OrderByDescending(p => p.AverageRating)
                                                       .ThenByDescending(p => p.TotalSold);
                    break;
                default:
                    // Mặc định: sắp xếp theo tổng số bán và điểm đánh giá
                    allProductsQuery = allProductsQuery.OrderByDescending(p => p.TotalSold)
                                                       .ThenByDescending(p => p.AverageRating);
                    break;
            }

            var allProducts = await allProductsQuery.ToListAsync();

            var featuredProducts = allProducts
                .Where(p => p.IsFeatured)
                .OrderByDescending(p => p.TotalSold)
                .ThenByDescending(p => p.AverageRating)
                .Take(6)
                .ToList();

            var latestProducts = allProducts
                .OrderByDescending(p => p.CreatedAt)
                .Take(6)
                .ToList();

            var bestSellingProducts = allProducts
                .OrderByDescending(p => p.TotalSold)
                .ThenByDescending(p => p.AverageRating)
                .Take(6)
                .ToList();

            var viewModel = new HomeViewModel
            {
                AllProduct = allProducts,
                Categories = await _context.Categories.ToListAsync(),
                FeaturedProducts = featuredProducts,
                LatestProducts = latestProducts,
                BestSellingProducts = bestSellingProducts
            };

            ViewBag.SortBy = sortBy; // Lưu giá trị sortBy để giữ trạng thái trong view
            return View(viewModel);
        }

        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
            {
                _logger.LogError("Invalid ProductId in Details: {ProductId}", id);
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Ratings).ThenInclude(r => r.User)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                _logger.LogWarning("Product not found for ProductId: {ProductId}", id);
                return NotFound();
            }

            bool userHasPurchased = false;
            bool userHasRated = false;

            if (User.Identity.IsAuthenticated)
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(userIdClaim, out int userId))
                {
                    userHasPurchased = await _ratingRepository.HasUserPurchasedProductAsync(userId, id);
                    userHasRated = await _ratingRepository.HasUserRatedProductAsync(userId, id);
                    ViewBag.HasPurchased = userHasPurchased;
                    ViewBag.HasRated = userHasRated;
                    ViewBag.UserIdDebug = userId;
                }
                else
                {
                    _logger.LogWarning("Không thể xác định UserId từ Claims.");
                    ViewBag.HasPurchased = false;
                    ViewBag.HasRated = false;
                    TempData["Error"] = "Không thể xác định người dùng.";
                }
            }
            else
            {
                ViewBag.HasPurchased = false;
                ViewBag.HasRated = false;
            }

            // Lấy các sản phẩm liên quan theo danh mục, bao gồm thông tin danh mục và đánh giá
            var relatedProducts = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Ratings)
                .Where(p => p.CategoryId == product.CategoryId && p.Id != product.Id)
                .Take(4)
                .ToListAsync();

            var viewModel = new ProductDetailViewModel
            {
                Product = product,
                Ratings = product.Ratings?.OrderByDescending(r => r.CreatedAt).ToList() ?? new List<Rating>(),
                UserHasPurchased = userHasPurchased,
                UserHasRated = userHasRated,
                RatingViewModel = new RatingViewModel
                {
                    ProductId = product.Id,
                    HasPurchased = userHasPurchased,
                    HasRated = userHasRated
                },
                CommentViewModel = new CommentViewModel
                {
                    ProductId = product.Id
                },
                RelatedProducts = relatedProducts // Truyền danh sách sản phẩm liên quan vào ViewModel
            };

            return View(viewModel);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddRating(RatingViewModel model)
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Details", "Product", new { id = model.ProductId }) });
            }

            _logger.LogInformation("AddRating called with ProductId: {ProductId}, Score: {Score}, Comment: {Comment}", model.ProductId, model.Score, model.Comment);

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Vui lòng điền đầy đủ thông tin đánh giá!";
                return RedirectToAction("Details", new { id = model.ProductId });
            }

            if (model.ProductId <= 0)
            {
                _logger.LogError("Invalid ProductId in AddRating: {ProductId}", model.ProductId);
                TempData["Error"] = "Sản phẩm không tồn tại.";
                return RedirectToAction("Index", "Home");
            }

            var product = await _context.Products
                .Include(p => p.Ratings)
                .FirstOrDefaultAsync(p => p.Id == model.ProductId);

            if (product == null)
            {
                _logger.LogError("Product not found for ProductId: {ProductId}", model.ProductId);
                TempData["Error"] = "Sản phẩm không tồn tại.";
                return RedirectToAction("Index", "Home");
            }

            int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            bool hasPurchased = await _ratingRepository.HasUserPurchasedProductAsync(userId, model.ProductId);
            if (!hasPurchased)
            {
                TempData["Error"] = "Bạn cần mua sản phẩm trước khi đánh giá!";
                return RedirectToAction("Details", new { id = model.ProductId });
            }

            bool hasRated = await _ratingRepository.HasUserRatedProductAsync(userId, model.ProductId);
            if (hasRated)
            {
                var existingRating = await _ratingRepository.GetByUserAndProductIdAsync(userId, model.ProductId);
                existingRating.Score = model.Score;
                existingRating.Comment = model.Comment;
                existingRating.CreatedAt = DateTime.UtcNow;

                await _ratingRepository.UpdateAsync(existingRating);
                TempData["Success"] = "Cập nhật đánh giá thành công!";
            }
            else
            {
                var rating = new Rating
                {
                    Score = model.Score,
                    Comment = model.Comment,
                    ProductId = model.ProductId,
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow
                };

                await _ratingRepository.AddAsync(rating);
                TempData["Success"] = "Thêm đánh giá thành công!";
            }

            product.Ratings = await _context.Ratings
                .Where(r => r.ProductId == model.ProductId)
                .ToListAsync();
            product.AverageRating = product.Ratings.Any() ? product.Ratings.Average(r => r.Score) : 0;
            await _context.SaveChangesAsync();

            return RedirectToAction("Details", new { id = model.ProductId });
        }

    }
}