using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext dbContext;

        public UserService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<UserFormModel> GetUsersToAddAsync(int chatRoomId)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.FindAsync(chatRoomId);
            if (room == null)
            {
                return null;
            }

            var users = await this.dbContext.Users
                .AsNoTracking()
                .Where(u => !u.IsMemberOf.Any(cu => cu.ChatRoomId == chatRoomId))
                .OrderBy(u => u.UserName)
                .Select(u => new UserModel { Id = u.Id, UserName = u.UserName })
                .ToListAsync();

            return new UserFormModel
            {
                Id = room.Id,
                RoomName = room.Name,
                Users = users,
            };
        }

        public async Task<UserFormModel> GetUsersToRemoveAsync(int chatRoomId)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.FindAsync(chatRoomId);
            if (room == null)
            {
                return null;
            }

            string ownerId = room.OwnerId;

            var users = await this.dbContext.ChatRoomsUsers
                .AsNoTracking()
                .Where(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId != ownerId)
                .OrderBy(cu => cu.ChatUser.UserName)
                .Select(cu => new UserModel { Id = cu.ChatUserId, UserName = cu.ChatUser.UserName })
                .ToListAsync();

            return new UserFormModel
            {
                Id = room.Id,
                RoomName = room.Name,
                Users = users,
            };
        }

        public async Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            MembershipResult? error = await this.ValidateAsync(chatRoomId, userId, currentUserId);
            if (error.HasValue)
            {
                return error.Value;
            }

            if (await this.IsMemberAsync(chatRoomId, userId))
            {
                return MembershipResult.AlreadyMember;
            }

            await this.dbContext.ChatRoomsUsers.AddAsync(new ChatRoomUser
            {
                ChatRoomId = chatRoomId,
                ChatUserId = userId,
            });
            await this.dbContext.SaveChangesAsync();

            return MembershipResult.Success;
        }

        public async Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            MembershipResult? error = await this.ValidateAsync(chatRoomId, userId, currentUserId);
            if (error.HasValue)
            {
                return error.Value;
            }

            // After validation the current user is the owner, and the owner must stay in the room.
            if (userId == currentUserId)
            {
                return MembershipResult.CannotRemoveOwner;
            }

            ChatRoomUser membership = await this.dbContext.ChatRoomsUsers
                .FirstOrDefaultAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);
            if (membership == null)
            {
                return MembershipResult.NotMember;
            }

            this.dbContext.ChatRoomsUsers.Remove(membership);
            await this.dbContext.SaveChangesAsync();

            return MembershipResult.Success;
        }

        /// <summary>Returns an error result, or null when the room, the owner and the user are all valid.</summary>
        private async Task<MembershipResult?> ValidateAsync(int chatRoomId, string userId, string currentUserId)
        {
            string ownerId = await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => c.OwnerId)
                .FirstOrDefaultAsync();

            if (ownerId == null)
            {
                return MembershipResult.RoomNotFound;
            }

            if (ownerId != currentUserId)
            {
                return MembershipResult.NotOwner;
            }

            if (string.IsNullOrEmpty(userId) || !await this.dbContext.Users.AnyAsync(u => u.Id == userId))
            {
                return MembershipResult.UserNotFound;
            }

            return null;
        }

        private async Task<bool> IsMemberAsync(int chatRoomId, string userId)
            => await this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);
    }
}
