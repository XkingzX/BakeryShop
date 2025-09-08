using BakeryShop.Data;
using BakeryShop.Models;
using BakeryShop.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace BakeryShop.Controllers
{
    public class SearchController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<SearchController> _logger;

        public SearchController(
            AppDbContext context,
            ILogger<SearchController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index(SearchViewModel model, int page = 1)
        {
            const int pageSize = 12;
            
            // Khởi tạo query
            var query = _context.Products.Include(p => p.Category).Include(p => p.Ratings).AsQueryable();
            
            // Tìm kiếm theo từ khóa
            if (!string.IsNullOrEmpty(model.SearchTerm))
            {
                var searchTerm = model.SearchTerm.ToLower();
                query = query.Where(p => p.Name.ToLower().Contains(searchTerm) || 
                                        p.Description.ToLower().Contains(searchTerm));
            }
            
            // Lọc theo danh mục
            if (model.CategoryId.HasValue && model.CategoryId > 0)
            {
                query = query.Where(p => p.CategoryId == model.CategoryId);
            }
            
            // Lọc theo giá
            if (model.MinPrice.HasValue)
            {
                query = query.Where(p => p.Price >= model.MinPrice);
            }
            
            if (model.MaxPrice.HasValue)
            {
                query = query.Where(p => p.Price <= model.MaxPrice);
            }
            
            // Lọc theo đánh giá
            if (model.MinRating.HasValue)
            {
                query = query.Where(p => p.Ratings.Any() && p.Ratings.Average(r => r.Score) >= model.MinRating);
            }
            
            // Sắp xếp
            switch (model.SortBy)
            {
                case "price_asc":
                    query = query.OrderBy(p => p.Price);
                    break;
                case "price_desc":
                    query = query.OrderByDescending(p => p.Price);
                    break;
                case "newest":
                    query = query.OrderByDescending(p => p.CreatedAt);
                    break;
                case "rating":
                    query = query.OrderByDescending(p => p.Ratings.Any() ? p.Ratings.Average(r => r.Score) : 0);
                    break;
                default:
                    query = query.OrderByDescending(p => p.CreatedAt);
                    break;
            }
            
            // Đếm tổng số sản phẩm thỏa điều kiện
            var totalItems = await query.CountAsync();
            
            // Phân trang
            var products = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            
            // Lấy danh sách danh mục
            var categories = await _context.Categories.ToListAsync();
            
            // Tạo thông tin phân trang
            var paginationInfo = new PaginationInfo
            {
                TotalItems = totalItems,
                ItemsPerPage = pageSize,
                CurrentPage = page
            };
            
            // Cập nhật model
            model.Products = products;
            model.Categories = categories;
            model.PaginationInfo = paginationInfo;
            
            return View(model);
        }
    }
}