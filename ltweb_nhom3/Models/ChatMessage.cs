using System;
using ltweb_nhom3.Data;

namespace ltweb_nhom3.Models
{
    public class ChatMessage
    {
        public int Id { get; set; }
        
        // Người gửi tin nhắn (Khách hàng hoặc Support)
        public string SenderId { get; set; } = string.Empty;
        public ApplicationUser? Sender { get; set; }
        
        // Người nhận tin nhắn (nếu gửi cho hệ thống support chung thì có thể null/trống)
        public string? ReceiverId { get; set; }
        public ApplicationUser? Receiver { get; set; }
        
        public string Message { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public bool IsRead { get; set; } = false;
    }
}
