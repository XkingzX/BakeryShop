using System;
using System.Linq;
using System.Threading.Tasks;
using BakeryShop.Data;
using BakeryShop.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BakeryShop.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ChatController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ChatController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Sửa đổi API lấy tin nhắn để hỗ trợ cả userId và sessionId
        [HttpGet("messages")]
        public async Task<IActionResult> GetMessages(string sessionId = null, string userId = null)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Unauthorized();

            // Nếu là admin hoặc nhân viên
            if (User.IsInRole("Admin") || User.IsInRole("Owner") || User.IsInRole("Seller"))
            {
                IQueryable<ChatMessage> query = _context.ChatMessages;

                // Ưu tiên tìm theo sessionId nếu được cung cấp
                if (!string.IsNullOrEmpty(sessionId))
                {
                    query = query.Where(m => m.SessionId == sessionId);
                }
                // Nếu có userId và không có sessionId
                else if (!string.IsNullOrEmpty(userId))
                {
                    // Tìm user từ userId
                    var targetUser = await _userManager.FindByIdAsync(userId);
                    if (targetUser != null && !string.IsNullOrEmpty(targetUser.SessionId))
                    {
                        query = query.Where(m => m.SessionId == targetUser.SessionId);
                    }
                    else
                    {
                        return NotFound("Không tìm thấy user hoặc user không có phiên chat.");
                    }
                }
                else
                {
                    return BadRequest("Thiếu tham số sessionId hoặc userId.");
                }

                var messages = await query
                    .OrderBy(m => m.Timestamp)
                    .Select(m => new
                    {
                        m.Id,
                        m.SenderId,
                        SenderName = m.SenderName,
                        m.Message,
                        m.Timestamp,
                        m.IsRead,
                        m.ReplyToMessageId
                    })
                    .ToListAsync();

                return Ok(messages);
            }
            else // Nếu là khách hàng thông thường
            {
                if (string.IsNullOrEmpty(currentUser.SessionId))
                {
                    // Tạo mới SessionId cho user nếu chưa có
                    currentUser.SessionId = Guid.NewGuid().ToString();
                    await _userManager.UpdateAsync(currentUser);
                }

                var userMessages = await _context.ChatMessages
                    .Where(m => m.SessionId == currentUser.SessionId)
                    .OrderBy(m => m.Timestamp)
                    .Select(m => new
                    {
                        m.Id,
                        m.SenderId,
                        SenderName = m.SenderName,
                        m.Message,
                        m.Timestamp,
                        m.IsRead,
                        m.ReplyToMessageId
                    })
                    .ToListAsync();
                return Ok(userMessages);
            }
        }

        [HttpPost("send")]
        public async Task<IActionResult> SendMessage([FromBody] ChatMessage message)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            if (string.IsNullOrEmpty(user.SessionId))
            {
                // Tạo mới SessionId cho user nếu chưa có
                user.SessionId = Guid.NewGuid().ToString();
                await _userManager.UpdateAsync(user);
            }

            var newMessage = new ChatMessage
            {
                SenderId = user.Id,
                SenderName = user.FullName,
                Message = message.Message,
                Timestamp = DateTime.UtcNow,
                SessionId = user.SessionId,
                IsRead = false,
                ReplyToMessageId = message.ReplyToMessageId
            };

            _context.ChatMessages.Add(newMessage);
            await _context.SaveChangesAsync();
            return Ok(newMessage);
        }

        [HttpPost("markread")]
        public async Task<IActionResult> MarkRead(string sessionId)
        {
            if (string.IsNullOrEmpty(sessionId)) return BadRequest("SessionId là bắt buộc");

            var messages = await _context.ChatMessages
                .Where(m => m.SessionId == sessionId && !m.IsRead)
                .ToListAsync();

            foreach (var message in messages)
            {
                message.IsRead = true;
            }

            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpPost("admin/reply")]
        [Authorize(Roles = "Admin,Owner,Seller")]
        public async Task<IActionResult> AdminReplyMessage([FromBody] AdminReplyModel model)
        {
            if (model == null || string.IsNullOrEmpty(model.Message) ||
                string.IsNullOrEmpty(model.UserId))
                return BadRequest("Thông tin không hợp lệ");

            var admin = await _userManager.GetUserAsync(User);
            if (admin == null) return Unauthorized();

            var targetUser = await _userManager.FindByIdAsync(model.UserId);
            if (targetUser == null || string.IsNullOrEmpty(targetUser.SessionId))
                return NotFound("Không tìm thấy người dùng hoặc người dùng chưa có phiên chat");

            var newMessage = new ChatMessage
            {
                SenderId = admin.Id,
                SenderName = admin.FullName,
                Message = model.Message,
                Timestamp = DateTime.UtcNow,
                SessionId = targetUser.SessionId,
                IsRead = false,
                ReplyToMessageId = model.ReplyToMessageId
            };

            _context.ChatMessages.Add(newMessage);
            await _context.SaveChangesAsync();

            return Ok(newMessage);
        }
    }

    public class AdminReplyModel
    {
        public string UserId { get; set; }
        public string Message { get; set; }
        public int? ReplyToMessageId { get; set; }
    }
}
