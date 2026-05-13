using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Videx.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddZoneCameraSlug : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CameraSlug",
                table: "Zones",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CameraSlug",
                table: "Zones");
        }
    }
}
