using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mahyar.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "quran");

            migrationBuilder.EnsureSchema(
                name: "reading");

            migrationBuilder.EnsureSchema(
                name: "identity");

            migrationBuilder.CreateTable(
                name: "ImportRecords",
                schema: "quran",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Version = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Checksum = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    SurahCount = table.Column<int>(type: "int", nullable: false),
                    VerseCount = table.Column<int>(type: "int", nullable: false),
                    ImportedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportRecords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReadingPlans",
                schema: "reading",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromSurah = table.Column<short>(type: "smallint", nullable: false),
                    FromVerse = table.Column<short>(type: "smallint", nullable: false),
                    ToSurah = table.Column<short>(type: "smallint", nullable: false),
                    ToVerse = table.Column<short>(type: "smallint", nullable: false),
                    Goal_Frequency = table.Column<int>(type: "int", nullable: false),
                    Goal_Deadline = table.Column<DateOnly>(type: "date", nullable: true),
                    Progress_CurrentPosition_Surah = table.Column<short>(type: "smallint", nullable: true),
                    Progress_CurrentPosition_Verse = table.Column<short>(type: "smallint", nullable: true),
                    Progress_PercentageComplete = table.Column<double>(type: "float", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReadingPlans", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReadingSessions",
                schema: "reading",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReadingPlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastPosition_Surah = table.Column<short>(type: "smallint", nullable: true),
                    LastPosition_Verse = table.Column<short>(type: "smallint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReadingSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Surahs",
                schema: "quran",
                columns: table => new
                {
                    Number = table.Column<short>(type: "smallint", nullable: false),
                    ArabicName = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TransliteratedName = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    EnglishMeaning = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RevelationType = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    OrderOfRevelation = table.Column<short>(type: "smallint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Surahs", x => x.Number);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    TimeZone = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PreferredLanguage = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Theme = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    NotificationsEnabled = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Verses",
                schema: "quran",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    ArabicText = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Juz = table.Column<short>(type: "smallint", nullable: false),
                    Hizb = table.Column<short>(type: "smallint", nullable: false),
                    Page = table.Column<short>(type: "smallint", nullable: false),
                    Ruku = table.Column<short>(type: "smallint", nullable: false),
                    SurahNumber = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Verses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Verses_Surahs_SurahNumber",
                        column: x => x.SurahNumber,
                        principalSchema: "quran",
                        principalTable: "Surahs",
                        principalColumn: "Number",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserProfiles",
                schema: "identity",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Bio = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AvatarUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserProfiles", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_UserProfiles_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReadingPlans_UserId",
                schema: "reading",
                table: "ReadingPlans",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReadingSessions_ReadingPlanId",
                schema: "reading",
                table: "ReadingSessions",
                column: "ReadingPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_ReadingSessions_UserId",
                schema: "reading",
                table: "ReadingSessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                schema: "identity",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Verses_SurahNumber",
                schema: "quran",
                table: "Verses",
                column: "SurahNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImportRecords",
                schema: "quran");

            migrationBuilder.DropTable(
                name: "ReadingPlans",
                schema: "reading");

            migrationBuilder.DropTable(
                name: "ReadingSessions",
                schema: "reading");

            migrationBuilder.DropTable(
                name: "UserProfiles",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "Verses",
                schema: "quran");

            migrationBuilder.DropTable(
                name: "Users",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "Surahs",
                schema: "quran");
        }
    }
}
