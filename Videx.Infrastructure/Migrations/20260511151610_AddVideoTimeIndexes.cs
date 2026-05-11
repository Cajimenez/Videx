using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Videx.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddVideoTimeIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Videos_BusinessId",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_ZoneId",
                table: "Videos");

            migrationBuilder.CreateIndex(
                name: "IX_Videos_BusinessId_RecordedAt",
                table: "Videos",
                columns: new[] { "BusinessId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Videos_RecordedAt",
                table: "Videos",
                column: "RecordedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Videos_ZoneId_RecordedAt",
                table: "Videos",
                columns: new[] { "ZoneId", "RecordedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Videos_BusinessId_RecordedAt",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_RecordedAt",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_ZoneId_RecordedAt",
                table: "Videos");

            migrationBuilder.CreateIndex(
                name: "IX_Videos_BusinessId",
                table: "Videos",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_Videos_ZoneId",
                table: "Videos",
                column: "ZoneId");
        }
    }
}
