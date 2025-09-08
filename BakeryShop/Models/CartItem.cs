namespace BakeryShop.Models
{
    public class CartItem
    {
        public int Id { get; set; }
        public int CartId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public string ImageUrl { get; set; } = "/images/default-product.jpg"; // Default value to avoid null issues
        public Cart Cart { get; set; }
        public Product Product { get; set; }
    }
}