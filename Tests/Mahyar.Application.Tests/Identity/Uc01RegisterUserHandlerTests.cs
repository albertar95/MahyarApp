using Mahyar.Application.Common;
using Mahyar.Application.Identity;
using Mahyar.Application.Identity.Uc01RegisterUser;
using Mahyar.Application.Tests.Fakes;
using Mahyar.Domain.Identity.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Identity
{
    public class Uc01RegisterUserHandlerTests
    {
        private static readonly string[] HappyPathCalls =
        {
            "ExistsByEmail", "CreateDisabledAccount", "Add", "SaveChanges", "EnableAccount"
        };

        private readonly List<string> _calls = new List<string>();
        private readonly FakeUserRepository _users;
        private readonly FakeAccountGateway _accounts;
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly Uc01RegisterUserHandler _handler;

        public Uc01RegisterUserHandlerTests()
        {
            _users = new FakeUserRepository(_calls);
            _accounts = new FakeAccountGateway(_calls);
            _unitOfWork = new FakeUnitOfWork(_calls);
            _handler = new Uc01RegisterUserHandler(_users, _accounts, _unitOfWork);
        }

        private static Uc01RegisterUserCommand ValidCommand() =>
            new("ali@example.com", "P@ssw0rd!", "Ali", "fa", "UTC");

        [Fact]
        public async Task Register_happy_path_calls_ports_in_order()
        {
            await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

            Assert.Equal(HappyPathCalls, _calls);
        }

        [Fact]
        public async Task Register_happy_path_returns_the_id_of_the_created_account()
        {
            var result = await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

            Assert.NotNull(_accounts.CreatedUserId);
            Assert.Equal(_accounts.CreatedUserId.Value.Value, result.UserId);
            Assert.NotEqual(Guid.Empty, result.UserId);
        }

        [Fact]
        public async Task Register_passes_the_normalised_email_and_the_password_to_the_gateway()
        {
            await _handler.HandleAsync(ValidCommand() with { Email = "  Ali@Example.COM " }, CancellationToken.None);

            Assert.Equal("ali@example.com", _accounts.CreatedEmail?.Value);
            Assert.Equal("P@ssw0rd!", _accounts.CreatedPassword);
        }

        [Fact]
        public async Task Register_happy_path_adds_a_user_that_raised_UserRegistered()
        {
            var result = await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

            var user = Assert.Single(_users.Added);
            Assert.Equal(result.UserId, user.Id.Value);

            var evt = Assert.IsType<UserRegistered>(Assert.Single(user.DomainEvents));
            Assert.Equal(user.Id, evt.UserId);
            Assert.Equal("ali@example.com", evt.Email.Value);
            Assert.Equal(Language.Create("fa"), evt.Language);
        }

        [Fact]
        public async Task Register_existing_email_throws_ConflictException_and_creates_no_account()
        {
            _users.EmailExists = true;

            var ex = await Assert.ThrowsAsync<ConflictException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Equal("identity.account_exists", ex.Code);
            Assert.Equal(new[] { "ExistsByEmail" }, _calls);
            Assert.Empty(_users.Added);
        }

        [Fact]
        public async Task Register_gateway_reporting_DuplicateEmail_throws_ConflictException()
        {
            _accounts.CreationResult = AccountCreationResult.Failed(AccountCreationFailure.DuplicateEmail);

            var ex = await Assert.ThrowsAsync<ConflictException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Equal("identity.account_exists", ex.Code);
            Assert.Equal(new[] { "ExistsByEmail", "CreateDisabledAccount" }, _calls);
            Assert.Empty(_users.Added);
        }

        [Fact]
        public async Task Register_gateway_reporting_PasswordRejected_throws_ValidationException_with_code()
        {
            _accounts.CreationResult = AccountCreationResult.Failed(AccountCreationFailure.PasswordRejected);

            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Equal("identity.password_rejected", ex.Code);
            Assert.Equal(new[] { "ExistsByEmail", "CreateDisabledAccount" }, _calls);
            Assert.Empty(_users.Added);
        }

        [Fact]
        public async Task Register_gateway_reporting_ProviderUnavailable_throws_IdentityProviderUnavailableException()
        {
            _accounts.CreationResult = AccountCreationResult.Failed(AccountCreationFailure.ProviderUnavailable);

            await Assert.ThrowsAsync<IdentityProviderUnavailableException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Equal(new[] { "ExistsByEmail", "CreateDisabledAccount" }, _calls);
            Assert.Empty(_users.Added);
        }

        [Fact]
        public async Task Register_gateway_failure_without_a_value_throws_IdentityProviderUnavailableException()
        {
            _accounts.CreationResult = new AccountCreationResult(false, null);

            await Assert.ThrowsAsync<IdentityProviderUnavailableException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Equal(new[] { "ExistsByEmail", "CreateDisabledAccount" }, _calls);
        }

        [Fact]
        public async Task Register_save_failure_deletes_the_disabled_account_and_rethrows_the_same_exception()
        {
            _unitOfWork.ThrowOnSave = true;

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Same(_unitOfWork.SaveException, ex);
            Assert.Equal(
                new[] { "ExistsByEmail", "CreateDisabledAccount", "Add", "SaveChanges", "Remove", "SaveChanges", "DeleteAccount" },
                _calls);
        }

        [Fact]
        public async Task Register_enable_failure_deletes_the_disabled_account_and_rethrows_the_same_exception()
        {
            _accounts.ThrowOnEnable = true;

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Same(_accounts.EnableException, ex);
            Assert.Equal(
                new[] { "ExistsByEmail", "CreateDisabledAccount", "Add", "SaveChanges", "EnableAccount", "Remove", "SaveChanges", "DeleteAccount" },
                _calls);
        }

        [Fact]
        public async Task HandleAsync_EnableFails_RemovesUserThenDeletesAccount()
        {
            _accounts.ThrowOnEnable = true;

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            var removeAt = _calls.IndexOf("Remove");
            var deleteAt = _calls.IndexOf("DeleteAccount");
            Assert.NotEqual(-1, removeAt);
            Assert.True(removeAt < deleteAt);
        }

        [Fact]
        public async Task HandleAsync_EnableFails_RemovesTheAddedUser()
        {
            _accounts.ThrowOnEnable = true;

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            var added = Assert.Single(_users.Added);
            var removed = Assert.Single(_users.Removed);
            Assert.Same(added, removed);
        }

        [Fact]
        public async Task HandleAsync_EnableFails_RethrowsTheEnableException()
        {
            _accounts.ThrowOnEnable = true;

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Same(_accounts.EnableException, ex);
        }

        [Fact]
        public async Task HandleAsync_SaveFails_RemovesTheUnsavedUser()
        {
            _unitOfWork.ThrowOnSave = true;

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Contains("Remove", _calls);
            Assert.Single(_users.Removed);
        }

        [Fact]
        public async Task HandleAsync_SaveFails_RethrowsTheSaveException()
        {
            _unitOfWork.ThrowOnSave = true;

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Same(_unitOfWork.SaveException, ex);
        }

        [Fact]
        public async Task HandleAsync_RemoveFails_StillDeletesTheAccount()
        {
            _accounts.ThrowOnEnable = true;
            _users.ThrowOnRemove = true;

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Contains("DeleteAccount", _calls);
        }

        [Fact]
        public async Task HandleAsync_RemoveFails_RethrowsTheEnableException()
        {
            _accounts.ThrowOnEnable = true;
            _users.ThrowOnRemove = true;

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Same(_accounts.EnableException, ex);
        }

        [Fact]
        public async Task Register_compensation_delete_uses_CancellationToken_None_not_the_caller_token()
        {
            _accounts.ThrowOnEnable = true;
            using var cts = new CancellationTokenSource();

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(ValidCommand(), cts.Token));

            Assert.Equal(CancellationToken.None, _accounts.DeleteCancellationToken);
        }

        [Fact]
        public async Task Register_delete_failure_during_compensation_does_not_replace_the_original_exception()
        {
            _accounts.ThrowOnEnable = true;
            _accounts.ThrowOnDelete = true;

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Same(_accounts.EnableException, ex);
            Assert.Contains("DeleteAccount", _calls);
        }

        [Fact]
        public async Task Register_invalid_email_throws_ArgumentException_before_any_port_is_called()
        {
            await Assert.ThrowsAsync<ArgumentException>(
                () => _handler.HandleAsync(ValidCommand() with { Email = "not-an-email" }, CancellationToken.None));

            Assert.Empty(_calls);
        }

        [Fact]
        public async Task Register_invalid_display_name_throws_ArgumentException_before_any_port_is_called()
        {
            await Assert.ThrowsAsync<ArgumentException>(
                () => _handler.HandleAsync(ValidCommand() with { DisplayName = "A" }, CancellationToken.None));

            Assert.Empty(_calls);
        }
    }
}
