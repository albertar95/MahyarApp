using System.Reflection;
using Mahyar.Application.Common;
using Mahyar.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence
{
    /// <summary>
    /// Saves the context, then dispatches the domain events that were raised by the saved
    /// entities (ADR-001 point 7). Events are read from the change tracker by reflection (F16).
    /// </summary>
    public sealed class UnitOfWork : IUnitOfWork
    {
        private readonly MahyarDbContext _context;
        private readonly IDomainEventDispatcher _dispatcher;

        public UnitOfWork(MahyarDbContext context, IDomainEventDispatcher dispatcher)
        {
            _context = context;
            _dispatcher = dispatcher;
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            // 1. Collect events from every tracked entity (D19): an aggregate root can stay
            //    Unchanged while its child entity or owned value changed and raised the event.
            var sources = new List<EventSource>();
            var domainEvents = new List<DomainEvent>();

            foreach (var entry in _context.ChangeTracker.Entries())
            {
                var source = EventSource.TryCreate(entry.Entity);
                if (source is null)
                {
                    continue;
                }

                sources.Add(source);
                domainEvents.AddRange(source.ReadEvents());
            }

            // 2. Save. If this throws, nothing is dispatched and no events are cleared.
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                // the row was changed or removed by another request after it was read
                throw new ConflictException("common.concurrent_change", "The item was changed. Please read it again.");
            }
            catch (DbUpdateException exception) when (ConflictFor(exception) is { } conflict)
            {
                // two requests at once: the unique index lets only one through
                throw conflict;
            }

            // 3. Dispatch.
            if (domainEvents.Count > 0)
            {
                await _dispatcher.DispatchAsync(domainEvents, cancellationToken);
            }

            // 4. Clear the events on the entities they came from.
            foreach (var source in sources)
            {
                source.ClearEvents();
            }
        }

        public void DiscardChanges() => _context.ChangeTracker.Clear();

        /// <summary>The conflict behind a violated unique index, or null for any other database error.</summary>
        private static ConflictException? ConflictFor(DbUpdateException exception)
        {
            var message = exception.InnerException?.Message ?? string.Empty;
            bool Violates(string index) => message.Contains(index, StringComparison.Ordinal);

            if (Violates(Identity.DataExportConfiguration.OnePendingIndex))
                return new ConflictException("identity.export_in_progress", "An export is already being prepared.");
            if (Violates(Recitations.RecitationModel.SourceIndex))
                return new ConflictException("recitation.already_registered", "This reciter from this source is already registered.");
            if (Violates(ContentRevisions.ContentRevisionModel.OneActiveIndex))
                return new ConflictException("revision.already_active", "Another revision of this content is not finished yet.");
            if (Violates(Tafsirs.TafsirModel.SourceVersionIndex))
                return new ConflictException("tafsir.already_imported", "This version of the tafsir was already imported.");
            if (Violates(Translations.TranslationModel.SourceVersionIndex))
                return new ConflictException("translation.already_imported", "This version of the translation was already imported.");
            if (Violates(PersonalStudy.PersonalStudyModel.BookmarkVerseIndex))
                return new ConflictException("study.already_bookmarked", "The verse is already bookmarked there.");
            if (Violates(PersonalStudy.PersonalStudyModel.OneDefaultCollectionIndex))
                return new ConflictException("study.collection_conflict", "Please repeat the request.");

            return null;
        }

        /// <summary>Reads and clears the events of one Entity of TId through reflection.</summary>
        private sealed class EventSource
        {
            private readonly object _entity;
            private readonly PropertyInfo _domainEvents;
            private readonly MethodInfo _clearDomainEvents;

            private EventSource(object entity, PropertyInfo domainEvents, MethodInfo clearDomainEvents)
            {
                _entity = entity;
                _domainEvents = domainEvents;
                _clearDomainEvents = clearDomainEvents;
            }

            public static EventSource? TryCreate(object entity)
            {
                for (var type = entity.GetType(); type is not null; type = type.BaseType)
                {
                    if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Entity<>))
                    {
                        var domainEvents = type.GetProperty("DomainEvents", BindingFlags.Public | BindingFlags.Instance);
                        var clear = type.GetMethod("ClearDomainEvents", BindingFlags.Public | BindingFlags.Instance);

                        if (domainEvents is null || clear is null)
                        {
                            return null;
                        }

                        return new EventSource(entity, domainEvents, clear);
                    }
                }

                return null;
            }

            public IReadOnlyCollection<DomainEvent> ReadEvents()
            {
                var events = _domainEvents.GetValue(_entity) as IReadOnlyCollection<DomainEvent>;

                // Copy: the entity's collection is a live view that ClearDomainEvents empties.
                return events is null ? Array.Empty<DomainEvent>() : events.ToList();
            }

            public void ClearEvents()
            {
                _clearDomainEvents.Invoke(_entity, null);
            }
        }
    }
}
