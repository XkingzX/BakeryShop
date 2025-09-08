using BakeryShop.Models;
using BakeryShop.ViewModels;
namespace BakeryShop.ViewModels
{
    public class CartViewModel
    {
        public List<CartItemViewModel> Items { get; set; } = new List<CartItemViewModel>();
        public List<string> AppliedVoucherCodes { get; set; } = new List<string>();
        public List<Voucher> AvailableVouchers { get; set; } = new List<Voucher>();

        // Lưu trữ thông tin chi tiết về giảm giá của từng voucher
        public Dictionary<string, decimal> VoucherDiscounts { get; set; } = new Dictionary<string, decimal>();

        public decimal Subtotal => Items?.Sum(item => item.Product != null ? item.Quantity * item.Product.Price : 0) ?? 0;

        public decimal ShippingFee
        {
            get
            {
                var freeShippingVoucher = AvailableVouchers.FirstOrDefault(v => v.Type == VoucherType.FreeShipping
                    && AppliedVoucherCodes.Contains(v.Code) && v.IsActive);
                if (Subtotal > 500_000 && freeShippingVoucher != null)
                    return 0;
                return 30_000;
            }
        }

        public decimal Discount
        {
            get
            {
                if (AppliedVoucherCodes == null || AvailableVouchers == null)
                    return 0;

                decimal discount = 0;
                VoucherDiscounts.Clear(); // Xóa dữ liệu cũ trước khi tính toán lại

                foreach (var code in AppliedVoucherCodes)
                {
                    var voucher = AvailableVouchers.FirstOrDefault(v => v.Code == code && v.IsActive);
                    if (voucher == null || Subtotal < voucher.MinOrderValue)
                        continue;

                    decimal discountAmount = 0;
                    if (voucher.Type == VoucherType.Discount)
                    {
                        discountAmount = Subtotal * (voucher.DiscountPercentage / 100);
                        if (voucher.MaxDiscountValue.HasValue && discountAmount > voucher.MaxDiscountValue.Value)
                            discountAmount = voucher.MaxDiscountValue.Value;
                        discount += discountAmount;
                    }
                    // Lưu giá trị giảm giá của voucher này
                    VoucherDiscounts[code] = discountAmount;
                }
                return discount;
            }
        }

        public decimal TotalAmount => Subtotal + ShippingFee - Discount;
    }
}