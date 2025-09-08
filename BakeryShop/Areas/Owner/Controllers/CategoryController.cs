// Areas/Owner/Controllers/CategoryController.cs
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
    public class CategoryController : Controller
    {
        private readonly AppDbContext _context;

        public CategoryController(AppDbContext context)
        {
            _context = context;
        }

        // Hiển thị danh sách danh mục
        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories
                .Include(c => c.Products)
                .ToListAsync();
            return View(categories);
        }

        // Hiển thị form tạo danh mục
        public IActionResult Create()
        {
            return View();
        }

        // Xử lý tạo danh mục
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CategoryViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Kiểm tra xem tên danh mục đã tồn tại chưa
                if (await _context.Categories.AnyAsync(c => c.Name == model.Name))
                {
                    ModelState.AddModelError("Name", "Tên danh mục đã tồn tại.");
                    return View(model);
                }

                var category = new Category
                {
                    Name = model.Name
                };

                // Xử lý upload hình ảnh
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

                        category.ImageUrl = $"/ProductImages/{uniqueFileName}";
                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("", "Không thể upload hình ảnh: " + ex.Message);
                        return View(model);
                    }
                }
                else
                {
                    ModelState.AddModelError("ImageFile", "Hình ảnh danh mục là bắt buộc.");
                    return View(model);
                }

                _context.Add(category);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Thêm danh mục thành công!";
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        // Hiển thị form chỉnh sửa danh mục
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            var model = new CategoryViewModel
            {
                Id = category.Id,
                Name = category.Name,
                ImageUrl = category.ImageUrl
            };

            return View(model);
        }

        // Xử lý chỉnh sửa danh mục
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CategoryViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var category = await _context.Categories.FindAsync(id);
                if (category == null)
                {
                    return NotFound();
                }

                // Kiểm tra xem tên danh mục đã tồn tại chưa (trừ danh mục hiện tại)
                if (await _context.Categories.AnyAsync(c => c.Name == model.Name && c.Id != id))
                {
                    ModelState.AddModelError("Name", "Tên danh mục đã tồn tại.");
                    return View(model);
                }

                category.Name = model.Name;

                // Xử lý upload hình ảnh mới (nếu có)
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

                        // Xóa hình ảnh cũ nếu có
                        if (!string.IsNullOrEmpty(category.ImageUrl))
                        {
                            var oldImagePath = Path.Combine(uploadsFolder, category.ImageUrl.Replace("/ProductImages/", ""));
                            if (System.IO.File.Exists(oldImagePath))
                            {
                                System.IO.File.Delete(oldImagePath);
                            }
                        }

                        category.ImageUrl = $"/ProductImages/{uniqueFileName}";
                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("", "Không thể upload hình ảnh: " + ex.Message);
                        return View(model);
                    }
                }

                _context.Update(category);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Cập nhật danh mục thành công!";
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        // Hiển thị form xác nhận xóa danh mục
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _context.Categories
                .Include(c => c.Products)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        // Xử lý xóa danh mục
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var category = await _context.Categories
                .Include(c => c.Products)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                return NotFound();
            }

            // Kiểm tra xem danh mục có sản phẩm không
            if (category.Products.Any())
            {
                TempData["Error"] = "Không thể xóa danh mục vì vẫn còn sản phẩm thuộc danh mục này.";
                return RedirectToAction(nameof(Index));
            }

            // Xóa hình ảnh nếu có
            if (!string.IsNullOrEmpty(category.ImageUrl))
            {
                var imagePath = Path.Combine(@"C:\ProductImages", category.ImageUrl.Replace("/ProductImages/", ""));
                if (System.IO.File.Exists(imagePath))
                {
                    System.IO.File.Delete(imagePath);
                }
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Xóa danh mục thành công!";
            return RedirectToAction(nameof(Index));
        }
    }
}