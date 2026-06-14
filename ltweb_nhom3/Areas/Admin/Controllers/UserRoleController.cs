using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using ltweb_nhom3.Data;

namespace ltweb_nhom3.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,admin")]
    public class UserRoleController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UserRoleController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // GET: Admin/UserRole
        public async Task<IActionResult> Index(string? search)
        {
            var allUsers = _userManager.Users.ToList();

            if (!string.IsNullOrWhiteSpace(search))
                allUsers = allUsers.Where(u =>
                    (u.Email != null && u.Email.Contains(search, StringComparison.OrdinalIgnoreCase)) ||
                    (u.UserName != null && u.UserName.Contains(search, StringComparison.OrdinalIgnoreCase))
                ).ToList();

            var currentUserId = _userManager.GetUserId(User);

            var userRoles = new List<(ApplicationUser User, IList<string> Roles, bool IsCurrentUser)>();
            foreach (var user in allUsers)
            {
                var roles = await _userManager.GetRolesAsync(user);
                userRoles.Add((user, roles, user.Id == currentUserId));
            }

            ViewBag.Search = search;
            ViewBag.AllRoles = _roleManager.Roles.Select(r => r.Name).ToList();
            return View(userRoles);
        }

        // POST: Admin/UserRole/SetRole
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetRole(string userId, string role)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            // Không cho tự xóa quyền Admin của chính mình
            var currentUserId = _userManager.GetUserId(User);
            if (userId == currentUserId && role != "Admin")
            {
                TempData["Error"] = "Bạn không thể tự thay đổi quyền của chính mình!";
                return RedirectToAction(nameof(Index));
            }

            // Xóa tất cả roles hiện tại
            var currentRoles = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, currentRoles);

            // Gán role mới
            if (!string.IsNullOrEmpty(role))
            {
                await _userManager.AddToRoleAsync(user, role);
            }

            TempData["Success"] = $"Đã cập nhật quyền cho {user.Email} thành \"{role}\".";
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/UserRole/GrantAdmin
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GrantAdmin(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            if (!await _userManager.IsInRoleAsync(user, "Admin"))
            {
                await _userManager.AddToRoleAsync(user, "Admin");
                TempData["Success"] = $"Đã cấp quyền Admin cho {user.Email}.";
            }
            else
            {
                TempData["Info"] = $"{user.Email} đã có quyền Admin.";
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/UserRole/RevokeAdmin
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RevokeAdmin(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var currentUserId = _userManager.GetUserId(User);
            if (userId == currentUserId)
            {
                TempData["Error"] = "Bạn không thể tự thu hồi quyền Admin của chính mình!";
                return RedirectToAction(nameof(Index));
            }

            await _userManager.RemoveFromRoleAsync(user, "Admin");
            TempData["Success"] = $"Đã thu hồi quyền Admin của {user.Email}.";
            return RedirectToAction(nameof(Index));
        }
    }
}
