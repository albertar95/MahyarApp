using Mahyar.Application.Identity;
using Mahyar.Domain.Identity;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Fakes
{
    /// <summary>In-memory IUserRepository. Records its calls in a log shared with the other fakes.</summary>
    public sealed class FakeUserRepository : IUserRepository
    {
        private readonly List<string> _calls;

        public FakeUserRepository(List<string> calls)
        {
            _calls = calls;
        }

        /// <summary>Value returned by ExistsByEmailAsync.</summary>
        public bool EmailExists { get; set; }

        public Email? LastEmailQueried { get; private set; }

        public List<User> Added { get; } = new List<User>();

        public Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken)
        {
            throw new NotSupportedException("UC-01 does not read users by id.");
        }

        public Task<bool> ExistsByEmailAsync(Email email, CancellationToken cancellationToken)
        {
            _calls.Add("ExistsByEmail");
            LastEmailQueried = email;
            return Task.FromResult(EmailExists);
        }

        public void Add(User user)
        {
            _calls.Add("Add");
            Added.Add(user);
        }
    }
}
