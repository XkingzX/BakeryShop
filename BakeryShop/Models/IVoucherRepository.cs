namespace BakeryShop.Models
{
    public interface IVoucherRepository
    {
        Task<List<Voucher>> GetAllVouchersAsync();
        Task<Voucher> GetVoucherByIdAsync(int id);
        Task<Voucher> GetVoucherByCodeAsync(string code);
        Task AddVoucherAsync(Voucher voucher);
        Task UpdateVoucherAsync(Voucher voucher);
        Task DeleteVoucherAsync(int id);
    }
}
