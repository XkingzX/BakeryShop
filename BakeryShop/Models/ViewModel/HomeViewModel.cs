
namespace BakeryShop.Models
{
    public class HomeViewModel
    {
        public List<Product> FeaturedProducts { get; set; }
        public List<Product> LatestProducts { get; set; }
        public List<Category> Categories { get; set; }
        public List<Product> AllProduct { get; set; }
        public IEnumerable<Product> BestSellingProducts { get; set; }

        public IEnumerable<Product> TopRatedProducts { get; set; }
    }
}
