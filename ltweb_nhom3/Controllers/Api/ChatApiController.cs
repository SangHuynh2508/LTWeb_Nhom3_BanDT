using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ltweb_nhom3.DataAccess;
using ltweb_nhom3.Models;
using ltweb_nhom3.Data;

namespace ltweb_nhom3.Controllers.Api
{
    [Route("api/chat")]
    [ApiController]
    [Authorize]
    public class ChatApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public ChatApiController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // 1. GET: api/chat/history (Dành cho Khách hàng lấy lịch sử chat của chính mình)
        [HttpGet("history")]
        public async Task<IActionResult> GetChatHistory()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var messages = await _context.ChatMessages
                .Include(m => m.Sender)
                .Where(m => m.SenderId == userId || m.ReceiverId == userId)
                .OrderBy(m => m.Timestamp)
                .Select(m => new
                {
                    m.Id,
                    m.SenderId,
                    SenderEmail = m.Sender != null ? m.Sender.Email : "Người dùng",
                    m.ReceiverId,
                    m.Message,
                    Timestamp = m.Timestamp.ToString("o"),
                    m.IsRead
                })
                .ToListAsync();

            return Ok(messages);
        }

        // 2. GET: api/chat/support/conversations (Dành cho Support/Admin lấy danh sách khách hàng đang chat)
        [HttpGet("support/conversations")]
        [Authorize(Roles = "Support,Admin")]
        public async Task<IActionResult> GetSupportConversations()
        {
            // Lấy ID vai trò Support và Admin để loại trừ nhân viên hỗ trợ khỏi danh sách khách hàng
            var supportRole = await _roleManager.FindByNameAsync("Support");
            var adminRole = await _roleManager.FindByNameAsync("Admin");

            var staffIds = new HashSet<string>();
            if (supportRole != null)
            {
                var supportUserIds = await _context.UserRoles
                    .Where(ur => ur.RoleId == supportRole.Id)
                    .Select(ur => ur.UserId)
                    .ToListAsync();
                staffIds.UnionWith(supportUserIds);
            }
            if (adminRole != null)
            {
                var adminUserIds = await _context.UserRoles
                    .Where(ur => ur.RoleId == adminRole.Id)
                    .Select(ur => ur.UserId)
                    .ToListAsync();
                staffIds.UnionWith(adminUserIds);
            }

            // Lấy tất cả tin nhắn chat để nhóm
            var allMessages = await _context.ChatMessages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .OrderByDescending(m => m.Timestamp)
                .ToListAsync();

            // Nhóm tin nhắn theo Customer (User không thuộc staff)
            var conversations = allMessages
                .Select(m => new
                {
                    Message = m,
                    CustomerId = staffIds.Contains(m.SenderId) ? m.ReceiverId : m.SenderId,
                    CustomerEmail = staffIds.Contains(m.SenderId) ? m.Receiver?.Email : m.Sender?.Email
                })
                .Where(x => !string.IsNullOrEmpty(x.CustomerId) && !staffIds.Contains(x.CustomerId))
                .GroupBy(x => x.CustomerId)
                .Select(g => new
                {
                    CustomerId = g.Key,
                    CustomerEmail = g.First().CustomerEmail ?? "Khách hàng",
                    LastMessage = g.First().Message.Message,
                    LastMessageTime = g.First().Message.Timestamp.ToString("o"),
                    UnreadCount = g.Count(x => x.Message.SenderId == g.Key && !x.Message.IsRead)
                })
                .OrderByDescending(c => c.LastMessageTime)
                .ToList();

            return Ok(conversations);
        }

        // 3. GET: api/chat/support/history/{customerId} (Dành cho Support/Admin lấy lịch sử chat với khách cụ thể)
        [HttpGet("support/history/{customerId}")]
        [Authorize(Roles = "Support,Admin")]
        public async Task<IActionResult> GetSupportHistory(string customerId)
        {
            if (string.IsNullOrEmpty(customerId)) return BadRequest("Mã khách hàng không hợp lệ.");

            var messages = await _context.ChatMessages
                .Include(m => m.Sender)
                .Where(m => (m.SenderId == customerId && m.ReceiverId == null) || 
                            (m.SenderId == customerId) || 
                            (m.ReceiverId == customerId))
                .OrderBy(m => m.Timestamp)
                .Select(m => new
                {
                    m.Id,
                    m.SenderId,
                    SenderEmail = m.Sender != null ? m.Sender.Email : "Người dùng",
                    m.ReceiverId,
                    m.Message,
                    Timestamp = m.Timestamp.ToString("o"),
                    m.IsRead
                })
                .ToListAsync();

            // Đánh dấu các tin nhắn chưa đọc của khách này là đã đọc
            var unreadMessages = await _context.ChatMessages
                .Where(m => m.SenderId == customerId && m.ReceiverId == null && !m.IsRead)
                .ToListAsync();

            if (unreadMessages.Any())
            {
                foreach (var msg in unreadMessages)
                {
                    msg.IsRead = true;
                }
                await _context.SaveChangesAsync();
            }

            return Ok(messages);
        }

        // 4. GET: api/chat/support/customer-info/{customerId} (Dành cho Support/Admin lấy thông tin và đơn hàng của khách)
        [HttpGet("support/customer-info/{customerId}")]
        [Authorize(Roles = "Support,Admin")]
        public async Task<IActionResult> GetCustomerInfo(string customerId)
        {
            if (string.IsNullOrEmpty(customerId)) return BadRequest("Mã khách hàng không hợp lệ.");

            var customer = await _userManager.FindByIdAsync(customerId);
            if (customer == null) return NotFound("Không tìm thấy khách hàng.");

            var orders = await _context.Orders
                .Where(o => o.UserId == customerId)
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .Select(o => new
                {
                    o.Id,
                    OrderDate = o.OrderDate.ToString("yyyy-MM-dd HH:mm"),
                    o.TotalAmount,
                    o.Status
                })
                .ToListAsync();

            return Ok(new
            {
                Email = customer.Email,
                PhoneNumber = customer.PhoneNumber ?? "Không có",
                Orders = orders
            });
        }
    }
}
