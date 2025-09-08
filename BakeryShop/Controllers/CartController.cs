using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using BakeryShop.Models;
using BakeryShop.Repositories;
using BakeryShop.ViewModels;
using BakeryShop.Services;
using BakeryShop.Utilities;

namespace BakeryShop.Controllers
{
    public class CartController : Controller
    {
        private readonly ICartRepository _cartRepository;
        private readonly IProductRepository _productRepository;
        private readonly IOrderRepository _orderRepository;
        private readonly IVoucherRepository _voucherRepository; // Thêm IVoucherRepository
        private readonly PaymentService _paymentService;
        private readonly ILogger<CartController> _logger;
        private const string SessionIdKey = "CartSessionId";

        public CartController(
            ICartRepository cartRepository,
            IProductRepository productRepository,
            IOrderRepository orderRepository,
            IVoucherRepository voucherRepository, // Thêm vào constructor
            PaymentService paymentService,
            ILogger<CartController> logger)
        {
            _cartRepository = cartRepository ?? throw new ArgumentNullException(nameof(cartRepository));
            _productRepository = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
            _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
            _voucherRepository = voucherRepository ?? throw new ArgumentNullException(nameof(voucherRepository));
            _paymentService = paymentService ?? throw new ArgumentNullException(nameof(paymentService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        private string GetOrCreateSessionId()
        {
            var sessionId = HttpContext.Session.GetString(SessionIdKey);
            if (string.IsNullOrEmpty(sessionId))
            {
                sessionId = Guid.NewGuid().ToString();
                HttpContext.Session.SetString(SessionIdKey, sessionId);
                _logger.LogInformation("Tạo mới SessionId: {SessionId}", sessionId);
            }
            return sessionId;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                CartViewModel cartViewModel;

                if (User.Identity.IsAuthenticated)
                {
                    var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                    {
                        _logger.LogError("Người dùng đã xác thực nhưng không tìm thấy hoặc không hợp lệ UserId trong claims.");
                        TempData["Error"] = "Không thể tải giỏ hàng: Lỗi xác thực người dùng.";
                        return View(new CartViewModel());
                    }

                    var cart = await _cartRepository.GetCartByUserId(userId);
                    if (cart == null || cart.CartItems == null || !cart.CartItems.Any())
                    {
                        ViewBag.Message = "Giỏ hàng của bạn trống!";
                        return View(new CartViewModel());
                    }

                    cartViewModel = new CartViewModel
                    {
                        Items = cart.CartItems.Select(ci => new CartItemViewModel
                        {
                            ProductId = ci.ProductId,
                            Quantity = ci.Quantity,
                            ImageUrl = ci.ImageUrl,
                            Product = ci.Product
                        }).ToList()
                    };
                }
                else
                {
                    var sessionId = GetOrCreateSessionId();
                    var cart = await _cartRepository.GetCartBySessionId(sessionId);
                    if (cart == null || cart.CartItems == null || !cart.CartItems.Any())
                    {
                        ViewBag.Message = "Giỏ hàng của bạn trống!";
                        return View(new CartViewModel());
                    }

                    cartViewModel = new CartViewModel
                    {
                        Items = cart.CartItems.Select(ci => new CartItemViewModel
                        {
                            ProductId = ci.ProductId,
                            Quantity = ci.Quantity,
                            ImageUrl = ci.ImageUrl,
                            Product = ci.Product
                        }).ToList()
                    };
                }

                // Truyền thêm thông tin để hiển thị trong view
                ViewBag.Subtotal = cartViewModel.Subtotal;
                ViewBag.ShippingFee = cartViewModel.ShippingFee;
                ViewBag.Discount = cartViewModel.Discount;
                ViewBag.TotalAmount = cartViewModel.TotalAmount;

                return View(cartViewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải giỏ hàng: {Message}", ex.Message);
                TempData["Error"] = $"Lỗi khi tải giỏ hàng: {ex.Message}";
                return View(new CartViewModel());
            }
        }

        [HttpPost]
        public async Task<IActionResult> AddToCart(int productId, int quantity, string size, string imageUrl)
        {
            try
            {
                _logger.LogInformation("Gọi AddToCart với ProductId: {ProductId}, Số lượng: {Quantity}", productId, quantity);

                var product = await _productRepository.GetById(productId);
                if (product == null)
                {
                    _logger.LogWarning("Sản phẩm {ProductId} không tồn tại.", productId);
                    return Json(new { success = false, message = "Sản phẩm không tồn tại." });
                }

                if (product.Stock < quantity)
                {
                    _logger.LogWarning("Số lượng yêu cầu {Quantity} cho sản phẩm {ProductId} vượt quá số lượng tồn kho {Stock}.", quantity, productId, product.Stock);
                    return Json(new { success = false, message = $"Chỉ còn {product.Stock} sản phẩm này trong kho." });
                }

                if (User.Identity.IsAuthenticated)
                {
                    var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                    {
                        _logger.LogError("Người dùng đã xác thực nhưng không tìm thấy hoặc không hợp lệ UserId trong claims.");
                        return Json(new { success = false, message = "Không thể thêm vào giỏ hàng: Lỗi xác thực người dùng." });
                    }

                    await _cartRepository.AddToCart(userId, productId, quantity, imageUrl);
                    return Json(new { success = true, message = "Đã thêm sản phẩm vào giỏ hàng thành công!" });
                }
                else
                {
                    var sessionId = GetOrCreateSessionId();
                    await _cartRepository.AddToCart(sessionId, productId, quantity, imageUrl);
                    return Json(new { success = true, message = "Đã thêm sản phẩm vào giỏ hàng thành công!" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thêm sản phẩm {ProductId} vào giỏ hàng: {Message}", productId, ex.Message);
                return Json(new { success = false, message = $"Lỗi khi thêm sản phẩm vào giỏ hàng: {ex.Message}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(int productId, int quantity)
        {
            try
            {
                var product = await _productRepository.GetById(productId);
                if (product == null || quantity > product.Stock)
                {
                    _logger.LogWarning("Sản phẩm {ProductId} không tồn tại hoặc số lượng {Quantity} vượt quá tồn kho {Stock}.", productId, quantity, product?.Stock ?? 0);
                    TempData["Error"] = "Sản phẩm không tồn tại hoặc số lượng vượt quá tồn kho.";
                    return RedirectToAction("Index");
                }

                if (User.Identity.IsAuthenticated)
                {
                    var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                    {
                        _logger.LogError("Người dùng đã xác thực nhưng không tìm thấy hoặc không hợp lệ UserId trong claims.");
                        TempData["Error"] = "Không thể cập nhật giỏ hàng: Lỗi xác thực người dùng.";
                        return RedirectToAction("Index");
                    }

                    await _cartRepository.UpdateCartItem(userId, productId, quantity);
                    TempData["Success"] = "Cập nhật số lượng thành công!";
                }
                else
                {
                    var sessionId = GetOrCreateSessionId();
                    await _cartRepository.UpdateCartItem(sessionId, productId, quantity);
                    TempData["Success"] = "Cập nhật số lượng thành công!";
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật số lượng cho sản phẩm {ProductId}: {Message}", productId, ex.Message);
                TempData["Error"] = $"Lỗi khi cập nhật số lượng: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> RemoveFromCart(int productId)
        {
            try
            {
                if (User.Identity.IsAuthenticated)
                {
                    var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                    {
                        _logger.LogError("Người dùng đã xác thực nhưng không tìm thấy hoặc không hợp lệ UserId trong claims.");
                        TempData["Error"] = "Không thể xóa khỏi giỏ hàng: Lỗi xác thực người dùng.";
                        return RedirectToAction("Index");
                    }

                    await _cartRepository.RemoveFromCart(userId, productId);
                    TempData["Success"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
                }
                else
                {
                    var sessionId = GetOrCreateSessionId();
                    await _cartRepository.RemoveFromCart(sessionId, productId);
                    TempData["Success"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa sản phẩm {ProductId} khỏi giỏ hàng: {Message}", productId, ex.Message);
                TempData["Error"] = $"Lỗi khi xóa sản phẩm khỏi giỏ hàng: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        public async Task<IActionResult> Checkout()
        {
            try
            {
                if (!User.Identity.IsAuthenticated)
                {
                    TempData["ReturnUrl"] = Url.Action("Checkout", "Cart");
                    return RedirectToAction("Login", "Account");
                }

                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    _logger.LogError("Người dùng đã xác thực nhưng không tìm thấy hoặc không hợp lệ UserId trong claims.");
                    TempData["Error"] = "Không thể tải trang thanh toán: Lỗi xác thực người dùng.";

                    ViewBag.Subtotal = 0;
                    ViewBag.ShippingFee = 0;
                    ViewBag.Discount = 0;
                    ViewBag.TotalAmount = 0;
                    return View(new CartViewModel());
                }

                var cart = await _cartRepository.GetCartByUserId(userId);
                if (cart == null || cart.CartItems == null || !cart.CartItems.Any())
                {
                    TempData["Error"] = "Giỏ hàng của bạn trống.";

                    ViewBag.Subtotal = 0;
                    ViewBag.ShippingFee = 0;
                    ViewBag.Discount = 0;
                    ViewBag.TotalAmount = 0;
                    return View(new CartViewModel());
                }

                var cartViewModel = new CartViewModel
                {
                    Items = cart.CartItems.Select(ci => new CartItemViewModel
                    {
                        ProductId = ci.ProductId,
                        Quantity = ci.Quantity,
                        ImageUrl = ci.ImageUrl,
                        Product = ci.Product
                    }).ToList(),
                    AppliedVoucherCodes = HttpContext.Session.GetObject<List<string>>("AppliedVoucherCodes") ?? new List<string>(),
                    AvailableVouchers = await _voucherRepository.GetAllVouchersAsync() // Lấy danh sách voucher từ cơ sở dữ liệu
                };

                // Gán giá trị cho ViewBag
                ViewBag.Subtotal = cartViewModel.Subtotal;
                ViewBag.ShippingFee = cartViewModel.ShippingFee;
                ViewBag.Discount = cartViewModel.Discount;
                ViewBag.TotalAmount = cartViewModel.TotalAmount;
                ViewBag.AppliedVoucherCodes = cartViewModel.AppliedVoucherCodes;

                return View(cartViewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải trang thanh toán: {Message}", ex.Message);
                TempData["Error"] = $"Lỗi khi tải trang thanh toán: {ex.Message}";

                ViewBag.Subtotal = 0;
                ViewBag.ShippingFee = 0;
                ViewBag.Discount = 0;
                ViewBag.TotalAmount = 0;
                return View(new CartViewModel());
            }
        }
        [HttpPost]
        public async Task<IActionResult> ApplyVoucher(string voucherCode)
        {
            try
            {
                if (!User.Identity.IsAuthenticated)
                {
                    TempData["ReturnUrl"] = Url.Action("Checkout", "Cart");
                    return RedirectToAction("Login", "Account");
                }

                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    TempData["Error"] = "Không thể áp dụng mã voucher: Lỗi xác thực người dùng.";
                    return RedirectToAction("Checkout");
                }

                var cart = await _cartRepository.GetCartByUserId(userId);
                if (cart == null || cart.CartItems == null || !cart.CartItems.Any())
                {
                    TempData["Error"] = "Giỏ hàng của bạn trống.";
                    return RedirectToAction("Checkout");
                }

                var cartViewModel = new CartViewModel
                {
                    Items = cart.CartItems.Select(ci => new CartItemViewModel
                    {
                        ProductId = ci.ProductId,
                        Quantity = ci.Quantity,
                        ImageUrl = ci.ImageUrl,
                        Product = ci.Product
                    }).ToList(),
                    AppliedVoucherCodes = HttpContext.Session.GetObject<List<string>>("AppliedVoucherCodes") ?? new List<string>(),
                    AvailableVouchers = await _voucherRepository.GetAllVouchersAsync() // Lấy danh sách voucher từ cơ sở dữ liệu
                };

                // Kiểm tra mã voucher
                var selectedVoucher = cartViewModel.AvailableVouchers.FirstOrDefault(v => v.Code.ToUpper() == voucherCode?.ToUpper() && v.IsActive);
                if (string.IsNullOrEmpty(voucherCode))
                {
                    ViewBag.VoucherMessage = "Vui lòng nhập mã voucher.";
                    ViewBag.VoucherSuccess = false;
                }
                else if (selectedVoucher == null)
                {
                    ViewBag.VoucherMessage = "Mã voucher không hợp lệ hoặc đã bị vô hiệu hóa.";
                    ViewBag.VoucherSuccess = false;
                }
                else if (cartViewModel.AppliedVoucherCodes.Contains(selectedVoucher.Code))
                {
                    ViewBag.VoucherMessage = "Mã voucher đã được áp dụng.";
                    ViewBag.VoucherSuccess = false;
                }
                else if (cartViewModel.Subtotal < selectedVoucher.MinOrderValue)
                {
                    ViewBag.VoucherMessage = $"Đơn hàng phải trên {selectedVoucher.MinOrderValue.ToString("N0")}đ để áp dụng mã voucher này.";
                    ViewBag.VoucherSuccess = false;
                }
                else
                {
                    // Thêm mã voucher vào danh sách đã áp dụng
                    cartViewModel.AppliedVoucherCodes.Add(selectedVoucher.Code);
                    HttpContext.Session.SetObject("AppliedVoucherCodes", cartViewModel.AppliedVoucherCodes);

                    // Tính giá trị giảm giá để hiển thị thông báo chính xác
                    if (selectedVoucher.Type == VoucherType.Discount)
                    {
                        decimal discountAmount = cartViewModel.Subtotal * (selectedVoucher.DiscountPercentage / 100);
                        if (selectedVoucher.MaxDiscountValue.HasValue && discountAmount > selectedVoucher.MaxDiscountValue.Value)
                        {
                            discountAmount = selectedVoucher.MaxDiscountValue.Value;
                        }
                        ViewBag.VoucherMessage = $"Áp dụng mã voucher thành công! Bạn được giảm {discountAmount.ToString("N0")}đ.";
                    }
                    else
                    {
                        ViewBag.VoucherMessage = "Áp dụng mã voucher thành công! Bạn được miễn phí vận chuyển.";
                    }
                    ViewBag.VoucherSuccess = true;
                }

                // Gán giá trị cho ViewBag
                ViewBag.Subtotal = cartViewModel.Subtotal;
                ViewBag.ShippingFee = cartViewModel.ShippingFee;
                ViewBag.Discount = cartViewModel.Discount;
                ViewBag.TotalAmount = cartViewModel.TotalAmount;
                ViewBag.AppliedVoucherCodes = cartViewModel.AppliedVoucherCodes;

                return View("Checkout", cartViewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi áp dụng mã voucher: {Message}", ex.Message);
                TempData["Error"] = $"Lỗi khi áp dụng mã voucher: {ex.Message}";
                return RedirectToAction("Checkout");
            }
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmCheckout(string fullName, string address, string phone, string paymentMethod)
        {
            try
            {
                // Kiểm tra đăng nhập
                if (!User.Identity.IsAuthenticated)
                {
                    TempData["ReturnUrl"] = Url.Action("Checkout", "Cart");
                    return RedirectToAction("Login", "Account");
                }

                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
                var cart = await _cartRepository.GetCartByUserId(userId);

                // Kiểm tra giỏ hàng
                if (cart == null || cart.CartItems == null || !cart.CartItems.Any())
                {
                    TempData["Error"] = "Giỏ hàng của bạn đang trống!";
                    return RedirectToAction("Index");
                }

                // Kiểm tra tồn kho và dữ liệu sản phẩm
                foreach (var item in cart.CartItems)
                {
                    var product = await _productRepository.GetById(item.ProductId);
                    if (product == null)
                    {
                        TempData["Error"] = $"Sản phẩm với ID {item.ProductId} không tồn tại!";
                        return RedirectToAction("Index");
                    }
                    if (product.Stock < item.Quantity)
                    {
                        TempData["Error"] = $"Sản phẩm '{product.Name}' chỉ còn {product.Stock} trong kho!";
                        return RedirectToAction("Index");
                    }
                    item.Product = product; // Đảm bảo Product được gán
                }

                // Tạo CartViewModel
                var cartViewModel = new CartViewModel
                {
                    Items = cart.CartItems.Select(ci => new CartItemViewModel
                    {
                        ProductId = ci.ProductId,
                        Quantity = ci.Quantity,
                        ImageUrl = ci.ImageUrl,
                        Product = ci.Product
                    }).ToList(),
                    AppliedVoucherCodes = HttpContext.Session.GetObject<List<string>>("AppliedVoucherCodes") ?? new List<string>(),
                    AvailableVouchers = await _voucherRepository.GetAllVouchersAsync()
                };

                // Tính tổng tiền và giảm giá
                decimal subtotal = cartViewModel.Subtotal;
                decimal discount = cartViewModel.Discount;
                decimal totalAmount = cartViewModel.TotalAmount;

                if (totalAmount <= 0)
                {
                    TempData["Error"] = "Tổng tiền không hợp lệ!";
                    return RedirectToAction("Index");
                }

                // Tạo đối tượng thanh toán
                var payment = new Payment
                {
                    Amount = totalAmount,
                    PaymentMethod = paymentMethod,
                    PaymentDate = DateTime.Now
                };

                // Xử lý thanh toán
                Payment processedPayment;
                try
                {
                    processedPayment = await _paymentService.ProcessPaymentAsync(payment);
                    _logger.LogInformation("Thanh toán thành công với PaymentId: {PaymentId}", processedPayment.PaymentId);
                }
                catch (Exception paymentEx)
                {
                    _logger.LogError(paymentEx, "Lỗi khi xử lý thanh toán: {Message}", paymentEx.Message);
                    TempData["Error"] = $"Lỗi khi xử lý thanh toán: {paymentEx.Message}";
                    return RedirectToAction("Index");
                }

                // Tạo đơn hàng
                Order order;
                try
                {
                    order = await _orderRepository.CreateOrder(userId, cartViewModel);
                    order.PaymentId = processedPayment.PaymentId;
                    order.AppliedVouchers = System.Text.Json.JsonSerializer.Serialize(cartViewModel.AppliedVoucherCodes); // Lưu danh sách mã voucher
                    await _orderRepository.UpdateOrderStatus(order.Id, "Confirmed");
                }
                catch (Exception orderEx)
                {
                    _logger.LogError(orderEx, "Lỗi khi tạo đơn hàng: {Message}", orderEx.Message);
                    TempData["Error"] = $"Lỗi khi tạo đơn hàng: {orderEx.Message}";
                    return RedirectToAction("Index");
                }

                // Xóa giỏ hàng và session voucher
                try
                {
                    await _cartRepository.ClearCart(userId);
                    HttpContext.Session.Remove("AppliedVoucherCodes"); // Xóa session voucher sau khi đặt hàng
                }
                catch (Exception clearCartEx)
                {
                    _logger.LogError(clearCartEx, "Lỗi khi xóa giỏ hàng: {Message}", clearCartEx.Message);
                    TempData["Error"] = $"Đơn hàng đã được tạo nhưng lỗi khi xóa giỏ hàng: {clearCartEx.Message}";
                    return RedirectToAction("OrderConfirmation", new { orderId = order.Id });
                }

                // Chuyển hướng đến trang xác nhận đơn hàng
                TempData["Success"] = "Thanh toán và đặt hàng thành công! Cảm ơn bạn đã mua hàng.";
                return RedirectToAction("OrderConfirmation", new { orderId = order.Id, discount = discount });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi không xác định khi xử lý thanh toán: {Message}", ex.Message);
                TempData["Error"] = $"Lỗi không xác định: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        public async Task<IActionResult> OrderConfirmation(int orderId)
        {
            try
            {
                var order = await _orderRepository.GetOrderById(orderId);
                if (order == null)
                {
                    TempData["Error"] = "Không tìm thấy đơn hàng.";
                    return RedirectToAction("Index");
                }

                return View(order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải trang xác nhận đơn hàng: {Message}", ex.Message);
                TempData["Error"] = $"Lỗi khi tải trang xác nhận đơn hàng: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

    }
}