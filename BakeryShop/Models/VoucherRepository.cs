using BakeryShop.Data;
using BakeryShop.Models;
using Microsoft.EntityFrameworkCore;

namespace BakeryShop.Repositories
{
    public class VoucherRepository : IVoucherRepository
    {
        private readonly AppDbContext _context;
        private readonly ILogger<VoucherRepository> _logger;

        public VoucherRepository(AppDbContext context, ILogger<VoucherRepository> logger)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<List<Voucher>> GetAllVouchersAsync()
        {
            return await _context.Vouchers.ToListAsync();
        }

        public async Task<Voucher> GetVoucherByIdAsync(int id)
        {
            return await _context.Vouchers.FindAsync(id);
        }

        public async Task<Voucher> GetVoucherByCodeAsync(string code)
        {
            return await _context.Vouchers.FirstOrDefaultAsync(v => v.Code == code);
        }

        public async Task AddVoucherAsync(Voucher voucher)
        {
            try
            {
                _context.Vouchers.Add(voucher);
                await _context.SaveChangesAsync();
                _logger.LogInformation("Đã thêm voucher {Code} thành công.", voucher.Code);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thêm voucher {Code}: {Message}", voucher.Code, ex.Message);
                throw new Exception($"Lỗi khi thêm voucher: {ex.Message}", ex);
            }
        }

        public async Task UpdateVoucherAsync(Voucher voucher)
        {
            // Kiểm tra xem entity đã được theo dõi hay chưa
            var existingVoucher = _context.Vouchers.Local.FirstOrDefault(v => v.Id == voucher.Id);
            if (existingVoucher != null)
            {
                // Detach entity hiện tại nếu đã được theo dõi
                _context.Entry(existingVoucher).State = EntityState.Detached;
            }

            // Gắn entity mới và cập nhật
            _context.Vouchers.Update(voucher);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteVoucherAsync(int id)
        {
            try
            {
                var voucher = await _context.Vouchers.FindAsync(id);
                if (voucher != null)
                {
                    _context.Vouchers.Remove(voucher);
                    await _context.SaveChangesAsync();
                    _logger.LogInformation("Đã xóa voucher {Code} thành công.", voucher.Code);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa voucher ID {Id}: {Message}", id, ex.Message);
                throw new Exception($"Lỗi khi xóa voucher: {ex.Message}", ex);
            }
        }
    }
}