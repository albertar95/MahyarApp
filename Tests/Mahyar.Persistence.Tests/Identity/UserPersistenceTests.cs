using Mahyar.Application.Common;
using Mahyar.Domain.Identity;
using Mahyar.Domain.Identity.Events;
using Mahyar.Domain.SharedKernel;
using Mahyar.Persistence.Identity;
using Mahyar.Persistence.Tests.Fakes;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.Tests.Identity
{
    public class UserPersistenceTests
    {
        private static MahyarDbContext CreateContext(string databaseName)
        {
            var options = new DbContextOptionsBuilder<MahyarDbContext>()
                .UseInMemoryDatabase(databaseName)
                .Options;

            return new MahyarDbContext(options);
        }

        private static User NewUser(string email, string displayName = "Ali") =>
            User.Register(
                UserId.New(),
                Email.Create(email),
                DisplayName.Create(displayName),
                Language.Persian,
                TimeZoneId.Create("UTC"));

        [Fact]
        public async Task SaveChanges_dispatches_exactly_one_UserRegistered_and_clears_the_user_events()
        {
            using var context = CreateContext(Guid.NewGuid().ToString());
            var dispatcher = new FakeDomainEventDispatcher();
            var unitOfWork = new UnitOfWork(context, dispatcher);
            var user = NewUser("ali@example.com");

            new UserRepository(context).Add(user);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);

            var dispatched = Assert.IsType<UserRegistered>(Assert.Single(dispatcher.Dispatched));
            Assert.Equal(user.Id, dispatched.UserId);
            Assert.Empty(user.DomainEvents);
        }

        [Fact]
        public async Task SaveChanges_lets_a_dispatch_failure_propagate_and_keeps_the_events()
        {
            using var context = CreateContext(Guid.NewGuid().ToString());
            var dispatcher = new FakeDomainEventDispatcher { ThrowOnDispatch = true };
            var unitOfWork = new UnitOfWork(context, dispatcher);
            var user = NewUser("ali@example.com");

            new UserRepository(context).Add(user);

            var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
                () => unitOfWork.SaveChangesAsync(CancellationToken.None));

            Assert.Same(dispatcher.DispatchException, thrown);
            // The events were not cleared, so they are not lost silently.
            Assert.Single(user.DomainEvents);
        }

        [Fact]
        public async Task ExistsByEmailAsync_is_true_for_a_saved_email_and_false_for_another()
        {
            var databaseName = Guid.NewGuid().ToString();
            using (var writeContext = CreateContext(databaseName))
            {
                var unitOfWork = new UnitOfWork(writeContext, new FakeDomainEventDispatcher());
                new UserRepository(writeContext).Add(NewUser("ali@example.com"));
                await unitOfWork.SaveChangesAsync(CancellationToken.None);
            }

            using var readContext = CreateContext(databaseName);
            var repository = new UserRepository(readContext);

            Assert.True(await repository.ExistsByEmailAsync(Email.Create("ali@example.com"), CancellationToken.None));
            Assert.False(await repository.ExistsByEmailAsync(Email.Create("sara@example.com"), CancellationToken.None));
        }

        [Fact]
        public async Task GetByIdAsync_returns_the_saved_user_with_its_profile_loaded()
        {
            var databaseName = Guid.NewGuid().ToString();
            var user = NewUser("ali@example.com", "Ali");
            using (var writeContext = CreateContext(databaseName))
            {
                var unitOfWork = new UnitOfWork(writeContext, new FakeDomainEventDispatcher());
                new UserRepository(writeContext).Add(user);
                await unitOfWork.SaveChangesAsync(CancellationToken.None);
            }

            // A separate context, so the result is read from the store and not from the change tracker.
            using var readContext = CreateContext(databaseName);
            var loaded = await new UserRepository(readContext).GetByIdAsync(user.Id, CancellationToken.None);

            Assert.NotNull(loaded);
            Assert.Equal(user.Id, loaded!.Id);
            Assert.Equal("ali@example.com", loaded.Email.Value);
            Assert.NotNull(loaded.Profile);
            Assert.Equal("Ali", loaded.Profile.DisplayName.Value);
        }
    }
}
