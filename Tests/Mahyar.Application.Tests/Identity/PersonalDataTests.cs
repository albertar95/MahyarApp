using System.IO.Compression;
using Mahyar.Application.Common;
using Mahyar.Application.Identity;
using Mahyar.Application.Identity.PersonalData;
using Mahyar.Application.Identity.Tokens;
using Mahyar.Application.Identity.Uc55ExportMyData;
using Mahyar.Application.Identity.Uc56DeleteMyAccount;
using Mahyar.Application.Tests.Fakes;
using Mahyar.Application.Tests.Identity.Tokens;
using Mahyar.Domain.Identity;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Identity
{
    /// <summary>UC-55 and UC-56 handlers and background processors.</summary>
    public class PersonalDataTests
    {
        private static readonly DateTimeOffset Start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        private readonly List<string> _calls = new();
        private readonly Clock _clock = new() { Now = Start };
        private readonly PersonalDataOptions _options = new();
        private readonly FakeUserRepository _users;
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly FakeExportStore _exports = new();
        private readonly FakeSection _section;
        private readonly FakeAccountGateway _accounts;
        private readonly FakeAuthentication _authentication = new();
        private readonly FakeRefreshTokenService _tokens = new();
        private readonly User _user;

        public PersonalDataTests()
        {
            _users = new FakeUserRepository(_calls);
            _unitOfWork = new FakeUnitOfWork(_calls);
            _section = new FakeSection(_calls);
            _accounts = new FakeAccountGateway(_calls);
            _user = User.Register(
                UserId.New(),
                Email.Create("a@example.com"),
                DisplayName.Create("Ali"),
                Language.Create("fa"),
                TimeZoneId.Create("Asia/Tehran"));
            _users.Stored[_user.Id] = _user;
            _authentication.Result = AuthenticationResult.Success(_user.Id, new[] { "User" });
        }

        private Task<DataExportSummary> RequestExport() =>
            new Uc55RequestDataExportHandler(_users, _exports, _unitOfWork, _clock, _options)
                .HandleAsync(new Uc55RequestDataExportCommand(_user.Id.Value), CancellationToken.None);

        private DataExportProcessor Exporter() =>
            new(_exports, new IPersonalDataSection[] { _section }, _unitOfWork, _clock, _options);

        private Task<AccountDeletionState> RequestDeletion(string password = "secret-password") =>
            new Uc56RequestAccountDeletionHandler(_users, _authentication, _tokens, _unitOfWork, _clock, _options)
                .HandleAsync(new Uc56RequestAccountDeletionCommand(_user.Id.Value, password), CancellationToken.None);

        private AccountDeletionProcessor Deleter() =>
            new(new NoStatusQueries(), _users, new IPersonalDataSection[] { _section }, _exports, _accounts,
                _unitOfWork, _clock, _options);

        [Fact]
        public async Task RequestExport_WhileOneIsPending_IsRejected()
        {
            await RequestExport();

            var ex = await Assert.ThrowsAsync<ConflictException>(RequestExport);

            Assert.Equal("identity.export_in_progress", ex.Code);
        }

        [Fact]
        public async Task RequestExport_WithinTheCooldown_IsRejected_AndAllowedAfterIt()
        {
            var first = await RequestExport();
            await Exporter().ProcessAsync(first.Id, null, CancellationToken.None);

            var ex = await Assert.ThrowsAsync<ConflictException>(RequestExport);
            Assert.Equal("identity.export_limit_reached", ex.Code);

            _clock.Now = Start.AddHours(25);
            await RequestExport();
        }

        [Fact]
        public async Task ProcessExport_BuildsAZipWithAManifest()
        {
            var summary = await RequestExport();

            Assert.True(await Exporter().ProcessAsync(summary.Id, null, CancellationToken.None));

            var export = _exports.Items.Single();
            Assert.Equal(DataExportStatus.Ready, export.Status);
            Assert.Equal(Start.UtcDateTime.AddDays(7), export.ExpiresAtUtc);
            using var archive = new ZipArchive(new MemoryStream(export.Package!), ZipArchiveMode.Read);
            Assert.Equal(new[] { "fake.json", "manifest.json" }, archive.Entries.Select(e => e.Name));
        }

        [Fact]
        public async Task ProcessExport_WhenASectionFails_FailsAsAWhole_AndDoesNotCountToTheLimit()
        {
            var summary = await RequestExport();
            _section.ThrowOnCollect = true;
            Exception? reported = null;

            Assert.False(await Exporter().ProcessAsync(summary.Id, e => reported = e, CancellationToken.None));

            Assert.NotNull(reported);
            Assert.Null(_exports.Items.Single().Package);
            Assert.Equal(DataExportStatus.Failed, _exports.Items.Single().Status);
            await RequestExport();
        }

        [Fact]
        public async Task Download_OfAnotherUsersOrAnExpiredExport_IsNotFound()
        {
            var summary = await RequestExport();
            await Exporter().ProcessAsync(summary.Id, null, CancellationToken.None);
            var handler = new Uc55DownloadDataExportHandler(_exports, _clock);

            await Assert.ThrowsAsync<NotFoundException>(() => handler.HandleAsync(
                new Uc55DownloadDataExportQuery(Guid.NewGuid(), summary.Id), CancellationToken.None));

            _clock.Now = Start.AddDays(7);
            await Assert.ThrowsAsync<NotFoundException>(() => handler.HandleAsync(
                new Uc55DownloadDataExportQuery(_user.Id.Value, summary.Id), CancellationToken.None));
        }

        [Fact]
        public async Task RequestDeletion_WithTheRightPassword_SchedulesAndRevokesTokens()
        {
            var state = await RequestDeletion();

            Assert.Equal(Start.UtcDateTime.AddDays(30), state.ScheduledAtUtc);
            Assert.Equal(new[] { _user.Id }, _tokens.RevokedFor);
        }

        [Theory]
        [InlineData("")]
        [InlineData("wrong-password")]
        public async Task RequestDeletion_WithoutTheRightPassword_ChangesNothing(string password)
        {
            _authentication.Result = AuthenticationResult.Failed(AuthenticationFailure.InvalidCredentials);

            var ex = await Assert.ThrowsAsync<ValidationException>(() => RequestDeletion(password));

            Assert.Equal("identity.invalid_password", ex.Code);
            Assert.False(_user.IsPendingDeletion);
            Assert.Empty(_tokens.RevokedFor);
        }

        [Fact]
        public async Task RequestDeletion_WhenRevokingFails_LeavesTheAccountActive()
        {
            var handler = new Uc56RequestAccountDeletionHandler(
                _users, _authentication, new FailingTokens(), _unitOfWork, _clock, _options);

            await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(
                new Uc56RequestAccountDeletionCommand(_user.Id.Value, "secret-password"), CancellationToken.None));

            Assert.False(_user.IsPendingDeletion);
        }

        [Fact]
        public async Task Delete_InsideTheSafetyDelay_DoesNothing()
        {
            await RequestDeletion();
            _clock.Now = Start.AddDays(30).AddMinutes(4);

            Assert.False(await Deleter().DeleteAsync(_user.Id, CancellationToken.None));
        }

        [Fact]
        public async Task RequestExport_OnceDeletionIsDue_IsRejected()
        {
            await RequestDeletion();
            _clock.Now = Start.AddDays(30);

            var ex = await Assert.ThrowsAsync<ConflictException>(RequestExport);

            Assert.Equal("identity.deletion_in_progress", ex.Code);
        }

        [Fact]
        public async Task Delete_BeforeTheGracePeriodEnds_DoesNothing()
        {
            await RequestDeletion();
            _calls.Clear();

            Assert.False(await Deleter().DeleteAsync(_user.Id, CancellationToken.None));

            Assert.Empty(_users.Removed);
            Assert.Empty(_accounts.DeletedUserIds);
        }

        [Fact]
        public async Task Delete_WhenDue_RemovesDataThenAccountThenUser()
        {
            await RequestDeletion();
            _clock.Now = Start.AddDays(30).AddMinutes(5);
            _calls.Clear();

            Assert.True(await Deleter().DeleteAsync(_user.Id, CancellationToken.None));

            Assert.Equal(new[] { "GetById", "DeleteSection", "DeleteAccount", "Remove", "SaveChanges" }, _calls);
        }

        [Fact]
        public async Task Delete_WhenTheAccountCannotBeDeleted_KeepsTheUserForTheNextRun()
        {
            await RequestDeletion();
            _clock.Now = Start.AddDays(30).AddMinutes(5);
            _accounts.ThrowOnDelete = true;

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => Deleter().DeleteAsync(_user.Id, CancellationToken.None));

            Assert.Empty(_users.Removed);
        }

        private sealed class FailingTokens : IRefreshTokenService
        {
            public Task<IssuedRefreshToken> IssueAsync(UserId userId, CancellationToken cancellationToken) =>
                throw new NotSupportedException();

            public Task<RefreshTokenRotation> RotateAsync(string refreshToken, CancellationToken cancellationToken) =>
                throw new NotSupportedException();

            public Task RevokeAllAsync(UserId userId, CancellationToken cancellationToken) =>
                Task.FromException(new InvalidOperationException("The tokens could not be revoked."));
        }

        private sealed class Clock : TimeProvider
        {
            public DateTimeOffset Now { get; set; }

            public override DateTimeOffset GetUtcNow() => Now;
        }

        private sealed class FakeAuthentication : IAuthenticationGateway
        {
            public AuthenticationResult Result { get; set; } =
                AuthenticationResult.Failed(AuthenticationFailure.InvalidCredentials);

            public Task<AuthenticationResult> AuthenticateAsync(Email email, string password, CancellationToken cancellationToken) =>
                Task.FromResult(Result);
        }

        private sealed class FakeSection : IPersonalDataSection
        {
            private readonly List<string> _calls;

            public FakeSection(List<string> calls) => _calls = calls;

            public bool ThrowOnCollect { get; set; }

            public string Name => "fake";

            public Task<object> CollectAsync(UserId userId, CancellationToken cancellationToken) =>
                ThrowOnCollect
                    ? Task.FromException<object>(new InvalidOperationException("The data could not be read."))
                    : Task.FromResult<object>(new { Value = 1 });

            public Task DeleteAsync(UserId userId, CancellationToken cancellationToken)
            {
                _calls.Add("DeleteSection");
                return Task.CompletedTask;
            }
        }

        private sealed class FakeExportStore : IDataExportStore
        {
            public List<DataExport> Items { get; } = new();

            public void Add(DataExport export) => Items.Add(export);

            public Task<IReadOnlyList<DataExportSummary>> ListAsync(UserId userId, CancellationToken cancellationToken) =>
                Task.FromResult<IReadOnlyList<DataExportSummary>>(Items
                    .Where(e => e.UserId == userId)
                    .Select(e => new DataExportSummary(e.Id, e.Status, e.RequestedAtUtc, e.CompletedAtUtc, e.ExpiresAtUtc))
                    .ToList());

            public Task<DataExport?> FindOwnedAsync(UserId userId, Guid id, CancellationToken cancellationToken) =>
                Task.FromResult(Items.FirstOrDefault(e => e.Id == id && e.UserId == userId));

            public Task<DataExport?> FindAsync(Guid id, CancellationToken cancellationToken) =>
                Task.FromResult(Items.FirstOrDefault(e => e.Id == id));

            public Task<IReadOnlyList<Guid>> ListPendingIdsAsync(int maxCount, CancellationToken cancellationToken) =>
                Task.FromResult<IReadOnlyList<Guid>>(Items.Where(e => e.Status == DataExportStatus.Pending).Select(e => e.Id).ToList());

            public Task<int> DeleteExpiredAsync(DateTime nowUtc, CancellationToken cancellationToken) =>
                Task.FromResult(Items.RemoveAll(e => e.ExpiresAtUtc <= nowUtc));

            public Task DeleteAllForUserAsync(UserId userId, CancellationToken cancellationToken)
            {
                Items.RemoveAll(e => e.UserId == userId);
                return Task.CompletedTask;
            }
        }

        private sealed class NoStatusQueries : IAccountStatusQueries
        {
            public Task<AccountStatus> GetStatusAsync(UserId userId, CancellationToken cancellationToken) =>
                Task.FromResult(AccountStatus.Active);

            public Task<IReadOnlyList<UserId>> ListDueForDeletionAsync(DateTime nowUtc, int maxCount, CancellationToken cancellationToken) =>
                Task.FromResult<IReadOnlyList<UserId>>(Array.Empty<UserId>());
        }
    }
}
