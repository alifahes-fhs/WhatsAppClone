using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhatsAppClone.Migrations
{
    /// <inheritdoc />
    public partial class AddBlockedContact : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsBlocked",
                table: "Contacts",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsBlocked",
                table: "Contacts");
        }
    }
}
