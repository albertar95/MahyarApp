using Mahyar.Application.Common;
using Mahyar.Application.Identity;
using Mahyar.Application.Identity.Uc03UpdatePreferences;
using Mahyar.Application.Tests.Fakes;
using Mahyar.Domain.Identity;
using Mahyar.Domain.Identity.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Identity
{
    public class Uc03UpdatePreferencesHandlerTests
    {
        private readonly List<string> _calls = new List<string>();
        private readonly FakeUserRepository _users;
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly User _user;
        private readonly Uc03UpdatePreferencesHandler _handler;

        public Uc03UpdatePreferencesHandlerTests()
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
            _handler = new Uc03UpdatePreferencesHandler(_users, _unitOfWork);
        }

        private static Uc03UpdatePreferencesCommand CommandFor(Guid userId, string theme = "dark") =>
            new(userId, "fa", theme, true);

        [Fact]
        public async Task HandleAsync_DarkThemeInLowerCase_UpdatesAndReturnsPreferences()
        {
            var result = await _handler.HandleAsync(CommandFor(_user.Id.Value, theme: "dark"), CancellationToken.None);

            Assert.Equal(new Uc03UpdatePreferencesResult(_user.Id.Value, "fa", "Dark", true), result);
        }

        [Fact]
        public async Task HandleAsync_ValidCommand_SavesOnce()
        {
            await _handler.HandleAsync(CommandFor(_user.Id.Value), CancellationToken.None);

            Assert.Equal(new[] { "SaveChanges" }, _calls);
        }

        [Fact]
        public async Task HandleAsync_UnknownTheme_ThrowsValidationException_AndDoesNotSave()
        {
            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => _handler.HandleAsync(CommandFor(_user.Id.Value, theme: "blue"), CancellationToken.None));

            Assert.Equal("identity.invalid_theme", ex.Code);
            Assert.Empty(_calls);
        }

        [Fact]
        public async Task HandleAsync_UserMissing_ThrowsNotFound()
        {
            var handler = new Uc03UpdatePreferencesHandler(new FakeUserRepository(null), _unitOfWork);

            var ex = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(CommandFor(UserId.New().Value), CancellationToken.None));

            Assert.Equal("identity.user_not_found", ex.Code);
            Assert.Empty(_calls);
        }

        [Fact]
        public async Task HandleAsync_ValidCommand_RaisesUserPreferencesUpdated()
        {
            await _handler.HandleAsync(CommandFor(_user.Id.Value), CancellationToken.None);

            var evt = Assert.IsType<UserPreferencesUpdated>(Assert.Single(_user.DomainEvents));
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
