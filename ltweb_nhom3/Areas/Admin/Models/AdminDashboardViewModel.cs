using System;
using System.Collections.Generic;
using ltweb_nhom3.Models;

namespace ltweb_nhom3.Areas.Admin.Models
{
    public class AdminDashboardViewModel
    {
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int TotalProducts { get; set; }
        public int TotalCustomers { get; set; }
        public List<StatusRevenueStat> RevenueStatsByStatus { get; set; } = new List<StatusRevenueStat>();
        public List<Order> RecentOrders { get; set; } = new List<Order>();
    }

    public class StatusRevenueStat
    {
        public string Status { get; set; } = string.Empty;
        public int OrderCount { get; set; }
        public decimal TotalAmount { get; set; }
    }
}
