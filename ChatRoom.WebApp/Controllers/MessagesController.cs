using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.Message;
using ChatRoom.WebApp.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatRoom.WebApp.Controllers
{
    [Authorize]
    public class MessagesController : Controller
    {
        private readonly IMessageService messageService;
        private readonly IChatService chatService;

        public MessagesController(IMessageService messageService, IChatService chatService)
        {
            this.messageService = messageService;
            this.chatService = chatService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int chatRoomId, MessageFormModel model)
        {
            if (!await this.chatService.ExistsAsync(chatRoomId))
            {
                return this.NotFound();
            }

            if (!await this.chatService.IsMemberAsync(chatRoomId, this.User.Id()))
            {
                return this.Unauthorized();
            }

            if (!this.ModelState.IsValid)
            {
                this.TempData["Error"] = this.ModelState.Values
                    .SelectMany(entry => entry.Errors)
                    .Select(error => error.ErrorMessage)
                    .FirstOrDefault();

                return this.RedirectToAction("Details", "ChatRoom", new { id = chatRoomId });
            }

            await this.messageService.SaveCommentAsync(chatRoomId, this.User.Id(), model);

            return this.RedirectToAction("Details", "ChatRoom", new { id = chatRoomId });
        }
    }
}
