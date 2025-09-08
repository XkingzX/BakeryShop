// Areas/Owner/Models/CategoryViewModel.cs
using System.ComponentModel.DataAnnotations;

namespace BakeryShop.Areas.Owner.Models
{
    public class CategoryViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên danh mục là bắt buộc")]
        [StringLength(50, ErrorMessage = "Tên danh mục không được dài quá 50 ký tự")]
        public string Name { get; set; }

        public string? ImageUrl { get; set; } // Không bắt buộc, sẽ được gán sau khi upload

        [Required(ErrorMessage = "Hình ảnh danh mục là bắt buộc")]
        public IFormFile ImageFile { get; set; }
    }
}