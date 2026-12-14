using Mahyar.Domain.PersonalStudy;
using Mahyar.Domain.SharedKernel;
using Mahyar.Persistence.Converters;
using Mahyar.Persistence.Reading;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mahyar.Persistence.PersonalStudy
{
    internal static class PersonalStudyModel
    {
        public const string Schema = "study";

        public const string OneDefaultCollectionIndex = "IX_Collections_OneDefault";

        public const string BookmarkVerseIndex = "IX_Bookmarks_CollectionVerse";
    }

    /// <summary>Mapping of the Collection aggregate (UC-12 to UC-15). No foreign key to identity.Users (ADR-001).</summary>
    internal sealed class CollectionConfiguration : IEntityTypeConfiguration<Collection>
    {
        public void Configure(EntityTypeBuilder<Collection> builder)
        {
            builder.ToTable("Collections", PersonalStudyModel.Schema);

            builder.HasKey(collection => collection.Id);
            builder.Property(collection => collection.Id)
                .HasConversion(new ValueConverter<CollectionId, Guid>(id => id.Value, value => new CollectionId(value)))
                .ValueGeneratedNever();

            builder.Ignore(collection => collection.DomainEvents);

            builder.Property(collection => collection.UserId)
                .HasConversion(new UserIdConverter())
                .IsRequired();
            builder.HasIndex(collection => collection.UserId, "IX_Collections_UserId");

            // at most one default collection per user
            builder.HasIndex(collection => collection.UserId, PersonalStudyModel.OneDefaultCollectionIndex)
                .IsUnique()
                .HasFilter("[IsDefault] = 1");

            builder.Property(collection => collection.Name)
                .HasConversion(new ValueConverter<CollectionName, string>(
                    name => name.Value, value => CollectionName.Create(value)))
                .HasMaxLength(CollectionName.MaxLength)
                .IsRequired();

            builder.Property(collection => collection.IsDefault);
            builder.Property(collection => collection.CreatedAtUtc).HasConversion(new UtcDateTimeConverter());

            builder.HasMany(collection => collection.Bookmarks)
                .WithOne()
                .HasForeignKey("CollectionId")
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(collection => collection.Bookmarks).UsePropertyAccessMode(PropertyAccessMode.Field);
        }
    }

    /// <summary>
    /// Mapping of the Bookmark child entity. The verse is one column (surah * 1000 + verse), so that it can be part
    /// of the unique index with the collection.
    /// </summary>
    internal sealed class BookmarkConfiguration : IEntityTypeConfiguration<Bookmark>
    {
        public void Configure(EntityTypeBuilder<Bookmark> builder)
        {
            builder.ToTable("Bookmarks", PersonalStudyModel.Schema);

            builder.HasKey(bookmark => bookmark.Id);
            builder.Property(bookmark => bookmark.Id)
                .HasConversion(new ValueConverter<BookmarkId, Guid>(id => id.Value, value => new BookmarkId(value)))
                .ValueGeneratedNever();

            builder.Ignore(bookmark => bookmark.DomainEvents);

            // the foreign key to the collection; declared here so that the index below can use it
            builder.Property<CollectionId>("CollectionId")
                .HasConversion(new ValueConverter<CollectionId, Guid>(id => id.Value, value => new CollectionId(value)));

            builder.Property(bookmark => bookmark.Verse)
                .HasConversion(new ValueConverter<VerseReference, int>(
                    verse => verse.Surah.Value * 1000 + verse.Verse.Value,
                    key => VerseReference.Create(key / 1000, key % 1000)))
                .HasColumnName("VerseKey")
                .IsRequired();

            builder.Property(bookmark => bookmark.CreatedAtUtc).HasConversion(new UtcDateTimeConverter());

            builder.HasIndex("CollectionId", nameof(Bookmark.Verse))
                .IsUnique()
                .HasDatabaseName(PersonalStudyModel.BookmarkVerseIndex);
        }
    }

    /// <summary>Mapping of the Note aggregate (UC-16 to UC-18).</summary>
    internal sealed class NoteConfiguration : IEntityTypeConfiguration<Note>
    {
        public void Configure(EntityTypeBuilder<Note> builder)
        {
            builder.ToTable("Notes", PersonalStudyModel.Schema);

            builder.HasKey(note => note.Id);
            builder.Property(note => note.Id)
                .HasConversion(new ValueConverter<NoteId, Guid>(id => id.Value, value => new NoteId(value)))
                .ValueGeneratedNever();

            builder.Ignore(note => note.DomainEvents);

            builder.Property(note => note.UserId)
                .HasConversion(new UserIdConverter())
                .IsRequired();
            builder.HasIndex(note => note.UserId);

            builder.OwnsOne(note => note.Verse, verse => ReadingVerseMapping.Configure(verse, "Surah", "Verse"));
            builder.Navigation(note => note.Verse).IsRequired();

            builder.Property(note => note.Content)
                .HasConversion(new ValueConverter<NoteContent, string>(
                    content => content.Value, value => NoteContent.Create(value)))
                .HasMaxLength(NoteContent.MaxLength)
                .IsRequired();

            builder.Property(note => note.CreatedAtUtc).HasConversion(new UtcDateTimeConverter());
            builder.Property(note => note.UpdatedAtUtc).HasConversion(new NullableUtcDateTimeConverter());
            builder.Property(note => note.IsDeleted);

            // an edit and a delete at the same time must not both succeed
            builder.Property<byte[]>("RowVersion").IsRowVersion();
        }
    }

    /// <summary>Mapping of the Highlight aggregate (UC-19).</summary>
    internal sealed class HighlightConfiguration : IEntityTypeConfiguration<Highlight>
    {
        public void Configure(EntityTypeBuilder<Highlight> builder)
        {
            builder.ToTable("Highlights", PersonalStudyModel.Schema);

            builder.HasKey(highlight => highlight.Id);
            builder.Property(highlight => highlight.Id)
                .HasConversion(new ValueConverter<HighlightId, Guid>(id => id.Value, value => new HighlightId(value)))
                .ValueGeneratedNever();

            builder.Ignore(highlight => highlight.DomainEvents);

            builder.Property(highlight => highlight.UserId)
                .HasConversion(new UserIdConverter())
                .IsRequired();
            builder.HasIndex(highlight => highlight.UserId);

            builder.OwnsOne(highlight => highlight.Verse, verse => ReadingVerseMapping.Configure(verse, "Surah", "Verse"));
            builder.Navigation(highlight => highlight.Verse).IsRequired();

            builder.Property(highlight => highlight.StartOffset);
            builder.Property(highlight => highlight.EndOffset);
            builder.Property(highlight => highlight.Color).HasConversion<int>();
            builder.Property(highlight => highlight.CreatedAtUtc).HasConversion(new UtcDateTimeConverter());
        }
    }
}
