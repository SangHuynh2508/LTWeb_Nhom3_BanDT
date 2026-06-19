using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ltweb_nhom3.DataAccess;
using ltweb_nhom3.Areas.Admin.Models;
using System.Linq;
using System.Threading.Tasks;

namespace ltweb_nhom3.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // 1. Tính tổng doanh thu (loại trừ các đơn hàng "Đã hủy" / "Hủy")
            decimal totalRevenue = await _context.Orders
                .Where(o => o.Status != "Đã hủy" && o.Status != "Hủy")
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

            // 2. Tổng số đơn hàng
            int totalOrders = await _context.Orders.CountAsync();

            // 3. Tổng số sản phẩm
            int totalProducts = await _context.Products.CountAsync();

            // 4. Tổng số khách hàng
            int totalCustomers = await _context.Users.CountAsync();

            // 5. Thống kê theo trạng thái đơn hàng
            var statsGroup = await _context.Orders
                .GroupBy(o => o.Status)
                .Select(g => new StatusRevenueStat
                {
                    Status = g.Key,
                    OrderCount = g.Count(),
                    TotalAmount = g.Sum(o => o.TotalAmount)
                })
                .ToListAsync();

            // 6. Danh sách 5 đơn hàng mới nhất
            var recentOrders = await _context.Orders
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .ToListAsync();

            var viewModel = new AdminDashboardViewModel
            {
                TotalRevenue = totalRevenue,
                TotalOrders = totalOrders,
                TotalProducts = totalProducts,
                TotalCustomers = totalCustomers,
                RevenueStatsByStatus = statsGroup,
                RecentOrders = recentOrders
            };

            return View(viewModel);
        }
    }
}

