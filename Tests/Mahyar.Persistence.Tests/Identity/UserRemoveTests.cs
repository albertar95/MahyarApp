using Mahyar.Domain.Identity;
using Mahyar.Domain.SharedKernel;
using Mahyar.Persistence.Identity;
using Mahyar.Persistence.Tests.Fakes;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.Tests.Identity
{
    public class UserRemoveTests
    {
        private static MahyarDbContext CreateContext(string databaseName)
        {
            var options = new DbContextOptionsBuilder<MahyarDbContext>()
                .UseInMemoryDatabase(databaseName)
                .Options;

            return new MahyarDbContext(options);
        }

        private static User NewUser(string email) =>
            User.Register(
                UserId.New(),
                Email.Create(email),
                DisplayName.Create("Ali"),
                Language.Persian,
                TimeZoneId.Create("UTC"));

        [Fact]
        public async Task Remove_SavedInANewContext_DeletesTheUserAndItsProfile()
        {
            var databaseName = Guid.NewGuid().ToString();
            var user = NewUser("gone@example.com");
            using (var addContext = CreateContext(databaseName))
            {
                new UserRepository(addContext).Add(user);
                await new UnitOfWork(addContext, new FakeDomainEventDispatcher()).SaveChangesAsync(CancellationToken.None);
            }

            using (var removeContext = CreateContext(databaseName))
            {
                var repository = new UserRepository(removeContext);
                var stored = await repository.GetByIdAsync(user.Id, CancellationToken.None);
                repository.Remove(stored!);
                await new UnitOfWork(removeContext, new FakeDomainEventDispatcher()).SaveChangesAsync(CancellationToken.None);
            }

            // A third context, so the result is read from the store and not from the change tracker.
            using var checkContext = CreateContext(databaseName);
            Assert.Null(await new UserRepository(checkContext).GetByIdAsync(user.Id, CancellationToken.None));
            Assert.Empty(await checkContext.Set<UserProfile>().ToListAsync());
        }
    }
}
