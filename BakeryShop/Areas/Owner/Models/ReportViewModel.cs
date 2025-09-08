using System;
using System.Collections.Generic;

namespace BakeryShop.Areas.Owner.Models
{
    public class ReportViewModel
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public decimal AverageOrderValue { get; set; }
        public decimal GuestRevenue { get; set; }
        public decimal RegisteredRevenue { get; set; }
        public List<DailyRevenueViewModel> DailyRevenue { get; set; } = new List<DailyRevenueViewModel>();
        public List<ProductSalesViewModel> TopProducts { get; set; } = new List<ProductSalesViewModel>();
    }

    public class DailyRevenueViewModel
    {
        public DateTime Date { get; set; }
        public decimal Revenue { get; set; }
    }

    public class ProductSalesViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int TotalQuantity { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}