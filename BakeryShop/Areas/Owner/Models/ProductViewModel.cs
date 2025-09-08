// Areas/Owner/Models/ProductViewModel.cs
using BakeryShop.Models;
using System.ComponentModel.DataAnnotations;

namespace BakeryShop.Areas.Owner.Models
{
    public class ProductViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên sản phẩm là bắt buộc")]
        [StringLength(100, ErrorMessage = "Tên sản phẩm không được dài quá 100 ký tự")]
        public string Name { get; set; }

        public string? Description { get; set; }

        [Required(ErrorMessage = "Giá sản phẩm là bắt buộc")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Giá sản phẩm phải lớn hơn 0")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Số lượng tồn kho là bắt buộc")]
        [Range(0, int.MaxValue, ErrorMessage = "Số lượng tồn kho không được âm")]
        public int Stock { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn danh mục")]
        public int CategoryId { get; set; }

        // Đảm bảo không có [Required] ở đây
        public IFormFile ImageFile { get; set; }

        public string? ImageUrl { get; set; }

        public List<Category> Categories { get; set; } = new List<Category>();

        public bool IsFeatured { get; set; }
    }
}