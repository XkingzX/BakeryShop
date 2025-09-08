using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BakeryShop.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }

        [Required]
        public decimal Price { get; set; }

        public string Description { get; set; }

        public string ImageUrl { get; set; }

        [ForeignKey("Category")]
        public int CategoryId { get; set; }
        public Category Category { get; set; }
        public bool IsFeatured { get; set; }
        public DateTime CreatedAt { get; set; }
        public int Stock { get; set; }

        // Navigation properties for Ratings and Comments
        public ICollection<Rating> Ratings { get; set; }

        // Lưu trực tiếp vào database
        public double AverageRating { get; set; } = 0;

        [NotMapped]
        public int RatingCount => Ratings?.Count ?? 0;

        // Lưu trực tiếp vào database
        public int TotalSold { get; set; } = 0;
    }
}