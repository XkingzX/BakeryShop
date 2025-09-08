using BakeryShop.Models;
using BakeryShop.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BakeryShop.Controllers
{
    [Authorize(Roles = "Admin,Owner")]
    public class VoucherController : Controller
    {
        private readonly IVoucherRepository _voucherRepository;
        private readonly ILogger<VoucherController> _logger;

        public VoucherController(IVoucherRepository voucherRepository, ILogger<VoucherController> logger)
        {
            _voucherRepository = voucherRepository;
            _logger = logger;
        }

        // Danh sách voucher
        public async Task<IActionResult> Index()
        {
            try
            {
                var vouchers = await _voucherRepository.GetAllVouchersAsync();
                return View(vouchers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải danh sách voucher: {Message}", ex.Message);
                TempData["Error"] = "Có lỗi xảy ra khi tải danh sách voucher.";
                return RedirectToAction("Index", "Home");
            }
        }

        // Thêm voucher (GET)
        public IActionResult Create()
        {
            var voucher = new Voucher
            {
                MinOrderValue = 0,
                DiscountPercentage = 0,
                MaxDiscountValue = 0,
                IsActive = true // Mặc định là đang hoạt động
            };
            return View("VoucherForm", voucher);
        }

        // POST: Voucher/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Voucher voucher)
        {
            if (!ModelState.IsValid)
            {
                return View("VoucherForm", voucher);
            }

            try
            {
                // Nếu loại không phải Discount, đặt các giá trị liên quan về 0
                if (voucher.Type != VoucherType.Discount)
                {
                    voucher.DiscountPercentage = 0;
                    voucher.MaxDiscountValue = null;
                }

                await _voucherRepository.AddVoucherAsync(voucher);
                TempData["Success"] = "Thêm voucher thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thêm voucher: {Message}", ex.Message);
                TempData["Error"] = "Lỗi khi thêm voucher: " + ex.Message;
                return View("VoucherForm", voucher);
            }
        }

        // GET: Voucher/Edit/1
        public async Task<IActionResult> Edit(int id)
        {
            var voucher = await _voucherRepository.GetVoucherByIdAsync(id);
            if (voucher == null)
            {
                TempData["Error"] = "Không tìm thấy voucher.";
                return RedirectToAction("Index");
            }
            return View("VoucherForm", voucher);
        }

        // POST: Voucher/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Voucher voucher)
        {
            if (!ModelState.IsValid)
            {
                return View("VoucherForm", voucher);
            }

            try
            {
                // Nếu loại không phải Discount, đặt các giá trị liên quan về 0
                if (voucher.Type != VoucherType.Discount)
                {
                    voucher.DiscountPercentage = 0;
                    voucher.MaxDiscountValue = null;
                }

                // Kiểm tra xem entity đã được theo dõi hay chưa
                await _voucherRepository.UpdateVoucherAsync(voucher);
                TempData["Success"] = "Cập nhật voucher thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật voucher: {Message}", ex.Message);
                TempData["Error"] = "Lỗi khi cập nhật voucher: " + ex.Message;
                return View("VoucherForm", voucher);
            }
        }

        // Xóa voucher
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _voucherRepository.DeleteVoucherAsync(id);
                TempData["Success"] = "Xóa voucher thành công!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra khi xóa voucher.";
                _logger.LogError(ex, "Lỗi khi xóa voucher ID {Id}: {Message}", id, ex.Message);
            }
            return RedirectToAction("Index");
        }

        // Bật/tắt trạng thái voucher
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            try
            {
                var voucher = await _voucherRepository.GetVoucherByIdAsync(id);
                if (voucher == null)
                {
                    TempData["Error"] = "Không tìm thấy voucher.";
                    return RedirectToAction("Index");
                }

                voucher.IsActive = !voucher.IsActive;
                await _voucherRepository.UpdateVoucherAsync(voucher);
                TempData["Success"] = $"Đã {(voucher.IsActive ? "kích hoạt" : "vô hiệu hóa")} voucher {voucher.Code}!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra khi thay đổi trạng thái voucher.";
                _logger.LogError(ex, "Lỗi khi thay đổi trạng thái voucher ID {Id}: {Message}", id, ex.Message);
            }
            return RedirectToAction("Index");
        }
    }
}