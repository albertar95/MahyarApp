using Mahyar.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Mahyar.Infrastructure.Tests.Identity
{
    /// <summary>Rules of <see cref="CommonPasswordValidator"/> (D46, F60).</summary>
    public sealed class CommonPasswordValidatorTests
    {
        private static readonly MahyarAccount Account = new();

        private static Task<IdentityResult> Validate(CommonPasswordValidator validator, string? password) =>
            validator.ValidateAsync(null!, Account, password);

        [Fact]
        public async Task Listed_password_is_rejected_with_the_password_too_common_code()
        {
            var validator = new CommonPasswordValidator(new[] { "password1234" });

            var result = await Validate(validator, "password1234");

            Assert.False(result.Succeeded);
            Assert.Equal("PasswordTooCommon", Assert.Single(result.Errors).Code);
            Assert.Equal(CommonPasswordValidator.ErrorCode, result.Errors.Single().Code);
        }

        [Fact]
        public async Task Case_and_surrounding_spaces_are_ignored()
        {
            var validator = new CommonPasswordValidator(new[] { "password1234" });

            var result = await Validate(validator, " PASSWORD1234 ");

            Assert.False(result.Succeeded);
            Assert.Equal("PasswordTooCommon", result.Errors.Single().Code);
        }

        [Fact]
        public async Task List_entries_are_trimmed_and_empty_lines_ignored()
        {
            var validator = new CommonPasswordValidator(new[] { "  Secret-Word-1 ", "", "   " });

            Assert.False((await Validate(validator, "secret-word-1")).Succeeded);
            Assert.True((await Validate(validator, "   ")).Succeeded);
        }

        [Fact]
        public async Task Unlisted_password_is_accepted()
        {
            var validator = new CommonPasswordValidator(new[] { "password1234" });

            var result = await Validate(validator, "Correct-Horse-9x");

            Assert.True(result.Succeeded);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Null_empty_or_whitespace_password_is_accepted(string? password)
        {
            var validator = new CommonPasswordValidator(new[] { "password1234" });

            var result = await Validate(validator, password);

            Assert.True(result.Succeeded);
        }

        [Fact]
        public async Task Parameterless_constructor_loads_the_embedded_list()
        {
            var validator = new CommonPasswordValidator();

            var rejected = await Validate(validator, "1234567890");
            var accepted = await Validate(validator, "Correct-Horse-9x");

            Assert.False(rejected.Succeeded);
            Assert.Equal("PasswordTooCommon", rejected.Errors.Single().Code);
            Assert.True(accepted.Succeeded);
        }

        [Fact]
        public async Task Registration_in_dependency_injection_uses_the_embedded_list()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDbContext<MahyarIdentityDbContext>(options =>
                options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
            services.AddIdentityCore<MahyarAccount>()
                .AddEntityFrameworkStores<MahyarIdentityDbContext>();
            services.AddScoped<IPasswordValidator<MahyarAccount>>(_ => new CommonPasswordValidator());

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<MahyarAccount>>();

            var validator = Assert.Single(manager.PasswordValidators.OfType<CommonPasswordValidator>());
            var result = await validator.ValidateAsync(manager, Account, "1234567890");

            Assert.False(result.Succeeded);
            Assert.Equal("PasswordTooCommon", result.Errors.Single().Code);
        }
    }
}
