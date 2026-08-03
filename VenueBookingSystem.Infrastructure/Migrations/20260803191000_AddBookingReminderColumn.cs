using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VenueBookingSystem.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingReminderColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsReminderSent",
                table: "Bookings",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsReminderSent",
                table: "Bookings");
        }
    }
}
