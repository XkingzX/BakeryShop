// Areas/Owner/Controllers/ProductController.cs
using BakeryShop.Areas.Owner.Models;
using BakeryShop.Data;
using BakeryShop.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Threading.Tasks;

namespace BakeryShop.Areas.Owner.Controllers
{
    [Area("Owner")]
    [Authorize(Roles = "Owner")]
    public class ProductController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public ProductController(AppDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        public async Task<IActionResult> Index()
        {
            var products = await _context.Products
                .Include(p => p.Category)
                .ToListAsync();
            return View(products);
        }

        public IActionResult Create()
        {
            var model = new ProductViewModel
            {
                Categories = _context.Categories.ToList()
            };

            // Kiểm tra xem có danh mục nào không
            if (!model.Categories.Any())
            {
                TempData["Error"] = "Chưa có danh mục nào. Vui lòng thêm danh mục trước khi tạo sản phẩm.";
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Categories = _context.Categories.ToList();
                return View(model);
            }

            var category = await _context.Categories.FindAsync(model.CategoryId);
            if (category == null)
            {
                ModelState.AddModelError("CategoryId", "Danh mục không hợp lệ.");
                model.Categories = _context.Categories.ToList();
                return View(model);
            }

            var product = new Product
            {
                Name = model.Name,
                Description = model.Description,
                Price = model.Price,
                Stock = model.Stock,
                CategoryId = model.CategoryId,
                CreatedAt = DateTime.Now,
                IsFeatured = model.IsFeatured // Gán giá trị IsFeatured từ model
            };

            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                try
                {
                    var uploadsFolder = @"C:\ProductImages";
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    var uniqueFileName = Guid.NewGuid().ToString() + "_" + model.ImageFile.FileName;
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.ImageFile.CopyToAsync(fileStream);
                    }

                    product.ImageUrl = $"/ProductImages/{uniqueFileName}";
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Không thể upload hình ảnh: " + ex.Message);
                    model.Categories = _context.Categories.ToList();
                    return View(model);
                }
            }
            else
            {
                ModelState.AddModelError("ImageFile", "Hình ảnh sản phẩm là bắt buộc.");
                model.Categories = _context.Categories.ToList();
                return View(model);
            }

            _context.Add(product);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Thêm sản phẩm thành công!";
            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            var model = new ProductViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                Stock = product.Stock,
                CategoryId = product.CategoryId,
                ImageUrl = product.ImageUrl,
                IsFeatured = product.IsFeatured, // Truyền giá trị IsFeatured
                Categories = _context.Categories.ToList()
            };

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            // Bỏ qua validation cho ImageFile nếu không có hình ảnh mới
            if (model.ImageFile == null)
            {
                ModelState.Remove("ImageFile"); // Xóa lỗi validation cho ImageFile
            }

            if (ModelState.IsValid)
            {
                var product = await _context.Products.FindAsync(id);
                if (product == null)
                {
                    return NotFound();
                }

                product.Name = model.Name;
                product.Description = model.Description;
                product.Price = model.Price;
                product.Stock = model.Stock;
                product.CategoryId = model.CategoryId;
                product.IsFeatured = model.IsFeatured;

                // Xử lý hình ảnh nếu có file mới được tải lên
                if (model.ImageFile != null && model.ImageFile.Length > 0)
                {
                    // Xóa hình ảnh cũ nếu có
                    if (!string.IsNullOrEmpty(product.ImageUrl))
                    {
                        var oldImagePath = Path.Combine(@"C:\ProductImages", product.ImageUrl.Replace("/ProductImages/", ""));
                        if (System.IO.File.Exists(oldImagePath))
                        {
                            System.IO.File.Delete(oldImagePath);
                        }
                    }

                    // Upload hình ảnh mới
                    var uploadsFolder = @"C:\ProductImages";
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    var uniqueFileName = Guid.NewGuid().ToString() + "_" + model.ImageFile.FileName;
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.ImageFile.CopyToAsync(fileStream);
                    }

                    product.ImageUrl = $"/ProductImages/{uniqueFileName}";
                }
                // Nếu không có hình ảnh mới, giữ nguyên ImageUrl hiện tại

                _context.Update(product);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Cập nhật sản phẩm thành công!";
                return RedirectToAction(nameof(Index));
            }

            // Nếu ModelState không hợp lệ, in lỗi ra để debug
            foreach (var state in ModelState)
            {
                foreach (var error in state.Value.Errors)
                {
                    Console.WriteLine($"Error in {state.Key}: {error.ErrorMessage}");
                }
            }

            model.Categories = _context.Categories.ToList();
            return View(model);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            if (!string.IsNullOrEmpty(product.ImageUrl))
            {
                var imagePath = Path.Combine(@"C:\ProductImages", product.ImageUrl.Replace("/ProductImages/", ""));
                if (System.IO.File.Exists(imagePath))
                {
                    System.IO.File.Delete(imagePath);
                }
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Xóa sản phẩm thành công!";
            return RedirectToAction(nameof(Index));
        }
    }
}