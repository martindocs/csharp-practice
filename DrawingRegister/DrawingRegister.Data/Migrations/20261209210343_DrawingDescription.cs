using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DrawingRegister.Data.Migrations
{
    /// <inheritdoc />
    public partial class DrawingDescription : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DrawingDescription",
                table: "Drawings",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DrawingDescription",
                table: "Drawings");
        }
    }
}
