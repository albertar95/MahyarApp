using Mahyar.Domain.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Identity
{
    /// <summary>
    /// Profile information owned by a User (see Entities.txt: "User └── UserProfile").
    /// It shares its owner's identity since it never exists independently of a User.
    /// </summary>
    public sealed class UserProfile : Entity<UserId>
    {
        public DisplayName DisplayName { get; private set; }
        public string? Bio { get; private set; }
        public string? AvatarUrl { get; private set; }

        // EF Core materialisation only.
        private UserProfile()
            : base(default)
        {
            DisplayName = null!;
        }

        internal UserProfile(UserId userId, DisplayName displayName, string? bio, string? avatarUrl)
            : base(userId)
        {
            DisplayName = displayName;
            Bio = bio;
            AvatarUrl = avatarUrl;
        }

        internal void Update(DisplayName displayName, string? bio, string? avatarUrl)
        {
            DisplayName = displayName;
            Bio = bio;
            AvatarUrl = avatarUrl;
        }
    }
}
