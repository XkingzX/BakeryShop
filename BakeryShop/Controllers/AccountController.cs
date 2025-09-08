using BakeryShop.Models;
using BakeryShop.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using BakeryShop.Services;
using BakeryShop.Data;
using Microsoft.EntityFrameworkCore;
using BakeryShop.Models.ViewModel;
using BakeryShop.Repositories;

namespace BakeryShop.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IEmailService _emailService;
        private readonly ICartRepository _cartRepository;
        private readonly ILogger<AccountController> _logger;
        private readonly AppDbContext _context;
        private const string SessionIdKey = "CartSessionId";

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IEmailService emailService,
            ICartRepository cartRepository,
            ILogger<AccountController> logger,
            AppDbContext context)
        {
            _userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
            _signInManager = signInManager ?? throw new ArgumentNullException(nameof(signInManager));
            _cartRepository = cartRepository ?? throw new ArgumentNullException(nameof(cartRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _context = context;
            _emailService = emailService;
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
        // GET: Hiển thị form đăng ký
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // POST: Xử lý đăng ký, gửi email xác minh
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                Gmail = model.Email,
                Role = "Customer",
                CreatedAt = DateTime.UtcNow,
                EmailConfirmed = false
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, "Customer");

                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var confirmationLink = Url.Action("ConfirmEmail", "Account", new { userId = user.Id, token }, Request.Scheme);

                await _emailService.SendEmailAsync(model.Email, "Xác minh email",
                    $"Vui lòng xác minh email bằng cách nhấp vào <a href='{confirmationLink}'>liên kết này</a>.");

                return RedirectToAction("RegisterConfirmation");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        // Hiển thị trang xác nhận đăng ký
        [HttpGet]
        public IActionResult RegisterConfirmation()
        {
            return View();
        }

        // Xác minh email qua link
        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
                return RedirectToAction("Login");

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound();

            var result = await _userManager.ConfirmEmailAsync(user, token);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Email đã được xác minh thành công!";
                return RedirectToAction("Profile");
            }

            return BadRequest("Xác minh email thất bại.");
        }

        // GET: Gửi email xác minh khi người dùng nhấp vào nút "Xác minh"
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> SendVerificationEmail()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                _logger.LogWarning("Không tìm thấy người dùng khi gửi email xác minh.");
                return NotFound("Không tìm thấy người dùng.");
            }

            if (user.EmailConfirmed)
            {
                TempData["SuccessMessage"] = "Email đã được xác minh trước đó.";
                return RedirectToAction("Profile");
            }

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var confirmationLink = Url.Action("ConfirmEmail", "Account", new { userId = user.Id, token }, Request.Scheme);

            await _emailService.SendEmailAsync(user.Email, "Xác minh email",
                $"Vui lòng xác minh email bằng cách nhấp vào <a href='{confirmationLink}'>liên kết này</a>.");

            TempData["SuccessMessage"] = "Email xác minh đã được gửi. Vui lòng kiểm tra hộp thư của bạn.";
            return RedirectToAction("Profile");
        }

        // GET: Hiển thị trang Profile
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                _logger.LogWarning("Không tìm thấy người dùng khi truy cập Profile.");
                return NotFound("Không tìm thấy người dùng.");
            }

            var model = new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email,
                IsEmailConfirmed = user.EmailConfirmed,
                PhoneNumber = user.PhoneNumber,
                Address = user.Address,
                BankAccount = user.BankAccount
            };

            return View(model);
        }

        // POST: Cập nhật thông tin Profile
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                _logger.LogWarning("Không tìm thấy người dùng khi cập nhật Profile.");
                return NotFound("Không tìm thấy người dùng.");
            }

            bool hasChanges = false;

            if (Request.Form.ContainsKey("FullName") && !string.IsNullOrWhiteSpace(model.FullName))
            {
                user.FullName = model.FullName;
                hasChanges = true;
            }

            if (Request.Form.ContainsKey("PhoneNumber") && !string.IsNullOrWhiteSpace(model.PhoneNumber))
            {
                user.PhoneNumber = model.PhoneNumber;
                hasChanges = true;
            }

            if (Request.Form.ContainsKey("Address") && !string.IsNullOrWhiteSpace(model.Address))
            {
                user.Address = model.Address;
                hasChanges = true;
            }

            if (!hasChanges)
            {
                TempData["SuccessMessage"] = "Không có thông tin nào được thay đổi.";
                return RedirectToAction("Profile");
            }

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Cập nhật thông tin thành công!";
                return RedirectToAction("Profile");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        // GET: Hiển thị form quên mật khẩu
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // POST: Gửi mã SMS 6 số để đặt lại mật khẩu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Kiểm tra email có tồn tại trong cơ sở dữ liệu không
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Email không tồn tại trong hệ thống. Vui lòng kiểm tra lại.");
                return View(model);
            }

            // Tạo mã SMS 6 số
            var random = new Random();
            var code = random.Next(100000, 999999).ToString();

            // Lưu mã vào cơ sở dữ liệu
            var resetCode = new PasswordResetCode
            {
                Email = model.Email,
                Code = code,
                CreatedAt = DateTime.UtcNow,
                IsUsed = false
            };
            _context.PasswordResetCodes.Add(resetCode);
            await _context.SaveChangesAsync();

            // Gửi email chứa mã SMS
            await _emailService.SendEmailAsync(model.Email, "Đặt lại mật khẩu",
                $"Mã xác nhận của bạn là: <strong>{code}</strong>. Mã này có hiệu lực trong 5 phút.");

            // Lưu email và thời gian gửi mã vào TempData (Unix timestamp)
            TempData["Email"] = model.Email;
            TempData["CodeSentTime"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
            TempData["SuccessMessage"] = "Chúng tôi đã gửi mã xác nhận đến email của bạn.";
            return RedirectToAction("ForgotPasswordConfirmation");
        }

        // Hiển thị trang xác nhận quên mật khẩu
        [HttpGet]
        public IActionResult ForgotPasswordConfirmation()
        {
            // Kiểm tra xem TempData["Email"] và TempData["CodeSentTime"] có tồn tại không
            if (TempData["Email"] == null || TempData["CodeSentTime"] == null)
            {
                return RedirectToAction("ForgotPassword");
            }

            // Giữ TempData sống lâu hơn
            TempData.Keep("Email");
            TempData.Keep("CodeSentTime");
            return View();
        }

        // POST: Xác nhận mã SMS
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyResetCode(string Email, string Code)
        {
            if (string.IsNullOrEmpty(Email) || string.IsNullOrEmpty(Code))
            {
                TempData["Email"] = Email;
                TempData["CodeSentTime"] = TempData["CodeSentTime"];
                ModelState.AddModelError(string.Empty, "Vui lòng nhập mã xác nhận.");
                return View("ForgotPasswordConfirmation");
            }

            // Tìm mã xác nhận trong cơ sở dữ liệu
            var resetCode = await _context.PasswordResetCodes
                .FirstOrDefaultAsync(c => c.Email == Email && c.Code == Code && !c.IsUsed);

            if (resetCode == null)
            {
                TempData["Email"] = Email;
                TempData["CodeSentTime"] = TempData["CodeSentTime"];
                ModelState.AddModelError(string.Empty, "Mã xác nhận không đúng.");
                return View("ForgotPasswordConfirmation");
            }

            // Kiểm tra thời hạn 5 phút
            var timeElapsed = DateTime.UtcNow - resetCode.CreatedAt;
            if (timeElapsed > TimeSpan.FromMinutes(5))
            {
                TempData["Email"] = Email;
                TempData["CodeSentTime"] = TempData["CodeSentTime"];
                ModelState.AddModelError(string.Empty, "Mã xác nhận đã hết hạn. Vui lòng yêu cầu mã mới.");
                return View("ForgotPasswordConfirmation");
            }

            // Nếu mã hợp lệ, chuyển hướng sang trang nhập mật khẩu mới
            TempData["Email"] = Email;
            return RedirectToAction("ResetPassword");
        }

        // GET: Hiển thị form đặt lại mật khẩu
        [HttpGet]
        public IActionResult ResetPassword()
        {
            if (TempData["Email"] == null)
            {
                return RedirectToAction("ForgotPassword");
            }

            var model = new ResetPasswordViewModel
            {
                Email = TempData["Email"].ToString()
            };
            TempData.Keep("Email");
            return View(model);
        }

        // POST: Xử lý đặt lại mật khẩu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
                return RedirectToAction("ResetPasswordConfirmation");

            // Tạo token để đặt lại mật khẩu
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, model.Password);
            if (result.Succeeded)
            {
                // Đánh dấu tất cả mã của email này là đã sử dụng
                var resetCodes = await _context.PasswordResetCodes
                    .Where(c => c.Email == model.Email && !c.IsUsed)
                    .ToListAsync();
                foreach (var code in resetCodes)
                {
                    code.IsUsed = true;
                }
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Mật khẩu đã được đặt lại thành công.";
                return RedirectToAction("ResetPasswordConfirmation");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        // Hiển thị trang xác nhận đặt lại mật khẩu
        [HttpGet]
        public IActionResult ResetPasswordConfirmation()
        {
            return View();
        }

        // GET: Hiển thị form đăng nhập
        [HttpGet]
        public IActionResult Login(string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: Xử lý đăng nhập
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Thông tin đăng nhập không hợp lệ.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, false);
            if (result.Succeeded)
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.UserName),
                    new Claim(ClaimTypes.Role, user.Role)
                };
                var claimsIdentity = new ClaimsIdentity(claims, "CookieAuth");
                await HttpContext.SignInAsync("CookieAuth", new ClaimsPrincipal(claimsIdentity));
                var sessionId = HttpContext.Session.GetString(SessionIdKey);
                if (!string.IsNullOrEmpty(sessionId))
                {
                    await _cartRepository.MergeCarts(user.Id, sessionId);
                    HttpContext.Session.Remove(SessionIdKey);
                }
                return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                    ? Redirect(returnUrl)
                    : RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError(string.Empty, "Thông tin đăng nhập không hợp lệ.");
            return View(model);
        }

        // POST: Đăng xuất
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CookieAuth");
            return RedirectToAction("Index", "Home");
        }
    }
}