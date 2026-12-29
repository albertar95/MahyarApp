using System.Text;
using System.Text.Json.Serialization;
using Mahyar.Api.Background;
using Mahyar.Api.Endpoints;
using Mahyar.Api.ErrorHandling;
using Mahyar.Api.RateLimiting;
using Mahyar.Application.Common;
using Mahyar.Application.Identity.Cleanup;
using Mahyar.Application.Identity.Tokens;
using Mahyar.Application.Identity.Uc01RegisterUser;
using Mahyar.Application.Identity.Uc02UpdateProfile;
using Mahyar.Application.Identity.Uc03UpdatePreferences;
using Mahyar.Application.Identity.Uc04Login;
using Mahyar.Application.QuranContent;
using Mahyar.Application.QuranContent.Uc05BrowseSurahs;
using Mahyar.Application.QuranContent.Uc06OpenSurah;
using Mahyar.Application.QuranContent.Uc07OpenVerse;
using Mahyar.Application.QuranContent.Uc48ImportQuranContent;
using Mahyar.Application.ContentRevisions;
using Mahyar.Api.Search;
using Mahyar.Api.Operations;
using Mahyar.Application.Recitations;
using Mahyar.Application.Reminders;
using Mahyar.Application.VerseSharing;
using Mahyar.Application.Search;
using Mahyar.Domain.QuranContent.Events;
using Mahyar.Application.Tafsirs;
using Mahyar.Application.Translations;
using Mahyar.Application.Reading;
using Mahyar.Application.Reading.Uc21CreateReadingPlan;
using Mahyar.Application.Reading.Uc22UpdateReadingPlan;
using Mahyar.Application.Reading.Uc23StartReadingSession;
using Mahyar.Application.Reading.Uc24CompleteReadingSession;
using Mahyar.Application.Reading.Uc25ViewReadingProgress;
using Mahyar.Api.Auth;
using Mahyar.Application.Identity.PersonalData;
using Mahyar.Api;
using Mahyar.Application.PersonalStudy;
using Mahyar.Application.Identity.Uc55ExportMyData;
using Mahyar.Application.Identity.Uc56DeleteMyAccount;
using Mahyar.Domain.QuranContent.Services;
using Mahyar.Domain.Reading.Services;
using Mahyar.Infrastructure;
using Mahyar.Infrastructure.Tokens;
using Mahyar.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Mahyar")
    ?? throw new InvalidOperationException("Connection string 'Mahyar' is missing.");

// JWT settings (decision D21): the signing key comes only from configuration (user-secrets in development).
// Validate() throws InvalidOperationException at startup when a setting, such as the key, is missing or invalid.
var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
jwtOptions.Validate();

builder.Services.AddMahyarPersistence(connectionString);
builder.Services.AddMahyarInfrastructure(connectionString);
builder.Services.AddMahyarTokens(jwtOptions);
builder.Services.TryAddSingleton(TimeProvider.System);
builder.Services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
builder.Services.AddScoped<ICommandHandler<Uc01RegisterUserCommand, Uc01RegisterUserResult>, Uc01RegisterUserHandler>();
builder.Services.AddScoped<ICommandHandler<Uc04LoginCommand, Uc04LoginResult>, Uc04LoginHandler>();
builder.Services.AddScoped<ICommandHandler<RefreshAccessTokenCommand, RefreshAccessTokenResult>, RefreshAccessTokenHandler>();
builder.Services.AddScoped<ICommandHandler<LogoutCommand, LogoutResult>, LogoutHandler>();
var orphanCleanupOptions = builder.Configuration.GetSection("OrphanAccountCleanup").Get<OrphanAccountCleanupOptions>() ?? new OrphanAccountCleanupOptions();
builder.Services.AddSingleton(orphanCleanupOptions);
builder.Services.AddScoped<OrphanAccountCleanup>();
builder.Services.AddHostedService<OrphanAccountCleanupHostedService>();
builder.Services.AddScoped<ICommandHandler<Uc02UpdateProfileCommand, Uc02UpdateProfileResult>, Uc02UpdateProfileHandler>();
builder.Services.AddScoped<ICommandHandler<Uc03UpdatePreferencesCommand, Uc03UpdatePreferencesResult>, Uc03UpdatePreferencesHandler>();
builder.Services.AddScoped<Uc48ImportQuranContentHandler>();
builder.Services.AddScoped<ICommandHandler<Uc48ImportQuranContentCommand, Uc48ImportQuranContentResult>, IndexingQuranImportHandler>();
builder.Services.AddScoped<SearchIndexer>();
builder.Services.AddScoped<ICommandHandler<Uc53RebuildIndexCommand, SearchRebuildResultDto>, Uc53RebuildIndexHandler>();
builder.Services.AddScoped<IQueryHandler<Uc32SearchQuery, SearchResultDto>, Uc32SearchHandler>();
builder.Services.AddScoped<IDomainEventHandler<TranslationPublished>, SearchIndexEventHandlers>();
builder.Services.AddScoped<IDomainEventHandler<TafsirPublished>, SearchIndexEventHandlers>();
builder.Services.AddScoped<IDomainEventHandler<ContentRevisionApplied>, SearchIndexEventHandlers>();
builder.Services.AddScoped<QuranImportService>();
builder.Services.AddScoped<IQueryHandler<Uc05BrowseSurahsQuery, Uc05BrowseSurahsResult>, Uc05BrowseSurahsHandler>();
builder.Services.AddScoped<IQueryHandler<Uc06OpenSurahQuery, SurahDetailDto>, Uc06OpenSurahHandler>();
builder.Services.AddScoped<IQueryHandler<Uc07OpenVerseQuery, VerseDetailDto>, Uc07OpenVerseHandler>();
builder.Services.AddScoped<ICommandHandler<ImportTranslationCommand, TranslationAdminDto>, ImportTranslationHandler>();
builder.Services.AddScoped<ICommandHandler<Uc51ReviewTranslationCommand, TranslationAdminDto>, Uc51ReviewTranslationHandler>();
builder.Services.AddScoped<ICommandHandler<Uc49PublishTranslationCommand, TranslationAdminDto>, Uc49PublishTranslationHandler>();
builder.Services.AddScoped<IQueryHandler<ListPublishedTranslationsQuery, TranslationList<TranslationInfoDto>>, TranslationReadHandlers>();
builder.Services.AddScoped<IQueryHandler<ListAllTranslationsQuery, TranslationList<TranslationAdminDto>>, TranslationReadHandlers>();
builder.Services.AddScoped<IQueryHandler<ViewTranslationVerseQuery, TranslationVerseResult>, TranslationReadHandlers>();
builder.Services.AddScoped<IQueryHandler<ViewTranslationSurahQuery, TranslationSurahResult>, TranslationReadHandlers>();
builder.Services.AddScoped<ICommandHandler<Uc52CreateRevisionCommand, ContentRevisionDetailDto>, Uc52CreateRevisionHandler>();
builder.Services.AddScoped<ICommandHandler<Uc51ReviewRevisionCommand, ContentRevisionDto>, Uc51ReviewRevisionHandler>();
builder.Services.AddScoped<ICommandHandler<Uc52ApplyRevisionCommand, ContentRevisionDto>, Uc52ApplyRevisionHandler>();
builder.Services.AddScoped<IQueryHandler<ListRevisionsQuery, ContentRevisionList>, ContentRevisionReadHandlers>();
builder.Services.AddScoped<IQueryHandler<ViewRevisionQuery, ContentRevisionDetailDto>, ContentRevisionReadHandlers>();
builder.Services.AddScoped<ICommandHandler<ImportTafsirCommand, TafsirAdminDto>, ImportTafsirHandler>();
builder.Services.AddScoped<ICommandHandler<Uc51ReviewTafsirCommand, TafsirAdminDto>, Uc51ReviewTafsirHandler>();
builder.Services.AddScoped<ICommandHandler<Uc50PublishTafsirCommand, TafsirAdminDto>, Uc50PublishTafsirHandler>();
builder.Services.AddScoped<IQueryHandler<ListPublishedTafsirsQuery, TafsirList<TafsirInfoDto>>, TafsirReadHandlers>();
builder.Services.AddScoped<IQueryHandler<ListAllTafsirsQuery, TafsirList<TafsirAdminDto>>, TafsirReadHandlers>();
builder.Services.AddScoped<IQueryHandler<ViewTafsirVerseQuery, TafsirVerseResult>, TafsirReadHandlers>();
builder.Services.AddScoped<IQueryHandler<ViewTafsirSurahQuery, TafsirSurahResult>, TafsirReadHandlers>();
builder.Services.AddScoped<ICommandHandler<Uc21CreateReadingPlanCommand, Uc21CreateReadingPlanResult>, Uc21CreateReadingPlanHandler>();
builder.Services.AddScoped<ICommandHandler<Uc22UpdateReadingPlanCommand, Uc22UpdateReadingPlanResult>, Uc22UpdateReadingPlanHandler>();
builder.Services.AddScoped<ICommandHandler<Uc23StartReadingSessionCommand, Uc23StartReadingSessionResult>, Uc23StartReadingSessionHandler>();
builder.Services.AddScoped<ICommandHandler<Uc24CompleteReadingSessionCommand, Uc24CompleteReadingSessionResult>, Uc24CompleteReadingSessionHandler>();
builder.Services.AddScoped<IQueryHandler<Uc25ViewReadingProgressQuery, ReadingProgressDto>, Uc25ViewReadingProgressHandler>();
// UC-55 Export My Data, UC-56 Delete My Account
var personalDataOptions = builder.Configuration.GetSection("PersonalData").Get<PersonalDataOptions>() ?? new PersonalDataOptions();
builder.Services.AddSingleton(personalDataOptions);
builder.Services.AddScoped<IPersonalDataSection, IdentityPersonalDataSection>();
builder.Services.AddScoped<DataExportProcessor>();
builder.Services.AddScoped<AccountDeletionProcessor>();
builder.Services.AddHostedService<DataExportHostedService>();
builder.Services.AddHostedService<AccountDeletionHostedService>();
builder.Services.AddHostedService<AdminBootstrapHostedService>();
// UC-09 Play Recitation, UC-10 Copy Verse, UC-11 Share Verse
builder.Services.AddScoped<ICommandHandler<RegisterRecitationCommand, RecitationDto>, RegisterRecitationHandler>();
builder.Services.AddScoped<ICommandHandler<SetRecitationActiveCommand, RecitationDto>, SetRecitationActiveHandler>();
builder.Services.AddScoped<IQueryHandler<ListRecitationsQuery, RecitationList>, ListRecitationsHandler>();
builder.Services.AddScoped<IQueryHandler<Uc09PlayRecitationQuery, VerseAudioDto>, Uc09PlayRecitationHandler>();
builder.Services.AddScoped<IQueryHandler<Uc10CopyVerseQuery, CopyVerseDto>, VerseSharingHandlers>();
builder.Services.AddScoped<IQueryHandler<Uc11ShareVerseQuery, ShareVerseDto>, VerseSharingHandlers>();
// UC-42 Create Reading Reminder, UC-43 Deliver Reminder
builder.Services.AddScoped<ICommandHandler<Uc42CreateReminderCommand, ReminderDto>, Uc42CreateReminderHandler>();
builder.Services.AddScoped<ICommandHandler<UpdateReminderCommand, ReminderDto>, UpdateReminderHandler>();
builder.Services.AddScoped<ICommandHandler<SetReminderEnabledCommand, ReminderDto>, SetReminderEnabledHandler>();
builder.Services.AddScoped<ICommandHandler<DeleteReminderCommand, bool>, DeleteReminderHandler>();
builder.Services.AddScoped<ICommandHandler<MarkNotificationReadCommand, NotificationDto>, MarkNotificationReadHandler>();
builder.Services.AddScoped<IQueryHandler<ListRemindersQuery, ItemList<ReminderDto>>, ReminderReadHandlers>();
builder.Services.AddScoped<IQueryHandler<ListNotificationsQuery, ItemList<NotificationDto>>, ReminderReadHandlers>();
builder.Services.AddScoped<IQueryHandler<CountUnreadQuery, UnreadCountDto>, ReminderReadHandlers>();
builder.Services.AddScoped<ReminderDeliveryService>();
builder.Services.AddHostedService<ReminderDeliveryHostedService>();
builder.Services.AddScoped<ICommandHandler<Uc55RequestDataExportCommand, DataExportSummary>, Uc55RequestDataExportHandler>();
builder.Services.AddScoped<IQueryHandler<Uc55ListDataExportsQuery, IReadOnlyList<DataExportSummary>>, Uc55ListDataExportsHandler>();
builder.Services.AddScoped<IQueryHandler<Uc55DownloadDataExportQuery, DataExportFile>, Uc55DownloadDataExportHandler>();
builder.Services.AddScoped<ICommandHandler<Uc56RequestAccountDeletionCommand, AccountDeletionState>, Uc56RequestAccountDeletionHandler>();
builder.Services.AddScoped<ICommandHandler<Uc56CancelAccountDeletionCommand, AccountDeletionState>, Uc56CancelAccountDeletionHandler>();
builder.Services.AddScoped<IQueryHandler<Uc56GetDeletionStateQuery, AccountDeletionState>, Uc56GetDeletionStateHandler>();
// UC-12 to UC-19 Personal Study
builder.Services.AddScoped<ICommandHandler<Uc12BookmarkVerseCommand, Uc12BookmarkVerseResult>, Uc12BookmarkVerseHandler>();
builder.Services.AddScoped<ICommandHandler<Uc13RemoveBookmarkCommand, bool>, Uc13RemoveBookmarkHandler>();
builder.Services.AddScoped<ICommandHandler<Uc14CreateCollectionCommand, CollectionDto>, Uc14CreateCollectionHandler>();
builder.Services.AddScoped<ICommandHandler<Uc15MoveBookmarkCommand, BookmarkDto>, Uc15MoveBookmarkHandler>();
builder.Services.AddScoped<ICommandHandler<Uc16AddNoteCommand, NoteDto>, Uc16AddNoteHandler>();
builder.Services.AddScoped<ICommandHandler<Uc17UpdateNoteCommand, NoteDto>, Uc17UpdateNoteHandler>();
builder.Services.AddScoped<ICommandHandler<Uc18DeleteNoteCommand, bool>, Uc18DeleteNoteHandler>();
builder.Services.AddScoped<ICommandHandler<Uc19HighlightVerseCommand, HighlightDto>, Uc19HighlightVerseHandler>();
builder.Services.AddScoped<ICommandHandler<Uc19ChangeHighlightColorCommand, HighlightDto>, Uc19ChangeHighlightColorHandler>();
builder.Services.AddScoped<ICommandHandler<Uc19RemoveHighlightCommand, bool>, Uc19RemoveHighlightHandler>();
builder.Services.AddScoped<IQueryHandler<ListCollectionsQuery, ItemList<CollectionDto>>, PersonalStudyReadHandlers>();
builder.Services.AddScoped<IQueryHandler<ListBookmarksQuery, ItemList<BookmarkDto>>, PersonalStudyReadHandlers>();
builder.Services.AddScoped<IQueryHandler<ListNotesQuery, ItemList<NoteDto>>, PersonalStudyReadHandlers>();
builder.Services.AddScoped<IQueryHandler<ListHighlightsQuery, ItemList<HighlightDto>>, PersonalStudyReadHandlers>();
builder.Services.AddScoped<ReadingScheduleService>();
builder.Services.AddScoped<ReadingProgressCalculator>();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "sub",
            RoleClaimType = "role",
        };

        // 401 and 403 as ProblemDetails (ADR-003 point 4). No token or exception text is written to the response.
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                await ProblemDetailsExceptionHandler.WriteProblemAsync(
                    context.HttpContext, StatusCodes.Status401Unauthorized, "auth.unauthenticated");
            },
            OnForbidden = async context =>
                await ProblemDetailsExceptionHandler.WriteProblemAsync(
                    context.HttpContext, StatusCodes.Status403Forbidden, "auth.forbidden"),
        };
    });

// Protected by default (ADR-003 point 5): endpoints without AllowAnonymous need an authenticated user.
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.AddPolicy("ContentAdministrator", policy => policy.RequireRole("ContentAdministrator"));
});

builder.AddMahyarOperations();
builder.Services.AddProblemDetails();
builder.Services.AddIdentityRateLimiting(builder.Configuration);
builder.Services.AddSearchRateLimiting(builder.Configuration);
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(OpenApi.Configure);
// Swashbuckle reads the MVC JSON options: without this the document would show enums as numbers.
builder.Services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseMahyarForwardedHeaders();
if (!app.Environment.IsDevelopment() && (app.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? Array.Empty<string>()).Length == 0)
    app.Logger.LogWarning("ForwardedHeaders:KnownProxies is empty. Behind a reverse proxy every client then shares one rate-limit bucket; list the proxy addresses.");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMahyarOperations();
app.UseExceptionHandler();

// Transport security outside Development (security review S5, F52). CORS is not changed here (S11 waits for OD10).
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseMiddleware<AccountStatusMiddleware>();
app.MapIdentityEndpoints();
app.MapQuranEndpoints();
app.MapContentEndpoints();
app.MapTranslationEndpoints();
app.MapTafsirEndpoints();
app.MapContentRevisionEndpoints();
app.MapSearchEndpoints();
app.MapReminderEndpoints();
app.MapRecitationEndpoints();
app.MapReadingEndpoints();
app.MapUserEndpoints();
app.MapPersonalDataEndpoints();
app.MapPersonalStudyEndpoints();
app.MapMahyarHealth();

app.Run();

// Makes the entry point visible to integration tests.
public partial class Program { }
