using Mahyar.Application.Identity.PersonalData;
using Mahyar.Application.Reminders;
using Mahyar.Domain.Reminders;
using Mahyar.Domain.SharedKernel;
using Mahyar.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.Reminders
{
    internal static class ReminderModel
    {
        public const string Schema = "study";
    }

    /// <summary>Mapping of the Reminder aggregate (UC-42, UC-43). No foreign key to identity.Users (ADR-001).</summary>
    internal sealed class ReminderConfiguration : IEntityTypeConfiguration<Reminder>
    {
        public void Configure(EntityTypeBuilder<Reminder> builder)
        {
            builder.ToTable("Reminders", ReminderModel.Schema);

            builder.HasKey(r => r.Id);
            builder.Property(r => r.Id)
                .HasConversion(new ValueConverter<ReminderId, Guid>(id => id.Value, value => new ReminderId(value)))
                .ValueGeneratedNever();

            builder.Ignore(r => r.DomainEvents);
            builder.Property<byte[]>("RowVersion").IsRowVersion();

            builder.Property(r => r.UserId).HasConversion(new UserIdConverter()).IsRequired();
            builder.HasIndex(r => r.UserId, "IX_Reminders_UserId");

            builder.Property(r => r.TimeOfDay);
            builder.Property(r => r.TimeZone).HasConversion(new TimeZoneIdConverter()).HasMaxLength(100).IsRequired();
            builder.Property(r => r.Days).HasConversion<byte>();
            builder.Property(r => r.ReadingPlanId)
                .HasConversion(new ValueConverter<ReadingPlanId, Guid>(id => id.Value, value => new ReadingPlanId(value)));
            builder.Property(r => r.Message).HasMaxLength(Reminder.MaxMessageLength);
            builder.Property(r => r.IsEnabled);
            builder.Property(r => r.NextDueUtc).HasConversion(new NullableUtcDateTimeConverter());
            builder.Property(r => r.LastDeliveredAtUtc).HasConversion(new NullableUtcDateTimeConverter());
            builder.Property(r => r.CreatedAtUtc).HasConversion(new UtcDateTimeConverter());

            // the delivery service looks for the enabled reminders that are due
            builder.HasIndex(r => r.NextDueUtc, "IX_Reminders_NextDue").HasFilter("[IsEnabled] = 1");
        }
    }

    internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
    {
        public void Configure(EntityTypeBuilder<Notification> builder)
        {
            builder.ToTable("Notifications", ReminderModel.Schema);

            builder.HasKey(n => n.Id);
            builder.Property(n => n.Id)
                .HasConversion(new ValueConverter<NotificationId, Guid>(id => id.Value, value => new NotificationId(value)))
                .ValueGeneratedNever();

            builder.Ignore(n => n.DomainEvents);

            builder.Property(n => n.UserId).HasConversion(new UserIdConverter()).IsRequired();
            builder.Property(n => n.Kind).HasMaxLength(50).IsRequired();
            builder.Property(n => n.Message).HasMaxLength(Reminder.MaxMessageLength);
            builder.Property(n => n.ReminderId)
                .HasConversion(new ValueConverter<ReminderId, Guid>(id => id.Value, value => new ReminderId(value)));
            builder.Property(n => n.ReadingPlanId)
                .HasConversion(new ValueConverter<ReadingPlanId, Guid>(id => id.Value, value => new ReadingPlanId(value)));
            builder.Property(n => n.CreatedAtUtc).HasConversion(new UtcDateTimeConverter());
            builder.Property(n => n.ReadAtUtc).HasConversion(new NullableUtcDateTimeConverter());

            builder.HasIndex(n => new { n.UserId, n.CreatedAtUtc }, "IX_Notifications_User");
            builder.HasIndex(n => n.CreatedAtUtc, "IX_Notifications_CreatedAt");
        }
    }

    public sealed class ReminderRepository : IReminderRepository
    {
        private readonly MahyarDbContext _context;

        public ReminderRepository(MahyarDbContext context)
        {
            _context = context;
        }

        public Task<Reminder?> GetByIdAsync(ReminderId id, CancellationToken cancellationToken) =>
            _context.Set<Reminder>().FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        public Task<int> CountAsync(UserId userId, CancellationToken cancellationToken) =>
            _context.Set<Reminder>().CountAsync(r => r.UserId == userId, cancellationToken);

        public async Task<IReadOnlyList<Reminder>> ListDueAsync(DateTime nowUtc, int take, CancellationToken cancellationToken) =>
            await _context.Set<Reminder>()
                .Where(r => r.IsEnabled && r.NextDueUtc != null && r.NextDueUtc <= nowUtc)
                .OrderBy(r => r.NextDueUtc)
                .Take(take)
                .ToListAsync(cancellationToken);

        public void Add(Reminder reminder) => _context.Set<Reminder>().Add(reminder);

        public void Remove(Reminder reminder) => _context.Set<Reminder>().Remove(reminder);
    }

    public sealed class NotificationRepository : INotificationRepository
    {
        private readonly MahyarDbContext _context;

        public NotificationRepository(MahyarDbContext context)
        {
            _context = context;
        }

        public Task<Notification?> GetByIdAsync(NotificationId id, CancellationToken cancellationToken) =>
            _context.Set<Notification>().FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        public void Add(Notification notification) => _context.Set<Notification>().Add(notification);

        public Task<int> DeleteOlderThanAsync(DateTime createdBeforeUtc, CancellationToken cancellationToken) =>
            _context.Set<Notification>().Where(n => n.CreatedAtUtc < createdBeforeUtc).ExecuteDeleteAsync(cancellationToken);
    }

    public sealed class ReminderQueries : IReminderQueries
    {
        private readonly MahyarDbContext _context;

        public ReminderQueries(MahyarDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<ReminderDto>> ListRemindersAsync(UserId userId, CancellationToken cancellationToken)
        {
            var reminders = await _context.Set<Reminder>().AsNoTracking()
                .Where(r => r.UserId == userId)
                .OrderBy(r => r.TimeOfDay).ThenBy(r => r.CreatedAtUtc)
                .ToListAsync(cancellationToken);

            return reminders.Select(ReminderDto.From).ToList();
        }

        public async Task<IReadOnlyList<NotificationDto>> ListNotificationsAsync(
            UserId userId, bool unreadOnly, int skip, int take, CancellationToken cancellationToken)
        {
            var query = _context.Set<Notification>().AsNoTracking().Where(n => n.UserId == userId);
            if (unreadOnly)
                query = query.Where(n => n.ReadAtUtc == null);

            var items = await query.OrderByDescending(n => n.CreatedAtUtc).ThenBy(n => n.Id)
                .Skip(skip).Take(take).ToListAsync(cancellationToken);

            return items.Select(NotificationDto.From).ToList();
        }

        public Task<int> CountUnreadAsync(UserId userId, CancellationToken cancellationToken) =>
            _context.Set<Notification>().CountAsync(n => n.UserId == userId && n.ReadAtUtc == null, cancellationToken);
    }

    /// <summary>Reminders and notifications are personal data: exported by UC-55 and hard-deleted by UC-56.</summary>
    public sealed class ReminderPersonalDataSection : IPersonalDataSection
    {
        private readonly MahyarDbContext _context;

        public ReminderPersonalDataSection(MahyarDbContext context)
        {
            _context = context;
        }

        public string Name => "reminders";

        public async Task<object> CollectAsync(UserId userId, CancellationToken cancellationToken)
        {
            var reminders = await _context.Set<Reminder>().AsNoTracking().Where(r => r.UserId == userId).ToListAsync(cancellationToken);
            var notifications = await _context.Set<Notification>().AsNoTracking().Where(n => n.UserId == userId).ToListAsync(cancellationToken);

            return new
            {
                Reminders = reminders.Select(ReminderDto.From).ToList(),
                Notifications = notifications.Select(NotificationDto.From).ToList(),
            };
        }

        public async Task DeleteAsync(UserId userId, CancellationToken cancellationToken)
        {
            await _context.Set<Reminder>().Where(r => r.UserId == userId).ExecuteDeleteAsync(cancellationToken);
            await _context.Set<Notification>().Where(n => n.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        }
    }
}
