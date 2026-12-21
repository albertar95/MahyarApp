using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mahyar.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSearchIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SearchDocuments",
                schema: "quran",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    SourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Surah = table.Column<short>(type: "smallint", nullable: false),
                    Verse = table.Column<short>(type: "smallint", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NormalizedText = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SearchDocuments", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SearchDocuments_Kind_SourceId_Surah_Verse",
                schema: "quran",
                table: "SearchDocuments",
                columns: new[] { "Kind", "SourceId", "Surah", "Verse" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SearchDocuments_Surah_Verse",
                schema: "quran",
                table: "SearchDocuments",
                columns: new[] { "Surah", "Verse" });

            // ADR-005: the Full-Text index is made only when the feature is installed; without it the search
            // falls back to LIKE. Dynamic SQL, and outside the transaction (a catalog cannot be made inside one).
            migrationBuilder.Sql(
                @"IF FULLTEXTSERVICEPROPERTY('IsFullTextInstalled') = 1
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = N'MahyarSearch')
        EXEC(N'CREATE FULLTEXT CATALOG [MahyarSearch]');
    IF NOT EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N'[quran].[SearchDocuments]'))
        EXEC(N'CREATE FULLTEXT INDEX ON [quran].[SearchDocuments] ([NormalizedText] LANGUAGE 0) KEY INDEX [PK_SearchDocuments] ON [MahyarSearch] WITH CHANGE_TRACKING AUTO, STOPLIST = OFF');
END",
                suppressTransaction: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"IF EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N'[quran].[SearchDocuments]'))
    EXEC(N'DROP FULLTEXT INDEX ON [quran].[SearchDocuments]');
IF EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = N'MahyarSearch')
    EXEC(N'DROP FULLTEXT CATALOG [MahyarSearch]');",
                suppressTransaction: true);

            migrationBuilder.DropTable(
                name: "SearchDocuments",
                schema: "quran");
        }
    }
}
