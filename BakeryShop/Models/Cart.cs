namespace BakeryShop.Models
{
    public class Cart
    {
        public Cart()
        {
            CartItems = new List<CartItem>();
        }

        public int Id { get; set; }
        public int? UserId { get; set; } // Nullable for session-based carts
        public string? SessionId { get; set; } // Nullable for user-based carts
        public List<CartItem> CartItems { get; set; }
    }
}