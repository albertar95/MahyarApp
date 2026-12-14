using Mahyar.Application.Common;
using Mahyar.Application.QuranContent;
using Mahyar.Domain.PersonalStudy;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.PersonalStudy
{
    public sealed record Uc16AddNoteCommand(Guid UserId, int Surah, int Verse, string Content);

    /// <summary>UC-16 Add Note to Verse.</summary>
    public sealed class Uc16AddNoteHandler : ICommandHandler<Uc16AddNoteCommand, NoteDto>
    {
        private readonly INoteRepository _notes;
        private readonly IQuranReadQueries _quran;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public Uc16AddNoteHandler(INoteRepository notes, IQuranReadQueries quran, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _notes = notes;
            _quran = quran;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<NoteDto> HandleAsync(Uc16AddNoteCommand command, CancellationToken cancellationToken)
        {
            var content = NoteContent.Create(command.Content);
            var (reference, _) = await PersonalStudyRules.RequireVerseAsync(_quran, command.Surah, command.Verse, cancellationToken);

            PersonalStudyLimits.Ensure(
                await _notes.CountAsync(UserId.From(command.UserId), cancellationToken), PersonalStudyLimits.Notes);

            var note = Note.Create(
                NoteId.New(), UserId.From(command.UserId), reference, content, _timeProvider.GetUtcNow().UtcDateTime);

            _notes.Add(note);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return NoteDto.From(note);
        }
    }

    internal static class NoteRules
    {
        // Another user's note and a deleted note both answer "not found".
        public static async Task<Note> RequireAsync(
            INoteRepository notes, Guid userId, Guid noteId, CancellationToken cancellationToken)
        {
            var note = await notes.GetByIdAsync(NoteId.From(noteId), cancellationToken);
            if (note is null || note.IsDeleted || note.UserId != UserId.From(userId))
                throw new NotFoundException("study.note_not_found", "The note was not found.");

            return note;
        }
    }

    public sealed record Uc17UpdateNoteCommand(Guid UserId, Guid NoteId, string Content);

    /// <summary>UC-17 Update Note.</summary>
    public sealed class Uc17UpdateNoteHandler : ICommandHandler<Uc17UpdateNoteCommand, NoteDto>
    {
        private readonly INoteRepository _notes;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public Uc17UpdateNoteHandler(INoteRepository notes, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _notes = notes;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<NoteDto> HandleAsync(Uc17UpdateNoteCommand command, CancellationToken cancellationToken)
        {
            var content = NoteContent.Create(command.Content);
            var note = await NoteRules.RequireAsync(_notes, command.UserId, command.NoteId, cancellationToken);

            note.Update(content, _timeProvider.GetUtcNow().UtcDateTime);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return NoteDto.From(note);
        }
    }

    public sealed record Uc18DeleteNoteCommand(Guid UserId, Guid NoteId);

    /// <summary>UC-18 Delete Note. The note is kept as a tombstone (Domain rule).</summary>
    public sealed class Uc18DeleteNoteHandler : ICommandHandler<Uc18DeleteNoteCommand, bool>
    {
        private readonly INoteRepository _notes;
        private readonly IUnitOfWork _unitOfWork;

        public Uc18DeleteNoteHandler(INoteRepository notes, IUnitOfWork unitOfWork)
        {
            _notes = notes;
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> HandleAsync(Uc18DeleteNoteCommand command, CancellationToken cancellationToken)
        {
            var note = await NoteRules.RequireAsync(_notes, command.UserId, command.NoteId, cancellationToken);

            note.Delete();
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }
    }

    internal static class HighlightRules
    {
        public static HighlightColor ParseColor(string value)
        {
            // by name only: Enum.TryParse would also accept numbers
            foreach (var color in Enum.GetValues<HighlightColor>())
            {
                if (string.Equals(color.ToString(), value, StringComparison.OrdinalIgnoreCase))
                    return color;
            }

            throw new ValidationException("study.invalid_color", "The highlight colour is not valid.");
        }

        public static async Task<Highlight> RequireAsync(
            IHighlightRepository highlights, Guid userId, Guid highlightId, CancellationToken cancellationToken)
        {
            var highlight = await highlights.GetByIdAsync(HighlightId.From(highlightId), cancellationToken);
            if (highlight is null || highlight.UserId != UserId.From(userId))
                throw new NotFoundException("study.highlight_not_found", "The highlight was not found.");

            return highlight;
        }
    }

    public sealed record Uc19HighlightVerseCommand(Guid UserId, int Surah, int Verse, int StartOffset, int EndOffset, string Color);

    /// <summary>UC-19 Highlight Verse. The range is checked against the verse text.</summary>
    public sealed class Uc19HighlightVerseHandler : ICommandHandler<Uc19HighlightVerseCommand, HighlightDto>
    {
        private readonly IHighlightRepository _highlights;
        private readonly IQuranReadQueries _quran;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public Uc19HighlightVerseHandler(
            IHighlightRepository highlights, IQuranReadQueries quran, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _highlights = highlights;
            _quran = quran;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<HighlightDto> HandleAsync(Uc19HighlightVerseCommand command, CancellationToken cancellationToken)
        {
            var color = HighlightRules.ParseColor(command.Color);
            var (reference, text) = await PersonalStudyRules.RequireVerseAsync(
                _quran, command.Surah, command.Verse, cancellationToken);

            if (command.StartOffset < 0 || command.EndOffset <= command.StartOffset || command.EndOffset > text.Length)
                throw new ValidationException("study.highlight_range_invalid", "The highlight range is not valid.");

            PersonalStudyLimits.Ensure(
                await _highlights.CountAsync(UserId.From(command.UserId), cancellationToken), PersonalStudyLimits.Highlights);

            var highlight = Highlight.Create(
                HighlightId.New(), UserId.From(command.UserId), reference,
                command.StartOffset, command.EndOffset, color, _timeProvider.GetUtcNow().UtcDateTime);

            _highlights.Add(highlight);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return HighlightDto.From(highlight);
        }
    }

    public sealed record Uc19ChangeHighlightColorCommand(Guid UserId, Guid HighlightId, string Color);

    /// <summary>UC-19: changes the colour of a highlight.</summary>
    public sealed class Uc19ChangeHighlightColorHandler : ICommandHandler<Uc19ChangeHighlightColorCommand, HighlightDto>
    {
        private readonly IHighlightRepository _highlights;
        private readonly IUnitOfWork _unitOfWork;

        public Uc19ChangeHighlightColorHandler(IHighlightRepository highlights, IUnitOfWork unitOfWork)
        {
            _highlights = highlights;
            _unitOfWork = unitOfWork;
        }

        public async Task<HighlightDto> HandleAsync(Uc19ChangeHighlightColorCommand command, CancellationToken cancellationToken)
        {
            var color = HighlightRules.ParseColor(command.Color);
            var highlight = await HighlightRules.RequireAsync(_highlights, command.UserId, command.HighlightId, cancellationToken);

            highlight.ChangeColor(color);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return HighlightDto.From(highlight);
        }
    }

    public sealed record Uc19RemoveHighlightCommand(Guid UserId, Guid HighlightId);

    /// <summary>UC-19: removes a highlight (a repository delete, without a domain event).</summary>
    public sealed class Uc19RemoveHighlightHandler : ICommandHandler<Uc19RemoveHighlightCommand, bool>
    {
        private readonly IHighlightRepository _highlights;
        private readonly IUnitOfWork _unitOfWork;

        public Uc19RemoveHighlightHandler(IHighlightRepository highlights, IUnitOfWork unitOfWork)
        {
            _highlights = highlights;
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> HandleAsync(Uc19RemoveHighlightCommand command, CancellationToken cancellationToken)
        {
            var highlight = await HighlightRules.RequireAsync(_highlights, command.UserId, command.HighlightId, cancellationToken);

            _highlights.Remove(highlight);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }
    }
}
