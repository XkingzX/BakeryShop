using System;
using System.Threading.Tasks;
using BakeryShop.Data;
using BakeryShop.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;

namespace BakeryShop.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ChatHub(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task SendMessage(string message)
        {
            var user = await _userManager.GetUserAsync(Context.User);
            if (user == null) return;

            if (string.IsNullOrEmpty(user.SessionId))
            {
                // Tạo mới SessionId nếu chưa có
                user.SessionId = Guid.NewGuid().ToString();
                await _userManager.UpdateAsync(user);
            }

            var chatMessage = new ChatMessage
            {
                SenderId = user.Id,
                SenderName = user.FullName,
                Message = message,
                Timestamp = DateTime.UtcNow,
                SessionId = user.SessionId,
                IsRead = false
            };

            _context.ChatMessages.Add(chatMessage);
            await _context.SaveChangesAsync();

            // Gửi tin nhắn đến tất cả client trong group (bao gồm cả người gửi)
            await Clients.Group(user.SessionId).SendAsync("ReceiveMessage",
                chatMessage.Timestamp,
                chatMessage.SenderName,
                chatMessage.Message,
                user.Id.ToString(),
                chatMessage.Id,
                null);

            // Gửi thông báo đến admin/nhân viên
            await Clients.Group("AdminStaff").SendAsync("NewMessageNotification",
                user.Id.ToString(),
                user.FullName,
                user.SessionId);
        }

        // Thêm phương thức ReplyMessage để admin/nhân viên có thể trả lời
        public async Task ReplyMessage(string userId, string message, int? replyToMessageId)
        {
            if (!Context.User.IsInRole("Admin") && !Context.User.IsInRole("Owner") && !Context.User.IsInRole("Seller"))
                return;

            var admin = await _userManager.GetUserAsync(Context.User);
            if (admin == null) return;

            var targetUser = await _userManager.FindByIdAsync(userId);
            if (targetUser == null || string.IsNullOrEmpty(targetUser.SessionId)) return;

            var chatMessage = new ChatMessage
            {
                SenderId = admin.Id,
                SenderName = admin.FullName,
                Message = message,
                Timestamp = DateTime.UtcNow,
                SessionId = targetUser.SessionId,
                IsRead = false,
                ReplyToMessageId = replyToMessageId
            };

            _context.ChatMessages.Add(chatMessage);
            await _context.SaveChangesAsync();

            // Gửi tin nhắn đến tất cả client trong group
            await Clients.Group(targetUser.SessionId).SendAsync("ReceiveMessage",
                chatMessage.Timestamp,
                chatMessage.SenderName,
                chatMessage.Message,
                targetUser.Id.ToString(),
                chatMessage.Id,
                chatMessage.ReplyToMessageId);
        }

        public async Task JoinChat()
        {
            var user = await _userManager.GetUserAsync(Context.User);
            if (user == null) return;

            if (string.IsNullOrEmpty(user.SessionId))
            {
                user.SessionId = Guid.NewGuid().ToString();
                await _userManager.UpdateAsync(user);
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, user.SessionId);

            // Nếu là admin/nhân viên thì thêm vào group để nhận thông báo
            if (Context.User.IsInRole("Admin") || Context.User.IsInRole("Owner") || Context.User.IsInRole("Seller"))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, "AdminStaff");
            }
        }
    }
}
