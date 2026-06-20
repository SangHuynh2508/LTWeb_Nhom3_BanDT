using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Identity;
using ltweb_nhom3.DataAccess;
using ltweb_nhom3.Models;
using ltweb_nhom3.Data;

namespace ltweb_nhom3.Hubs
{
    public class ChatHub : Hub
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ChatHub(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public override async Task OnConnectedAsync()
        {
            if (Context.User != null && (Context.User.IsInRole("Support") || Context.User.IsInRole("Admin")))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, "SupportGroup");
            }
            await base.OnConnectedAsync();
        }

        // Khách hàng gửi tin nhắn cho Support
        public async Task SendMessageToSupport(string messageText)
        {
            var senderId = _userManager.GetUserId(Context.User);
            if (string.IsNullOrEmpty(senderId)) return;

            var chatMsg = new ChatMessage
            {
                SenderId = senderId,
                ReceiverId = null, // Gửi lên hàng chờ hỗ trợ chung
                Message = messageText,
                Timestamp = DateTime.UtcNow,
                IsRead = false
            };

            _context.ChatMessages.Add(chatMsg);
            await _context.SaveChangesAsync();

            var sender = await _userManager.FindByIdAsync(senderId);
            var senderEmail = sender?.Email ?? "Khách hàng";

            // Gửi lại cho chính khách hàng đó (trên tất cả thiết bị họ đang mở)
            await Clients.User(senderId).SendAsync("ReceiveMessage", senderId, senderId, senderEmail, messageText, chatMsg.Timestamp.ToString("o"), false);

            // Gửi cho nhóm Support để hiển thị trên Dashboard support
            await Clients.Group("SupportGroup").SendAsync("ReceiveMessage", senderId, senderId, senderEmail, messageText, chatMsg.Timestamp.ToString("o"), true);
        }

        // Nhân viên Support/Admin phản hồi cho một Khách hàng cụ thể
        public async Task SendMessageToCustomer(string customerId, string messageText)
        {
            var senderId = _userManager.GetUserId(Context.User);
            if (string.IsNullOrEmpty(senderId) || string.IsNullOrEmpty(customerId)) return;

            // Kiểm tra xem người gửi có quyền Support hoặc Admin hay không
            if (Context.User == null || (!Context.User.IsInRole("Support") && !Context.User.IsInRole("Admin")))
            {
                return;
            }

            var chatMsg = new ChatMessage
            {
                SenderId = senderId,
                ReceiverId = customerId,
                Message = messageText,
                Timestamp = DateTime.UtcNow,
                IsRead = false
            };

            _context.ChatMessages.Add(chatMsg);
            await _context.SaveChangesAsync();

            var sender = await _userManager.FindByIdAsync(senderId);
            var senderEmail = sender?.Email ?? "Hỗ trợ viên";

            // Gửi tin nhắn đến khách hàng
            await Clients.User(customerId).SendAsync("ReceiveMessage", customerId, senderId, senderEmail, messageText, chatMsg.Timestamp.ToString("o"), false);

            // Gửi cho toàn bộ SupportGroup để đồng bộ hóa giao diện giữa các nhân viên hỗ trợ
            await Clients.Group("SupportGroup").SendAsync("ReceiveMessage", customerId, senderId, senderEmail, messageText, chatMsg.Timestamp.ToString("o"), false);
        }

        // Khách hàng gửi thông tin sản phẩm đang xem sang cho bộ phận CSKH
        public async Task SendCurrentlyViewedProduct(int productId, string productName)
        {
            var senderId = _userManager.GetUserId(Context.User);
            if (string.IsNullOrEmpty(senderId)) return;

            // Gửi thông báo đến SupportGroup biết khách hàng này đang xem sản phẩm nào
            await Clients.Group("SupportGroup").SendAsync("ReceiveProductView", senderId, productId, productName);
        }
    }
}
