using Mahyar.Application.Common;
using Mahyar.Domain.Recitations;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Recitations
{
    public sealed record RecitationDto(
        Guid Id, string ReciterName, string SourceName, string SourceUrl, string LicenceNote, bool IsActive, DateTime CreatedAtUtc)
    {
        public static RecitationDto From(Recitation r) =>
            new(r.Id.Value, r.ReciterName, r.SourceName, r.SourceUrl, r.LicenceNote, r.IsActive, r.CreatedAtUtc);
    }

    /// <summary>The audio of one verse: where to stream it from, and whom it comes from.</summary>
    public sealed record VerseAudioDto(
        Guid RecitationId, string ReciterName, string SourceName, string SourceUrl, string LicenceNote, int Surah, int Verse, string AudioUrl);

    public sealed record RecitationList(IReadOnlyList<RecitationDto> Items);

    public interface IRecitationRepository
    {
        Task<Recitation?> GetByIdAsync(RecitationId id, CancellationToken cancellationToken);

        Task<bool> ExistsAsync(string reciterName, string sourceName, CancellationToken cancellationToken);

        void Add(Recitation recitation);
    }

    public interface IRecitationQueries
    {
        Task<IReadOnlyList<RecitationDto>> ListAsync(bool includeInactive, CancellationToken cancellationToken);
    }

    public sealed record RegisterRecitationCommand(
        string ReciterName, string UrlTemplate, string SourceName, string SourceUrl, string LicenceNote);

    /// <summary>Administrator: registers a reciter and where the audio of each verse is (OD8: no audio is stored here).</summary>
    public sealed class RegisterRecitationHandler : ICommandHandler<RegisterRecitationCommand, RecitationDto>
    {
        private readonly IRecitationRepository _recitations;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public RegisterRecitationHandler(IRecitationRepository recitations, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _recitations = recitations;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<RecitationDto> HandleAsync(RegisterRecitationCommand command, CancellationToken cancellationToken)
        {
            Recitation recitation;
            try
            {
                recitation = Recitation.Register(
                    RecitationId.New(), command.ReciterName, command.UrlTemplate, command.SourceName, command.SourceUrl,
                    command.LicenceNote, _timeProvider.GetUtcNow().UtcDateTime);
            }
            catch (ArgumentException exception)
            {
                throw new ValidationException("recitation.invalid", exception.Message);
            }

            if (await _recitations.ExistsAsync(recitation.ReciterName, recitation.SourceName, cancellationToken))
                throw new ConflictException("recitation.already_registered", "This reciter from this source is already registered.");

            _recitations.Add(recitation);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return RecitationDto.From(recitation);
        }
    }

    public sealed record SetRecitationActiveCommand(Guid RecitationId, bool Active);

    public sealed class SetRecitationActiveHandler : ICommandHandler<SetRecitationActiveCommand, RecitationDto>
    {
        private readonly IRecitationRepository _recitations;
        private readonly IUnitOfWork _unitOfWork;

        public SetRecitationActiveHandler(IRecitationRepository recitations, IUnitOfWork unitOfWork)
        {
            _recitations = recitations;
            _unitOfWork = unitOfWork;
        }

        public async Task<RecitationDto> HandleAsync(SetRecitationActiveCommand command, CancellationToken cancellationToken)
        {
            var recitation = await _recitations.GetByIdAsync(RecitationId.From(command.RecitationId), cancellationToken)
                ?? throw new NotFoundException("recitation.not_found", "The recitation was not found.");

            recitation.SetActive(command.Active);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return RecitationDto.From(recitation);
        }
    }

    public sealed record ListRecitationsQuery(bool IncludeInactive);

    public sealed class ListRecitationsHandler : IQueryHandler<ListRecitationsQuery, RecitationList>
    {
        private readonly IRecitationQueries _queries;

        public ListRecitationsHandler(IRecitationQueries queries)
        {
            _queries = queries;
        }

        public async Task<RecitationList> HandleAsync(ListRecitationsQuery query, CancellationToken cancellationToken) =>
            new(await _queries.ListAsync(query.IncludeInactive, cancellationToken));
    }

    public sealed record Uc09PlayRecitationQuery(Guid RecitationId, int Surah, int Verse);

    /// <summary>UC-09 Play Recitation: finds the audio of a verse (the client streams it).</summary>
    public sealed class Uc09PlayRecitationHandler : IQueryHandler<Uc09PlayRecitationQuery, VerseAudioDto>
    {
        private readonly IRecitationRepository _recitations;

        public Uc09PlayRecitationHandler(IRecitationRepository recitations)
        {
            _recitations = recitations;
        }

        public async Task<VerseAudioDto> HandleAsync(Uc09PlayRecitationQuery query, CancellationToken cancellationToken)
        {
            // invalid numbers throw ArgumentException before anything is read
            var verse = VerseReference.Create(query.Surah, query.Verse);

            // an inactive recitation is not available
            var recitation = await _recitations.GetByIdAsync(RecitationId.From(query.RecitationId), cancellationToken);
            if (recitation is null || !recitation.IsActive)
                throw new NotFoundException("recitation.not_found", "The recitation is not available.");

            return new VerseAudioDto(
                recitation.Id.Value, recitation.ReciterName, recitation.SourceName, recitation.SourceUrl, recitation.LicenceNote,
                verse.Surah.Value, verse.Verse.Value, recitation.AudioUrl(verse));
        }
    }
}
