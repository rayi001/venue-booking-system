using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VenueBookingSystem.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentTypeToBooking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DocumentType",
                table: "Bookings",
                type: "longtext",
                nullable: false)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DocumentType",
                table: "Bookings");
        }
    }
}
