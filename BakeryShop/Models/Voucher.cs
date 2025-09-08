namespace BakeryShop.Models
{
    public class Voucher
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        public decimal MinOrderValue { get; set; }
        public decimal DiscountPercentage { get; set; } // Chỉ áp dụng cho loại Discount
        public decimal? MaxDiscountValue { get; set; }
        public VoucherType Type { get; set; } // Loại voucher
        public bool IsActive { get; set; } = true;
    }

    // Enum để phân loại voucher
    public enum VoucherType
    {
        Discount, // Voucher giảm giá (10%)
        FreeShipping // Voucher miễn phí vận chuyển
    }
}
