using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Videx.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCommentIsGif : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsGif",
                table: "Comments",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsGif",
                table: "Comments");
        }
    }
}
