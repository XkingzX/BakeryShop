using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BakeryShop.Models
{
    public class Rating
    {
        public int Id { get; set; }
        
        [Required]
        [Range(1, 5)]
        public int Score { get; set; }
        
        public string Comment { get; set; }
        
        public DateTime CreatedAt { get; set; }
        
        [ForeignKey("User")]
        public int UserId { get; set; }
        public ApplicationUser User { get; set; }
        
        [ForeignKey("Product")]
        public int ProductId { get; set; }
        public Product Product { get; set; }
    }
}