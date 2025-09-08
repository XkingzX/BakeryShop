using BakeryShop.Data;
using BakeryShop.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BakeryShop.Repositories
{
    public class CartRepository : ICartRepository
    {
        private readonly AppDbContext _context;
        private readonly ILogger<CartRepository> _logger;

        public CartRepository(AppDbContext context, ILogger<CartRepository> logger)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<Cart> GetCartByUserId(int userId)
        {
            return await _context.Carts
                .Include(c => c.CartItems)
                .ThenInclude(ci => ci.Product)
                .FirstOrDefaultAsync(c => c.UserId == userId);
        }

        public async Task<Cart> GetCartBySessionId(string sessionId)
        {
            if (string.IsNullOrEmpty(sessionId))
            {
                _logger.LogWarning("Gọi GetCartBySessionId với sessionId rỗng hoặc null.");
                return null;
            }

            return await _context.Carts
                .Include(c => c.CartItems)
                .ThenInclude(ci => ci.Product)
                .FirstOrDefaultAsync(c => c.SessionId == sessionId);
        }

        public async Task<CartItem> GetCartItem(int cartId, int productId)
        {
            return await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.CartId == cartId && ci.ProductId == productId);
        }

        public async Task AddToCart(int userId, int productId, int quantity, string imageUrl)
        {
            try
            {
                _logger.LogInformation("Thêm sản phẩm {ProductId} với số lượng {Quantity} vào giỏ hàng cho người dùng {UserId}", productId, quantity, userId);

                // Kiểm tra sản phẩm có tồn tại không
                var product = await _context.Products.FindAsync(productId);
                if (product == null)
                {
                    _logger.LogWarning("Sản phẩm {ProductId} không tồn tại trong cơ sở dữ liệu.", productId);
                    throw new Exception($"Sản phẩm với ID {productId} không tồn tại.");
                }

                // Lấy hoặc tạo giỏ hàng
                var cart = await GetCartByUserId(userId);
                if (cart == null)
                {
                    _logger.LogInformation("Không tìm thấy giỏ hàng cho người dùng {UserId}. Tạo giỏ hàng mới.", userId);
                    cart = new Cart
                    {
                        UserId = userId,
                        SessionId = null,
                        CartItems = new List<CartItem>()
                    };
                    _context.Carts.Add(cart);
                    await _context.SaveChangesAsync();
                }

                // Đảm bảo CartItems được khởi tạo
                if (cart.CartItems == null)
                {
                    cart.CartItems = new List<CartItem>();
                }

                // Kiểm tra sản phẩm đã có trong giỏ hàng chưa
                var cartItem = cart.CartItems.FirstOrDefault(ci => ci.ProductId == productId);
                if (cartItem == null)
                {
                    _logger.LogInformation("Sản phẩm {ProductId} chưa có trong giỏ hàng của người dùng {UserId}. Thêm mục mới vào giỏ hàng.", productId, userId);
                    cartItem = new CartItem
                    {
                        CartId = cart.Id,
                        ProductId = productId,
                        Quantity = quantity,
                        ImageUrl = imageUrl ?? "/images/default-product.jpg"
                    };
                    _context.CartItems.Add(cartItem);
                }
                else
                {
                    _logger.LogInformation("Sản phẩm {ProductId} đã có trong giỏ hàng của người dùng {UserId}. Cập nhật số lượng.", productId, userId);
                    cartItem.Quantity += quantity;
                    _context.Entry(cartItem).State = EntityState.Modified;
                }

                await _context.SaveChangesAsync();
                _logger.LogInformation("Đã thêm sản phẩm {ProductId} vào giỏ hàng thành công cho người dùng {UserId}", productId, userId);
            }
            catch (DbUpdateException ex)
            {
                var innerExceptionMessage = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Lỗi cơ sở dữ liệu khi thêm sản phẩm {ProductId} vào giỏ hàng cho người dùng {UserId}: {Message}", productId, userId, innerExceptionMessage);
                throw new Exception($"Lỗi cơ sở dữ liệu khi thêm sản phẩm vào giỏ hàng: {innerExceptionMessage}", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thêm sản phẩm {ProductId} vào giỏ hàng cho người dùng {UserId}: {Message}", productId, userId, ex.Message);
                throw new Exception($"Lỗi khi thêm sản phẩm vào giỏ hàng: {ex.Message}", ex);
            }
        }

        public async Task AddToCart(string sessionId, int productId, int quantity, string imageUrl)
        {
            try
            {
                if (string.IsNullOrEmpty(sessionId))
                    throw new ArgumentNullException(nameof(sessionId), "Session ID không được rỗng hoặc null.");

                _logger.LogInformation("Thêm sản phẩm {ProductId} với số lượng {Quantity} vào giỏ hàng cho phiên {SessionId}", productId, quantity, sessionId);

                // Kiểm tra sản phẩm có tồn tại không
                var product = await _context.Products.FindAsync(productId);
                if (product == null)
                {
                    _logger.LogWarning("Sản phẩm {ProductId} không tồn tại trong cơ sở dữ liệu.", productId);
                    throw new Exception($"Sản phẩm với ID {productId} không tồn tại.");
                }

                // Lấy hoặc tạo giỏ hàng
                var cart = await GetCartBySessionId(sessionId);
                if (cart == null)
                {
                    _logger.LogInformation("Không tìm thấy giỏ hàng cho phiên {SessionId}. Tạo giỏ hàng mới.", sessionId);
                    cart = new Cart
                    {
                        UserId = null,
                        SessionId = sessionId,
                        CartItems = new List<CartItem>()
                    };
                    _context.Carts.Add(cart);
                    await _context.SaveChangesAsync();
                }

                // Đảm bảo CartItems được khởi tạo
                if (cart.CartItems == null)
                {
                    cart.CartItems = new List<CartItem>();
                }

                // Kiểm tra sản phẩm đã có trong giỏ hàng chưa
                var cartItem = cart.CartItems.FirstOrDefault(ci => ci.ProductId == productId);
                if (cartItem == null)
                {
                    _logger.LogInformation("Sản phẩm {ProductId} chưa có trong giỏ hàng của phiên {SessionId}. Thêm mục mới vào giỏ hàng.", productId, sessionId);
                    cartItem = new CartItem
                    {
                        CartId = cart.Id,
                        ProductId = productId,
                        Quantity = quantity,
                        ImageUrl = imageUrl ?? "/images/default-product.jpg"
                    };
                    _context.CartItems.Add(cartItem);
                }
                else
                {
                    _logger.LogInformation("Sản phẩm {ProductId} đã có trong giỏ hàng của phiên {SessionId}. Cập nhật số lượng.", productId, sessionId);
                    cartItem.Quantity += quantity;
                    _context.Entry(cartItem).State = EntityState.Modified;
                }

                await _context.SaveChangesAsync();
                _logger.LogInformation("Đã thêm sản phẩm {ProductId} vào giỏ hàng thành công cho phiên {SessionId}", productId, sessionId);
            }
            catch (DbUpdateException ex)
            {
                var innerExceptionMessage = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Lỗi cơ sở dữ liệu khi thêm sản phẩm {ProductId} vào giỏ hàng cho phiên {SessionId}: {Message}", productId, sessionId, innerExceptionMessage);
                throw new Exception($"Lỗi cơ sở dữ liệu khi thêm sản phẩm vào giỏ hàng: {innerExceptionMessage}", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thêm sản phẩm {ProductId} vào giỏ hàng cho phiên {SessionId}: {Message}", productId, sessionId, ex.Message);
                throw new Exception($"Lỗi khi thêm sản phẩm vào giỏ hàng: {ex.Message}", ex);
            }
        }

        public async Task UpdateCartItem(int userId, int productId, int quantity)
        {
            try
            {
                var cart = await GetCartByUserId(userId);
                if (cart == null || cart.CartItems == null)
                    throw new Exception("Không tìm thấy giỏ hàng cho người dùng.");

                var cartItem = cart.CartItems.FirstOrDefault(ci => ci.ProductId == productId);
                if (cartItem == null)
                    throw new Exception("Sản phẩm không có trong giỏ hàng.");

                if (quantity <= 0)
                {
                    _context.CartItems.Remove(cartItem);
                }
                else
                {
                    cartItem.Quantity = quantity;
                    _context.Entry(cartItem).State = EntityState.Modified;
                }

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật mục trong giỏ hàng cho người dùng {UserId}, sản phẩm {ProductId}: {Message}", userId, productId, ex.Message);
                throw new Exception($"Lỗi khi cập nhật mục trong giỏ hàng: {ex.Message}", ex);
            }
        }

        public async Task UpdateCartItem(string sessionId, int productId, int quantity)
        {
            try
            {
                var cart = await GetCartBySessionId(sessionId);
                if (cart == null || cart.CartItems == null)
                    throw new Exception("Không tìm thấy giỏ hàng cho phiên.");

                var cartItem = cart.CartItems.FirstOrDefault(ci => ci.ProductId == productId);
                if (cartItem == null)
                    throw new Exception("Sản phẩm không có trong giỏ hàng.");

                if (quantity <= 0)
                {
                    _context.CartItems.Remove(cartItem);
                }
                else
                {
                    cartItem.Quantity = quantity;
                    _context.Entry(cartItem).State = EntityState.Modified;
                }

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật mục trong giỏ hàng cho phiên {SessionId}, sản phẩm {ProductId}: {Message}", sessionId, productId, ex.Message);
                throw new Exception($"Lỗi khi cập nhật mục trong giỏ hàng: {ex.Message}", ex);
            }
        }

        public async Task RemoveFromCart(int userId, int productId)
        {
            try
            {
                var cart = await GetCartByUserId(userId);
                if (cart == null || cart.CartItems == null)
                    throw new Exception("Không tìm thấy giỏ hàng cho người dùng.");

                var cartItem = cart.CartItems.FirstOrDefault(ci => ci.ProductId == productId);
                if (cartItem == null)
                    throw new Exception("Sản phẩm không có trong giỏ hàng.");

                _context.CartItems.Remove(cartItem);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa sản phẩm {ProductId} khỏi giỏ hàng cho người dùng {UserId}: {Message}", productId, userId, ex.Message);
                throw new Exception($"Lỗi khi xóa sản phẩm khỏi giỏ hàng: {ex.Message}", ex);
            }
        }

        public async Task RemoveFromCart(string sessionId, int productId)
        {
            try
            {
                var cart = await GetCartBySessionId(sessionId);
                if (cart == null || cart.CartItems == null)
                    throw new Exception("Không tìm thấy giỏ hàng cho phiên.");

                var cartItem = cart.CartItems.FirstOrDefault(ci => ci.ProductId == productId);
                if (cartItem == null)
                    throw new Exception("Sản phẩm không có trong giỏ hàng.");

                _context.CartItems.Remove(cartItem);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa sản phẩm {ProductId} khỏi giỏ hàng cho phiên {SessionId}: {Message}", productId, sessionId, ex.Message);
                throw new Exception($"Lỗi khi xóa sản phẩm khỏi giỏ hàng: {ex.Message}", ex);
            }
        }

        public async Task ClearCart(int userId)
        {
            try
            {
                var cart = await GetCartByUserId(userId);
                if (cart != null && cart.CartItems != null && cart.CartItems.Any())
                {
                    _context.CartItems.RemoveRange(cart.CartItems);
                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa toàn bộ giỏ hàng cho người dùng {UserId}: {Message}", userId, ex.Message);
                throw new Exception($"Lỗi khi xóa toàn bộ giỏ hàng: {ex.Message}", ex);
            }
        }

        public async Task ClearCart(string sessionId)
        {
            try
            {
                var cart = await GetCartBySessionId(sessionId);
                if (cart != null && cart.CartItems != null && cart.CartItems.Any())
                {
                    _context.CartItems.RemoveRange(cart.CartItems);
                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa toàn bộ giỏ hàng cho phiên {SessionId}: {Message}", sessionId, ex.Message);
                throw new Exception($"Lỗi khi xóa toàn bộ giỏ hàng: {ex.Message}", ex);
            }
        }

        public async Task MergeCarts(int userId, string sessionId)
        {
            try
            {
                if (string.IsNullOrEmpty(sessionId))
                {
                    _logger.LogInformation("Không có sessionId để hợp nhất giỏ hàng cho người dùng {UserId}. Bỏ qua hợp nhất.", userId);
                    return;
                }

                var sessionCart = await GetCartBySessionId(sessionId);
                if (sessionCart == null || sessionCart.CartItems == null || !sessionCart.CartItems.Any())
                {
                    _logger.LogInformation("Không tìm thấy giỏ hàng phiên {SessionId} để hợp nhất cho người dùng {UserId}.", sessionId, userId);
                    return;
                }

                var userCart = await GetCartByUserId(userId);
                if (userCart == null)
                {
                    _logger.LogInformation("Tạo giỏ hàng mới cho người dùng {UserId} để hợp nhất giỏ hàng phiên {SessionId}.", userId, sessionId);
                    userCart = new Cart
                    {
                        UserId = userId,
                        SessionId = null,
                        CartItems = new List<CartItem>()
                    };
                    _context.Carts.Add(userCart);
                    await _context.SaveChangesAsync();
                }

                foreach (var sessionItem in sessionCart.CartItems)
                {
                    var existingItem = userCart.CartItems?.FirstOrDefault(ci => ci.ProductId == sessionItem.ProductId);
                    if (existingItem == null)
                    {
                        var newItem = new CartItem
                        {
                            CartId = userCart.Id,
                            ProductId = sessionItem.ProductId,
                            Quantity = sessionItem.Quantity,
                            ImageUrl = sessionItem.ImageUrl
                        };
                        _context.CartItems.Add(newItem);
                    }
                    else
                    {
                        existingItem.Quantity += sessionItem.Quantity;
                        _context.Entry(existingItem).State = EntityState.Modified;
                    }
                }

                _context.CartItems.RemoveRange(sessionCart.CartItems);
                _context.Carts.Remove(sessionCart);
                await _context.SaveChangesAsync();
                _logger.LogInformation("Đã hợp nhất giỏ hàng phiên {SessionId} vào giỏ hàng người dùng {UserId} thành công.", sessionId, userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi hợp nhất giỏ hàng cho người dùng {UserId} với phiên {SessionId}: {Message}", userId, sessionId, ex.Message);
                throw new Exception($"Lỗi khi hợp nhất giỏ hàng: {ex.Message}", ex);
            }
        }
    }
}