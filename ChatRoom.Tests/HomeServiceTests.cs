using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.Home;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class HomeServiceTests : UnitTestsBase
    {
        private IHomeService homeService;

        [SetUp]
        public void SetUp()
        {
            this.homeService = new HomeService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUserRooms_ReturnsCorrectChatRooms()
        {
            // Act
            HomeViewModel result = await this.homeService.GetUserRoomsAsync(this.testDb.GuestUser.Id);

            // Assert
            Assert.That(result.ChatRooms, Has.Count.EqualTo(2));
            Assert.That(result.ChatRooms.Select(c => c.Id),
                Is.EqualTo(new[] { this.testDb.LondonChatRoom.Id, this.testDb.UniChatRoom.Id }));
            Assert.That(result.ChatRooms.Select(c => c.Name),
                Is.EqualTo(new[] { this.testDb.LondonChatRoom.Name, this.testDb.UniChatRoom.Name }));
            Assert.That(result.ChatRooms.Select(c => c.Owner),
                Is.EqualTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
        }

        [Test]
        public async Task Test_GetUserRooms_ReturnsEmptyForUserWithoutRooms()
        {
            HomeViewModel result = await this.homeService.GetUserRoomsAsync(this.testDb.UserMaria.Id);

            Assert.That(result.ChatRooms, Is.Empty);
        }
    }
}
