using Mahyar.Application.Common;
using Mahyar.Application.Identity;
using Mahyar.Application.Identity.Uc02UpdateProfile;
using Mahyar.Application.Tests.Fakes;
using Mahyar.Domain.Identity;
using Mahyar.Domain.Identity.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Identity
{
    public class Uc02UpdateProfileHandlerTests
    {
        private readonly List<string> _calls = new List<string>();
        private readonly FakeUserRepository _users;
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly User _user;
        private readonly Uc02UpdateProfileHandler _handler;

        public Uc02UpdateProfileHandlerTests()
        {
            _user = User.Register(
                UserId.New(),
                Email.Create("a@example.com"),
                DisplayName.Create("Ali"),
                Language.Create("fa"),
                TimeZoneId.Create("Asia/Tehran"));

            // The registration event is not under test here.
            _user.ClearDomainEvents();

            _users = new FakeUserRepository(_user);
            _unitOfWork = new FakeUnitOfWork(_calls);
            _handler = new Uc02UpdateProfileHandler(_users, _unitOfWork);
        }

        private static Uc02UpdateProfileCommand CommandFor(Guid userId, string displayName = "Sara", string? bio = "Hello", string? avatarUrl = "https://example.com/a.png") =>
            new(userId, displayName, bio, avatarUrl);

        [Fact]
        public async Task HandleAsync_UserExists_SavesOnceAndReturnsNewValues()
        {
            var result = await _handler.HandleAsync(CommandFor(_user.Id.Value), CancellationToken.None);

            Assert.Equal(new Uc02UpdateProfileResult(_user.Id.Value, "Sara", "Hello", "https://example.com/a.png"), result);
            Assert.Equal(new[] { "SaveChanges" }, _calls);
        }

        [Fact]
        public async Task HandleAsync_NullBioAndAvatar_ClearsPreviousValues()
        {
            await _handler.HandleAsync(CommandFor(_user.Id.Value), CancellationToken.None);

            var result = await _handler.HandleAsync(
                CommandFor(_user.Id.Value, bio: null, avatarUrl: null),
                CancellationToken.None);

            Assert.Null(result.Bio);
            Assert.Null(result.AvatarUrl);
            Assert.Null(_user.Profile.Bio);
            Assert.Null(_user.Profile.AvatarUrl);
        }

        [Fact]
        public async Task HandleAsync_UserMissing_ThrowsNotFound()
        {
            var handler = new Uc02UpdateProfileHandler(new FakeUserRepository(null), _unitOfWork);

            var ex = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(CommandFor(UserId.New().Value), CancellationToken.None));

            Assert.Equal("identity.user_not_found", ex.Code);
            Assert.Empty(_calls);
        }

        [Fact]
        public async Task HandleAsync_EmptyDisplayName_ThrowsArgumentException_AndDoesNotSave()
        {
            await Assert.ThrowsAsync<ArgumentException>(
                () => _handler.HandleAsync(CommandFor(_user.Id.Value, displayName: string.Empty), CancellationToken.None));

            Assert.Empty(_calls);
        }

        [Fact]
        public async Task HandleAsync_ValidCommand_RaisesUserProfileUpdated()
        {
            await _handler.HandleAsync(CommandFor(_user.Id.Value), CancellationToken.None);

            var evt = Assert.IsType<UserProfileUpdated>(Assert.Single(_user.DomainEvents));
            Assert.Equal(_user.Id, evt.UserId);
        }

        /// <summary>In-memory IUserRepository. Returns the stored user for its id, or null when none is stored.</summary>
        private sealed class FakeUserRepository : IUserRepository
        {
            private readonly User? _stored;

            public FakeUserRepository(User? stored)
            {
                _stored = stored;
            }

            public Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken)
            {
                var found = _stored is not null && _stored.Id == id ? _stored : null;
                return Task.FromResult<User?>(found);
            }

            public Task<bool> ExistsByEmailAsync(Email email, CancellationToken cancellationToken) =>
                throw new NotSupportedException();

            public void Add(User user) => throw new NotSupportedException();

            public void Remove(User user) => throw new NotSupportedException("These tests do not remove users.");
        }
    }
}
