using Microsoft.AspNetCore.Identity;

namespace Mahyar.Infrastructure.Identity
{
    /// <summary>
    /// Rejects the most common passwords (local list only, D46; no external calls).
    /// The comparison is case-insensitive on the trimmed password (F60). The password is never
    /// logged or placed in a message.
    /// </summary>
    public sealed class CommonPasswordValidator : IPasswordValidator<MahyarAccount>
    {
        public const string ErrorCode = "PasswordTooCommon";

        private const string ResourceName = "Mahyar.Infrastructure.Identity.CommonPasswords.txt";

        private static readonly Lazy<HashSet<string>> EmbeddedList = new(LoadEmbeddedList);

        private readonly Lazy<HashSet<string>> _passwords;

        public CommonPasswordValidator()
        {
            _passwords = EmbeddedList;
        }

        public CommonPasswordValidator(IEnumerable<string> passwords)
        {
            ArgumentNullException.ThrowIfNull(passwords);
            var set = Build(passwords);
            _passwords = new Lazy<HashSet<string>>(() => set);
        }

        public Task<IdentityResult> ValidateAsync(UserManager<MahyarAccount> manager, MahyarAccount user, string? password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                return Task.FromResult(IdentityResult.Success);
            }

            if (_passwords.Value.Contains(password.Trim()))
            {
                return Task.FromResult(IdentityResult.Failed(new IdentityError
                {
                    Code = ErrorCode,
                    Description = "The password is too common."
                }));
            }

            return Task.FromResult(IdentityResult.Success);
        }

        private static HashSet<string> Build(IEnumerable<string> passwords)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in passwords)
            {
                var trimmed = entry?.Trim();
                if (!string.IsNullOrEmpty(trimmed))
                {
                    set.Add(trimmed);
                }
            }

            return set;
        }

        private static HashSet<string> LoadEmbeddedList()
        {
            using var stream = typeof(CommonPasswordValidator).Assembly.GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException("The common-password list resource is missing.");
            using var reader = new StreamReader(stream);

            var lines = new List<string>();
            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                lines.Add(line);
            }

            return Build(lines);
        }
    }
}
