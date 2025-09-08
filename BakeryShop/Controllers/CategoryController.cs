using Microsoft.AspNetCore.Mvc;
using BakeryShop.Models;
using System.Linq;
using BakeryShop.Data;
using Microsoft.EntityFrameworkCore;

namespace BakeryShop.Controllers
{
    public class CategoryController : Controller
    {
        private readonly AppDbContext _context;

        public CategoryController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> ProductsByCategory(int id)
        {
            // Truy vấn danh sách sản phẩm theo danh mục, bao gồm Ratings
            var products = await _context.Products
                .Include(p => p.Ratings) // Bao gồm Ratings để tính RatingCount
                .Where(p => p.CategoryId == id)
                .ToListAsync();

            // Lấy tên danh mục
            var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id);

            ViewBag.CategoryName = category?.Name ?? "Danh mục không tồn tại";
            return View(products);
        }
    }
}
