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
    public class UserServiceTests : UnitTestsBase
    {
        private IUserService userService;

        [SetUp]
        public void SetUp()
        {
            this.userService = new UserService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsCorrectUsers()
        {
            // Act
            UserFormModel result = await this.userService.GetUsersToAddAsync(this.testDb.LondonChatRoom.Id);

            // Assert: only Maria is not a member of the London room
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(result.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(result.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
            Assert.That(result.Users.Single().UserName, Is.EqualTo(this.testDb.UserMaria.UserName));
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsNullForMissingRoom()
        {
            Assert.That(await this.userService.GetUsersToAddAsync(999), Is.Null);
        }

        [Test]
        public async Task Test_AddUserToRoom_AddsCorrectly()
        {
            // Act
            MembershipResult result = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            // Assert
            Assert.That(result, Is.EqualTo(MembershipResult.Success));
            Assert.That(await this.MembersOf(this.testDb.LondonChatRoom.Id), Is.EquivalentTo(new[]
            {
                this.testDb.GuestUser.Id, this.testDb.GuestUserTwo.Id, this.testDb.UserMaria.Id,
            }));

            UserFormModel usersToAdd = await this.userService.GetUsersToAddAsync(this.testDb.LondonChatRoom.Id);
            Assert.That(usersToAdd.Users, Is.Empty);
        }

        [Test]
        public async Task Test_AddUserToRoom_DuplicateIsRejected()
        {
            MembershipResult result = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.AlreadyMember));
            Assert.That(await this.MembersOf(this.testDb.LondonChatRoom.Id), Has.Length.EqualTo(2));
        }

        [Test]
        public async Task Test_AddUserToRoom_InvalidRoomOrUserIsRejected()
        {
            MembershipResult missingRoom = await this.userService.AddUserToRoomAsync(
                999, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);
            MembershipResult missingUser = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, "no-such-user", this.testDb.GuestUser.Id);
            MembershipResult emptyUser = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, null, this.testDb.GuestUser.Id);

            Assert.That(missingRoom, Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(missingUser, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(emptyUser, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(await this.FreshContext().ChatRoomsUsers.CountAsync(), Is.EqualTo(4));
        }

        [Test]
        public async Task Test_AddUserToRoom_NonOwnerIsRejected()
        {
            // GuestUserTwo is a member, but not the owner, of the London room
            MembershipResult result = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id, this.testDb.GuestUserTwo.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That(await this.MembersOf(this.testDb.LondonChatRoom.Id), Does.Not.Contain(this.testDb.UserMaria.Id));
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsCorrectUsers()
        {
            // Act
            UserFormModel result = await this.userService.GetUsersToRemoveAsync(this.testDb.LondonChatRoom.Id);

            // Assert: the owner (GuestUser) cannot be removed, so only GuestUserTwo is listed
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(result.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(result.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.GuestUserTwo.Id }));
            Assert.That(result.Users.Single().UserName, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsNullForMissingRoom()
        {
            Assert.That(await this.userService.GetUsersToRemoveAsync(999), Is.Null);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_RemovesCorrectly()
        {
            // Act
            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            // Assert
            Assert.That(result, Is.EqualTo(MembershipResult.Success));
            Assert.That(await this.MembersOf(this.testDb.LondonChatRoom.Id),
                Is.EqualTo(new[] { this.testDb.GuestUser.Id }));
            // Membership in the other room is untouched
            Assert.That(await this.MembersOf(this.testDb.UniChatRoom.Id), Does.Contain(this.testDb.GuestUserTwo.Id));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_InvalidCasesAreRejected()
        {
            MembershipResult missingRoom = await this.userService.RemoveUserFromRoomAsync(
                999, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);
            MembershipResult missingUser = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.LondonChatRoom.Id, "no-such-user", this.testDb.GuestUser.Id);
            MembershipResult notMember = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);
            MembershipResult owner = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.GuestUser.Id, this.testDb.GuestUser.Id);

            Assert.That(missingRoom, Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(missingUser, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(notMember, Is.EqualTo(MembershipResult.NotMember));
            Assert.That(owner, Is.EqualTo(MembershipResult.CannotRemoveOwner));
            Assert.That(await this.FreshContext().ChatRoomsUsers.CountAsync(), Is.EqualTo(4));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NonOwnerIsRejected()
        {
            // GuestUserTwo tries to remove the owner of a room they do not own
            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.GuestUser.Id, this.testDb.GuestUserTwo.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That(await this.MembersOf(this.testDb.LondonChatRoom.Id), Has.Length.EqualTo(2));
        }

        private async Task<string[]> MembersOf(int chatRoomId)
        {
            using ApplicationDbContext context = this.FreshContext();

            return await context.ChatRoomsUsers
                .Where(cu => cu.ChatRoomId == chatRoomId)
                .Select(cu => cu.ChatUserId)
                .ToArrayAsync();
        }
    }
}
