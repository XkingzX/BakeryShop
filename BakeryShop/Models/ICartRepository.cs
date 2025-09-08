using BakeryShop.Models;

namespace BakeryShop.Repositories
{
    public interface ICartRepository
    {
        Task<Cart> GetCartByUserId(int userId);
        Task<Cart> GetCartBySessionId(string sessionId);
        Task<CartItem> GetCartItem(int cartId, int productId);
        Task AddToCart(int userId, int productId, int quantity, string imageUrl);
        Task AddToCart(string sessionId, int productId, int quantity, string imageUrl);
        Task UpdateCartItem(int userId, int productId, int quantity);
        Task UpdateCartItem(string sessionId, int productId, int quantity);
        Task RemoveFromCart(int userId, int productId);
        Task RemoveFromCart(string sessionId, int productId);
        Task ClearCart(int userId);
        Task ClearCart(string sessionId);
        Task MergeCarts(int userId, string sessionId);
    }
}