using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.Message;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class MessageServiceTests : UnitTestsBase
    {
        private IMessageService messageService;

        [SetUp]
        public void SetUp()
        {
            this.messageService = new MessageService(this.dbContext);
        }

        [Test]
        public async Task Test_SaveComment_AddsCorrectly()
        {
            // Arrange
            var model = new MessageFormModel { NewMessage = "Hello London!" };

            // Act
            int messageId = await this.messageService
                .SaveCommentAsync(this.testDb.LondonChatRoom.Id, this.testDb.GuestUserTwo.Id, model);

            // Assert
            using ApplicationDbContext context = this.FreshContext();
            Message message = await context.Messages.FirstOrDefaultAsync(m => m.Id == messageId);

            Assert.That(await context.Messages.CountAsync(), Is.EqualTo(1));
            Assert.That(message, Is.Not.Null);
            Assert.That(message.Content, Is.EqualTo("Hello London!"));
            Assert.That(message.ChatRoomId, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(message.OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id));
        }
    }
}
