using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BakeryShop.Models
{
    public class ProductRating
    {
        public int Id { get; set; }
        
        [Required]
        public int ProductId { get; set; }
        public Product Product { get; set; }
        
        [Required]
        public int UserId { get; set; }
        public ApplicationUser User { get; set; }
        
        [Required]
        [Range(1, 5)]
        public int Rating { get; set; }
        
        public string Comment { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        // Reference to the order that contains this product
        // This ensures the user has actually purchased the product
        [Required]
        public int OrderItemId { get; set; }
        public OrderItem OrderItem { get; set; }
    }
}