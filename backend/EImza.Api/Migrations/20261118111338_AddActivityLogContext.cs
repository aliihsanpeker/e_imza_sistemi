using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EImza.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddActivityLogContext : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "actor_name",
                table: "activity_logs",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "machine_name",
                table: "activity_logs",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "user_agent",
                table: "activity_logs",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "actor_name",
                table: "activity_logs");

            migrationBuilder.DropColumn(
                name: "machine_name",
                table: "activity_logs");

            migrationBuilder.DropColumn(
                name: "user_agent",
                table: "activity_logs");
        }
    }
}
