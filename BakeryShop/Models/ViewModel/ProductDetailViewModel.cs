using BakeryShop.Models;

namespace BakeryShop.ViewModels
{
    public class ProductDetailViewModel
    {
        public Product Product { get; set; }
        public RatingViewModel RatingViewModel { get; set; }
        public CommentViewModel CommentViewModel { get; set; }
        public IEnumerable<Rating> Ratings { get; set; }
        public bool UserHasPurchased { get; set; }
        public bool UserHasRated { get; set; }
        public int Quantity { get; set; } = 1;
        public IEnumerable<Product> RelatedProducts { get; set; }
    }
}