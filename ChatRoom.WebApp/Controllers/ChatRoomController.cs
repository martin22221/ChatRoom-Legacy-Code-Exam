using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.WebApp.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatRoom.WebApp.Controllers
{
    [Authorize]
    public class ChatRoomController : Controller
    {
        private readonly IChatService chatService;
        private readonly IUserService userService;

        public ChatRoomController(IChatService chatService, IUserService userService)
        {
            this.chatService = chatService;
            this.userService = userService;
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (!await this.chatService.ExistsAsync(id))
            {
                return this.NotFound();
            }

            if (!await this.chatService.IsMemberAsync(id, this.User.Id()))
            {
                return this.Unauthorized();
            }

            ChatRoomViewModel model = await this.chatService.GetChatDetailsAsync(id, this.User.Id());

            return this.View(model);
        }

        [HttpGet]
        public IActionResult Create()
            => this.View(new ChatRoomFormModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ChatRoomFormModel model)
        {
            if (!this.ModelState.IsValid)
            {
                return this.View(model);
            }

            await this.chatService.SaveChatRoomAsync(model, this.User.Id());

            return this.RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            IActionResult error = await this.CheckOwnerAsync(id);
            if (error != null)
            {
                return error;
            }

            ChatRoomModel model = await this.chatService.GetChatRoomAsync(id);

            return this.View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(ChatRoomModel model)
        {
            IActionResult error = await this.CheckOwnerAsync(model.Id);
            if (error != null)
            {
                return error;
            }

            await this.chatService.DeleteChatRoomAsync(model.Id);

            return this.RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            IActionResult error = await this.CheckOwnerAsync(id);
            if (error != null)
            {
                return error;
            }

            ChatRoomModel room = await this.chatService.GetChatRoomAsync(id);

            return this.View(new ChatRoomFormModel { Name = room.Name });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ChatRoomFormModel model)
        {
            IActionResult error = await this.CheckOwnerAsync(id);
            if (error != null)
            {
                return error;
            }

            if (!this.ModelState.IsValid)
            {
                return this.View(model);
            }

            await this.chatService.EditChatRoomAsync(id, model);

            return this.RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> AddUser(int chatRoomId)
        {
            IActionResult error = await this.CheckOwnerAsync(chatRoomId);
            if (error != null)
            {
                return error;
            }

            UserFormModel model = await this.userService.GetUsersToAddAsync(chatRoomId);

            return this.View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddUser(string userId, UserFormModel model)
        {
            MembershipResult result = await this.userService
                .AddUserToRoomAsync(model.Id, userId, this.User.Id());

            return this.MembershipResponse(result, model.Id);
        }

        [HttpGet]
        public async Task<IActionResult> RemoveUser(int chatRoomId)
        {
            IActionResult error = await this.CheckOwnerAsync(chatRoomId);
            if (error != null)
            {
                return error;
            }

            UserFormModel model = await this.userService.GetUsersToRemoveAsync(chatRoomId);

            return this.View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveUser(string userId, UserFormModel model)
        {
            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(model.Id, userId, this.User.Id());

            return this.MembershipResponse(result, model.Id);
        }

        /// <summary>Returns NotFound or Unauthorized when the current user cannot manage the room, otherwise null.</summary>
        private async Task<IActionResult> CheckOwnerAsync(int chatRoomId)
        {
            string ownerId = await this.chatService.GetOwnerIdAsync(chatRoomId);
            if (ownerId == null)
            {
                return this.NotFound();
            }

            if (ownerId != this.User.Id())
            {
                return this.Unauthorized();
            }

            return null;
        }

        private IActionResult MembershipResponse(MembershipResult result, int chatRoomId)
            => result switch
            {
                MembershipResult.Success => this.RedirectToAction(nameof(this.Details), new { id = chatRoomId }),
                MembershipResult.RoomNotFound => this.NotFound(),
                MembershipResult.UserNotFound => this.NotFound(),
                MembershipResult.NotOwner => this.Unauthorized(),
                _ => this.BadRequest(),
            };
    }
}
