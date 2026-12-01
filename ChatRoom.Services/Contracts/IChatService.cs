using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IChatService
    {
        /// <summary>Returns the id of the room owner, or null when the room does not exist.</summary>
        Task<string> GetOwnerIdAsync(int chatRoomId);

        Task<bool> ExistsAsync(int chatRoomId);

        Task<bool> IsMemberAsync(int chatRoomId, string userId);

        /// <summary>Returns the room details, or null when the room does not exist.</summary>
        Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId);

        /// <summary>Returns the room summary, or null when the room does not exist.</summary>
        Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId);

        /// <summary>Creates a room, adds the owner as a member and returns the new room id.</summary>
        Task<int> SaveChatRoomAsync(ChatRoomFormModel model, string ownerId);

        Task<bool> DeleteChatRoomAsync(int chatRoomId);

        Task<bool> EditChatRoomAsync(int chatRoomId, ChatRoomFormModel model);
    }
}
