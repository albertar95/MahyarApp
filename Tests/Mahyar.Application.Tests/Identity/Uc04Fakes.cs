using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Identity;
using Mahyar.Domain.Identity;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Identity
{
    /// <summary>
    /// In-memory ports for the UC-04 tests: the authentication gateway, the token issuer and a user lookup.
    /// FakeUserRepository is not reused because its GetByIdAsync throws. Calls go to a shared log.
    /// </summary>
    public sealed class Uc04Fakes : IAuthenticationGateway, IAccessTokenIssuer, IUserRepository
    {
        public static readonly UserId KnownUserId = UserId.From(new Guid("11111111-1111-1111-1111-111111111111"));

        private readonly List<string> _calls;

        public Uc04Fakes(List<string> calls)
        {
            _calls = calls;
        }

        /// <summary>Result returned by AuthenticateAsync. Defaults to success for <see cref="KnownUserId"/> with the role "User".</summary>
        public AuthenticationResult GatewayResult { get; set; } =
            AuthenticationResult.Success(KnownUserId, new[] { "User" });

        /// <summary>Token returned by Issue.</summary>
        public AccessToken Token { get; set; } =
            new("token-value", new DateTime(2026, 1, 1, 0, 15, 0, DateTimeKind.Utc));

        /// <summary>Users returned by GetByIdAsync.</summary>
        public List<User> Stored { get; } = new List<User>();

        public Email? LastEmail { get; private set; }

        public string? LastPassword { get; private set; }

        public UserId? IssuedFor { get; private set; }

        public IReadOnlyCollection<string>? IssuedRoles { get; private set; }

        /// <summary>Builds a Domain User with the given id, for use in the Stored list.</summary>
        public static User CreateUser(UserId id) =>
            User.Register(
                id,
                Email.Create("ali@example.com"),
                DisplayName.Create("Ali"),
                Language.Create("fa"),
                TimeZoneId.Create("UTC"));

        public Task<AuthenticationResult> AuthenticateAsync(Email email, string password, CancellationToken cancellationToken)
        {
            _calls.Add("Authenticate");
            LastEmail = email;
            LastPassword = password;
            return Task.FromResult(GatewayResult);
        }

        public AccessToken Issue(UserId userId, IReadOnlyCollection<string> roles)
        {
            _calls.Add("Issue");
            IssuedFor = userId;
            IssuedRoles = roles;
            return Token;
        }

        public Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken)
        {
            _calls.Add("GetById");
            return Task.FromResult(Stored.Find(user => user.Id == id));
        }

        public Task<bool> ExistsByEmailAsync(Email email, CancellationToken cancellationToken)
        {
            throw new NotSupportedException("UC-04 does not check whether an email exists.");
        }

        public void Add(User user)
        {
            throw new NotSupportedException("UC-04 does not add users.");
        }

        public void Remove(User user) => throw new NotSupportedException("These tests do not remove users.");
    }
}
