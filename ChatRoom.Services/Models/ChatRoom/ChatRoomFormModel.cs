using System.ComponentModel.DataAnnotations;

using static ChatRoom.Data.DataConstants;

namespace ChatRoom.Services.Models.ChatRoom
{
    public class ChatRoomFormModel
    {
        [Required]
        [StringLength(MaxRoomName, MinimumLength = MinRoomName,
            ErrorMessage = "Room name should be between {2} and {1} characters long.")]
        public string Name { get; set; }
    }
}
