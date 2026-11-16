using Mahyar.Domain.Reading;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Mahyar.Persistence.Tests.Reading
{
    public class ReadingModelTests
    {
        /// <summary>Only the model is read: no connection to SQL Server is opened.</summary>
        private static MahyarDbContext CreateModelOnlyContext()
        {
            var options = new DbContextOptionsBuilder<MahyarDbContext>()
                .UseSqlServer("Server=.;Database=ModelOnly;Trusted_Connection=True")
                .Options;

            return new MahyarDbContext(options);
        }

        [Fact]
        public void Model_maps_ReadingPlan_and_ReadingSession_to_the_reading_schema_with_their_table_names()
        {
            using var context = CreateModelOnlyContext();
            var model = context.Model;

            var plan = model.FindEntityType(typeof(ReadingPlan));
            var session = model.FindEntityType(typeof(ReadingSession));

            Assert.NotNull(plan);
            Assert.NotNull(session);
            Assert.Equal("ReadingPlans", plan!.GetTableName());
            Assert.Equal("reading", plan.GetSchema());
            Assert.Equal("ReadingSessions", session!.GetTableName());
            Assert.Equal("reading", session.GetSchema());
        }

        [Fact]
        public void Model_stores_the_goal_range_in_FromSurah_FromVerse_ToSurah_and_ToVerse_columns_of_ReadingPlans()
        {
            using var context = CreateModelOnlyContext();

            var columns = context.Model.GetEntityTypes()
                .Where(entityType => entityType.GetTableName() == "ReadingPlans")
                .SelectMany(entityType => entityType.GetProperties())
                .Select(property => property.GetColumnName())
                .ToList();

            Assert.Contains("FromSurah", columns);
            Assert.Contains("FromVerse", columns);
            Assert.Contains("ToSurah", columns);
            Assert.Contains("ToVerse", columns);
        }

        [Fact]
        public void Model_stores_Status_as_int_on_ReadingPlan_and_ReadingSession()
        {
            using var context = CreateModelOnlyContext();
            var model = context.Model;

            var planStatus = model.FindEntityType(typeof(ReadingPlan))!.FindProperty(nameof(ReadingPlan.Status));
            var sessionStatus = model.FindEntityType(typeof(ReadingSession))!.FindProperty(nameof(ReadingSession.Status));

            Assert.NotNull(planStatus);
            Assert.NotNull(sessionStatus);
            Assert.Equal(typeof(int), planStatus!.GetProviderClrType());
            Assert.Equal(typeof(int), sessionStatus!.GetProviderClrType());
        }

        [Fact]
        public void StartedAtUtc_converter_reads_a_session_time_back_as_DateTimeKind_Utc()
        {
            using var context = CreateModelOnlyContext();
            var property = context.Model.FindEntityType(typeof(ReadingSession))!
                .FindProperty(nameof(ReadingSession.StartedAtUtc));

            var converter = property!.GetValueConverter();
            Assert.NotNull(converter);

            // SQL Server returns DateTimeKind.Unspecified for datetime2 columns.
            var fromStore = new DateTime(2026, 11, 2, 9, 0, 0, DateTimeKind.Unspecified);
            var read = Assert.IsType<DateTime>(converter!.ConvertFromProvider(fromStore));

            Assert.Equal(DateTimeKind.Utc, read.Kind);
            Assert.Equal(fromStore.Ticks, read.Ticks);
        }

        [Fact]
        public void CompletedAtUtc_converter_marks_a_stored_time_as_Utc_and_keeps_null_as_null()
        {
            using var context = CreateModelOnlyContext();
            var property = context.Model.FindEntityType(typeof(ReadingSession))!
                .FindProperty(nameof(ReadingSession.CompletedAtUtc));

            var converter = property!.GetValueConverter();
            Assert.NotNull(converter);

            var read = Assert.IsType<DateTime>(
                converter!.ConvertFromProvider(new DateTime(2026, 11, 2, 9, 45, 0, DateTimeKind.Unspecified)));
            Assert.Equal(DateTimeKind.Utc, read.Kind);

            Assert.Null(converter.ConvertFromProvider(null));
        }
    }
}
