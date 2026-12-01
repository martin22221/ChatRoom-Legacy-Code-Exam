using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class ChatServiceTests : UnitTestsBase
    {
        private IChatService chatService;

        [SetUp]
        public void SetUp()
        {
            this.chatService = new ChatService(this.dbContext);
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsCorrectInfo()
        {
            // Arrange
            this.dbContext.Messages.AddRange(
                new Message { Content = "First", ChatRoomId = this.testDb.LondonChatRoom.Id, OwnerId = this.testDb.GuestUser.Id },
                new Message { Content = "Second", ChatRoomId = this.testDb.LondonChatRoom.Id, OwnerId = this.testDb.GuestUserTwo.Id },
                new Message { Content = "Other room", ChatRoomId = this.testDb.UniChatRoom.Id, OwnerId = this.testDb.GuestUser.Id });
            await this.dbContext.SaveChangesAsync();

            // Act
            ChatRoomViewModel result = await this.chatService
                .GetChatDetailsAsync(this.testDb.LondonChatRoom.Id, this.testDb.GuestUser.Id);

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(result.Name, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(result.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
            Assert.That(result.CurrentUser, Is.EqualTo(this.testDb.GuestUser.UserName));
            Assert.That(result.Messages.Select(m => m.Content), Is.EqualTo(new[] { "First", "Second" }));
            Assert.That(result.Messages.Select(m => m.Owner),
                Is.EqualTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
            Assert.That(result.Members,
                Is.EquivalentTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsNullForMissingRoom()
        {
            ChatRoomViewModel result = await this.chatService.GetChatDetailsAsync(999, this.testDb.GuestUser.Id);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task Test_GetChatRoom_ReturnsSummary()
        {
            ChatRoomModel result = await this.chatService.GetChatRoomAsync(this.testDb.UniChatRoom.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
            Assert.That(result.Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
        }

        [Test]
        public async Task Test_OwnerAndMembershipChecks_ReturnCorrectValues()
        {
            Assert.That(await this.chatService.GetOwnerIdAsync(this.testDb.LondonChatRoom.Id),
                Is.EqualTo(this.testDb.GuestUser.Id));
            Assert.That(await this.chatService.GetOwnerIdAsync(999), Is.Null);
            Assert.That(await this.chatService.ExistsAsync(this.testDb.LondonChatRoom.Id), Is.True);
            Assert.That(await this.chatService.ExistsAsync(999), Is.False);
            Assert.That(await this.chatService.IsMemberAsync(this.testDb.LondonChatRoom.Id, this.testDb.GuestUserTwo.Id), Is.True);
            Assert.That(await this.chatService.IsMemberAsync(this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id), Is.False);
        }

        [Test]
        public async Task Test_SaveChatRoom_AddsCorrectly()
        {
            // Arrange
            int roomsBefore = await this.FreshContext().ChatRooms.CountAsync();
            var model = new ChatRoomFormModel { Name = "Maria's Room" };

            // Act
            int newId = await this.chatService.SaveChatRoomAsync(model, this.testDb.UserMaria.Id);

            // Assert
            using ApplicationDbContext context = this.FreshContext();
            Data.ChatRoom room = await context.ChatRooms
                .Include(c => c.Members)
                .FirstOrDefaultAsync(c => c.Id == newId);

            Assert.That(await context.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore + 1));
            Assert.That(room, Is.Not.Null);
            Assert.That(room.Name, Is.EqualTo("Maria's Room"));
            Assert.That(room.OwnerId, Is.EqualTo(this.testDb.UserMaria.Id));
            Assert.That(room.Members.Select(m => m.ChatUserId), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
        }

        [Test]
        public async Task Test_DeleteChatRoom_RemovesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;

            // Act
            bool deleted = await this.chatService.DeleteChatRoomAsync(roomId);

            // Assert
            using ApplicationDbContext context = this.FreshContext();
            Assert.That(deleted, Is.True);
            Assert.That(await context.ChatRooms.AnyAsync(c => c.Id == roomId), Is.False);
            Assert.That(await context.ChatRooms.AnyAsync(c => c.Id == this.testDb.UniChatRoom.Id), Is.True);
        }

        [Test]
        public async Task Test_DeleteChatRoom_ReturnsFalseForMissingRoom()
        {
            int roomsBefore = await this.FreshContext().ChatRooms.CountAsync();

            bool deleted = await this.chatService.DeleteChatRoomAsync(999);

            Assert.That(deleted, Is.False);
            Assert.That(await this.FreshContext().ChatRooms.CountAsync(), Is.EqualTo(roomsBefore));
        }

        [Test]
        public async Task Test_EditChatRoom_ChangesCorrectly()
        {
            // Arrange
            var model = new ChatRoomFormModel { Name = "Trip to Paris" };

            // Act
            bool edited = await this.chatService.EditChatRoomAsync(this.testDb.LondonChatRoom.Id, model);

            // Assert
            using ApplicationDbContext context = this.FreshContext();
            Data.ChatRoom room = await context.ChatRooms.FindAsync(this.testDb.LondonChatRoom.Id);
            Assert.That(edited, Is.True);
            Assert.That(room.Name, Is.EqualTo("Trip to Paris"));
            Assert.That(room.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
        }

        [Test]
        public async Task Test_EditChatRoom_ReturnsFalseForMissingRoom()
        {
            bool edited = await this.chatService.EditChatRoomAsync(999, new ChatRoomFormModel { Name = "Nothing" });

            Assert.That(edited, Is.False);
            Assert.That(await this.FreshContext().ChatRooms.AnyAsync(c => c.Name == "Nothing"), Is.False);
        }
    }
}
