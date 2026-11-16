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

        /// <summary>Users returned by GetByIdAsync. UC-01 does not read users; the clean-up tests do.</summary>
        public Dictionary<UserId, User> Stored { get; } = new();

        /// <summary>Users passed to Remove, in call order.</summary>
        public List<User> Removed { get; } = new List<User>();

        /// <summary>When on, Remove throws InvalidOperationException instead of recording the user.</summary>
        public bool ThrowOnRemove { get; set; }

        /// <summary>Returns the stored user with this id, or null when there is none.</summary>
        public Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken)
        {
            _calls.Add("GetById");
            Stored.TryGetValue(id, out var user);
            return Task.FromResult(user);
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

        public void Remove(User user)
        {
            _calls.Add("Remove");
            if (ThrowOnRemove)
            {
                throw new InvalidOperationException("The user could not be removed.");
            }

            Removed.Add(user);
        }
    }
}
