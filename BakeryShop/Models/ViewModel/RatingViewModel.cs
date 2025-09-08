using System.ComponentModel.DataAnnotations;

namespace BakeryShop.ViewModels
{
    public class RatingViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Điểm đánh giá không được để trống")]
        [Range(1, 5, ErrorMessage = "Điểm đánh giá phải từ 1 đến 5")]
        public int Score { get; set; }

        [Required(ErrorMessage = "Nội dung đánh giá không được để trống")]
        public string Comment { get; set; }

        [Required(ErrorMessage = "ProductId không được để trống")]
        [Range(1, int.MaxValue, ErrorMessage = "ProductId không hợp lệ")]
        public int ProductId { get; set; }

        public bool HasPurchased { get; set; }
        public bool HasRated { get; set; }
    }
}