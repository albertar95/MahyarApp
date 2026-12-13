using Mahyar.Domain.Identity;
using Mahyar.Domain.Identity.Events;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Tests.Identity
{
    public class UserDeletionTests
    {
        private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        private static readonly TimeSpan Grace = TimeSpan.FromDays(30);

        private static User NewUser()
        {
            var user = User.Register(
                UserId.New(),
                Email.Create("a@example.com"),
                DisplayName.Create("Ali"),
                Language.Create("fa"),
                TimeZoneId.Create("Asia/Tehran"));
            user.ClearDomainEvents();
            return user;
        }

        [Fact]
        public void RequestDeletion_SchedulesAfterTheGracePeriodAndRaisesTheEvent()
        {
            var user = NewUser();

            user.RequestDeletion(Now, Grace);

            Assert.True(user.IsPendingDeletion);
            Assert.Equal(Now, user.DeletionRequestedAtUtc);
            Assert.Equal(Now + Grace, user.ScheduledDeletionAtUtc);
            Assert.IsType<UserDeletionRequested>(Assert.Single(user.DomainEvents));
        }

        [Fact]
        public void RequestDeletion_Twice_Throws()
        {
            var user = NewUser();
            user.RequestDeletion(Now, Grace);

            Assert.Throws<InvalidOperationException>(() => user.RequestDeletion(Now, Grace));
        }

        [Fact]
        public void CancelDeletion_DuringGrace_ClearsTheDates()
        {
            var user = NewUser();
            user.RequestDeletion(Now, Grace);

            user.CancelDeletion(Now.AddDays(29));

            Assert.False(user.IsPendingDeletion);
            Assert.Null(user.DeletionRequestedAtUtc);
        }

        [Fact]
        public void CancelDeletion_AfterGrace_Throws()
        {
            var user = NewUser();
            user.RequestDeletion(Now, Grace);

            Assert.Throws<InvalidOperationException>(() => user.CancelDeletion(Now + Grace));
        }

        [Fact]
        public void MarkDeleted_BeforeDue_Throws()
        {
            var user = NewUser();
            user.RequestDeletion(Now, Grace);

            Assert.Throws<InvalidOperationException>(() => user.MarkDeleted(Now.AddDays(1)));
        }

        [Fact]
        public void MarkDeleted_WhenDue_RaisesUserDeleted()
        {
            var user = NewUser();
            user.RequestDeletion(Now, Grace);
            user.ClearDomainEvents();

            user.MarkDeleted(Now + Grace);

            Assert.Equal(user.Id, Assert.IsType<UserDeleted>(Assert.Single(user.DomainEvents)).UserId);
        }
    }
}
