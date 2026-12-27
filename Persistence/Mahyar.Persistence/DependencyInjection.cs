using Mahyar.Application.Common;
using Mahyar.Application.Identity;
using Mahyar.Application.Identity.PersonalData;
using Mahyar.Application.PersonalStudy;
using Mahyar.Application.Recitations;
using Mahyar.Application.Reminders;
using Mahyar.Application.ContentRevisions;
using Mahyar.Application.Search;
using Mahyar.Application.Tafsirs;
using Mahyar.Application.Translations;
using Mahyar.Persistence.ContentRevisions;
using Mahyar.Persistence.Search;
using Mahyar.Persistence.Tafsirs;
using Mahyar.Persistence.Translations;
using Mahyar.Persistence.PersonalStudy;
using Mahyar.Persistence.Recitations;
using Mahyar.Persistence.Reminders;
using Mahyar.Application.QuranContent;
using Mahyar.Application.Reading;
using Mahyar.Domain.Reading.Services;
using Mahyar.Persistence.Identity;
using Mahyar.Persistence.QuranContent;
using Mahyar.Persistence.Reading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Mahyar.Persistence
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddMahyarPersistence(this IServiceCollection services, string connectionString)
        {
            services.AddDbContext<MahyarDbContext>(options => options.UseSqlServer(connectionString));
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<ISurahRepository, SurahRepository>();
            services.AddScoped<IQuranImportLog, QuranImportLog>();
            services.AddScoped<IQuranReadQueries, QuranReadQueries>();
            services.AddScoped<IQuranStructure, QuranStructure>();
            services.AddScoped<IReadingPlanRepository, ReadingPlanRepository>();
            services.AddScoped<IReadingSessionRepository, ReadingSessionRepository>();
            services.AddScoped<IReadingProgressQueries, ReadingProgressQueries>();

            // UC-55, UC-56
            services.AddScoped<IDataExportStore, DataExportStore>();
            services.AddScoped<IAccountStatusQueries, AccountStatusQueries>();
            services.AddScoped<IPersonalDataSection, ReadingPersonalDataSection>();

            // translations, UC-49, UC-51, UC-08, UC-36
            services.AddScoped<ITranslationRepository, TranslationRepository>();
            services.AddScoped<ITranslationVerseStore, TranslationVerseStore>();
            services.AddScoped<ITranslationQueries, TranslationQueries>();

            // tafsir, UC-50, UC-37
            services.AddScoped<ITafsirRepository, TafsirRepository>();
            services.AddScoped<ITafsirVerseStore, TafsirVerseStore>();
            services.AddScoped<ITafsirQueries, TafsirQueries>();

            // UC-52
            services.AddScoped<IContentRevisionRepository, ContentRevisionRepository>();
            services.AddScoped<IContentTexts, ContentTexts>();
            services.AddScoped<IContentRevisionQueries, ContentRevisionQueries>();

            // UC-09
            services.AddScoped<IRecitationRepository, RecitationRepository>();
            services.AddScoped<IRecitationQueries, RecitationQueries>();

            // UC-42, UC-43
            services.AddScoped<IReminderRepository, ReminderRepository>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<IReminderQueries, ReminderQueries>();
            services.AddScoped<IPersonalDataSection, ReminderPersonalDataSection>();

            // UC-32, UC-53
            services.AddScoped<ISearchIndex, SearchIndex>();
            services.AddScoped<ISearchSources, SearchSources>();

            // UC-12 to UC-19
            services.AddScoped<ICollectionRepository, CollectionRepository>();
            services.AddScoped<INoteRepository, NoteRepository>();
            services.AddScoped<IHighlightRepository, HighlightRepository>();
            services.AddScoped<IPersonalStudyQueries, PersonalStudyQueries>();
            services.AddScoped<IPersonalDataSection, PersonalStudyPersonalDataSection>();

            return services;
        }
    }
}
