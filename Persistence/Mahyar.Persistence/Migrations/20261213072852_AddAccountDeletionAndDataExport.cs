using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mahyar.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountDeletionAndDataExport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletionRequestedAtUtc",
                schema: "identity",
                table: "Users",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ScheduledDeletionAtUtc",
                schema: "identity",
                table: "Users",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DataExports",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RequestedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Package = table.Column<byte[]>(type: "varbinary(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataExports", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_ScheduledDeletionAtUtc",
                schema: "identity",
                table: "Users",
                column: "ScheduledDeletionAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_DataExports_ExpiresAtUtc",
                schema: "identity",
                table: "DataExports",
                column: "ExpiresAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_DataExports_OnePending",
                schema: "identity",
                table: "DataExports",
                column: "UserId",
                unique: true,
                filter: "[Status] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_DataExports_UserId",
                schema: "identity",
                table: "DataExports",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DataExports",
                schema: "identity");

            migrationBuilder.DropIndex(
                name: "IX_Users_ScheduledDeletionAtUtc",
                schema: "identity",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "DeletionRequestedAtUtc",
                schema: "identity",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ScheduledDeletionAtUtc",
                schema: "identity",
                table: "Users");
        }
    }
}
