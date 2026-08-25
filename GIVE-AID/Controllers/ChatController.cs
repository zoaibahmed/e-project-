using GiveAid.Data;
using GiveAid.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GiveAid.Controllers
{
    [Authorize]
    public class ChatController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ChatController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Chat or /User/Chat (For Normal Users talking to Admin Support)
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Chat", "Admin");
            }

            // Find an Admin user to assign conversation
            var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
            var admin = adminUsers.FirstOrDefault();
            string adminId = admin?.Id ?? "ADMIN";

            // Fetch chat history between current user and admin
            var messages = await _context.ChatMessages
                .Where(m => (m.SenderId == currentUser.Id && m.ReceiverId == adminId) ||
                            (m.SenderId == adminId && m.ReceiverId == currentUser.Id))
                .OrderBy(m => m.SentAt)
                .Include(m => m.Sender)
                .ToListAsync();

            // Mark admin messages as read
            var unread = messages.Where(m => m.ReceiverId == currentUser.Id && !m.IsRead).ToList();
            if (unread.Any())
            {
                unread.ForEach(m => m.IsRead = true);
                await _context.SaveChangesAsync();
            }

            ViewBag.AdminId = adminId;
            ViewBag.AdminName = admin?.FullName ?? "Give-AID Support Desk";
            ViewBag.CurrentUser = currentUser;

            return View(messages);
        }

        // POST: /api/chat/send
        [HttpPost]
        [Route("api/chat/send")]
        public async Task<IActionResult> SendMessage([FromBody] SendMessageDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Message))
            {
                return Json(new { success = false, message = "Message cannot be empty." });
            }

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Unauthorized();

            string receiverId = dto.ReceiverId;
            bool isAdmin = User.IsInRole("Admin");

            if (!isAdmin && string.IsNullOrWhiteSpace(receiverId))
            {
                var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
                var admin = adminUsers.FirstOrDefault();
                receiverId = admin?.Id ?? "";
            }

            if (string.IsNullOrWhiteSpace(receiverId))
            {
                return Json(new { success = false, message = "Receiver not found." });
            }

            var chatMsg = new ChatMessage
            {
                SenderId = currentUser.Id,
                ReceiverId = receiverId,
                Message = dto.Message.Trim(),
                IsRead = false,
                SentAt = DateTime.UtcNow
            };

            _context.ChatMessages.Add(chatMsg);
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                id = chatMsg.Id,
                senderId = currentUser.Id,
                senderName = currentUser.FullName,
                message = chatMsg.Message,
                sentAt = chatMsg.SentAt.ToString("hh:mm tt"),
                isMe = true
            });
        }

        // GET: /api/chat/conversation
        [HttpGet]
        [Route("api/chat/conversation")]
        public async Task<IActionResult> GetConversation(string otherUserId)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Unauthorized();

            if (string.IsNullOrWhiteSpace(otherUserId))
            {
                if (!User.IsInRole("Admin"))
                {
                    var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
                    otherUserId = adminUsers.FirstOrDefault()?.Id ?? "";
                }
            }

            var messages = await _context.ChatMessages
                .Where(m => (m.SenderId == currentUser.Id && m.ReceiverId == otherUserId) ||
                            (m.SenderId == otherUserId && m.ReceiverId == currentUser.Id))
                .OrderBy(m => m.SentAt)
                .Include(m => m.Sender)
                .Select(m => new
                {
                    id = m.Id,
                    senderId = m.SenderId,
                    senderName = m.Sender != null ? m.Sender.FullName : "User",
                    message = m.Message,
                    sentAt = m.SentAt.ToString("hh:mm tt"),
                    isMe = m.SenderId == currentUser.Id,
                    isRead = m.IsRead
                })
                .ToListAsync();

            // Mark received messages as read
            var unread = await _context.ChatMessages
                .Where(m => m.SenderId == otherUserId && m.ReceiverId == currentUser.Id && !m.IsRead)
                .ToListAsync();

            if (unread.Any())
            {
                unread.ForEach(m => m.IsRead = true);
                await _context.SaveChangesAsync();
            }

            return Json(new { success = true, messages });
        }

        // GET: /api/chat/admin/threads
        [HttpGet]
        [Route("api/chat/admin/threads")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAdminThreads()
        {
            var adminUser = await _userManager.GetUserAsync(User);
            if (adminUser == null) return Unauthorized();

            // Distinct non-admin users who have messages
            var userIds = await _context.ChatMessages
                .Where(m => m.SenderId == adminUser.Id || m.ReceiverId == adminUser.Id)
                .Select(m => m.SenderId == adminUser.Id ? m.ReceiverId : m.SenderId)
                .Distinct()
                .ToListAsync();

            var threads = new List<object>();

            foreach (var uId in userIds)
            {
                var user = await _userManager.FindByIdAsync(uId);
                if (user == null) continue;

                var lastMsg = await _context.ChatMessages
                    .Where(m => (m.SenderId == adminUser.Id && m.ReceiverId == uId) ||
                                (m.SenderId == uId && m.ReceiverId == adminUser.Id))
                    .OrderByDescending(m => m.SentAt)
                    .FirstOrDefaultAsync();

                var unreadCount = await _context.ChatMessages
                    .Where(m => m.SenderId == uId && m.ReceiverId == adminUser.Id && !m.IsRead)
                    .CountAsync();

                threads.Add(new
                {
                    userId = user.Id,
                    userName = user.FullName,
                    userEmail = user.Email,
                    lastMessage = lastMsg?.Message ?? "",
                    lastTime = lastMsg?.SentAt.ToString("hh:mm tt") ?? "",
                    unreadCount = unreadCount
                });
            }

            return Json(new { success = true, threads });
        }
    }

    public class SendMessageDto
    {
        public string ReceiverId { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}
