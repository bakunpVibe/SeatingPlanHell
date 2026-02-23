using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SeatingPlanHell.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddSeatCoordinates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "RelativeX",
                table: "SeatAssignments",
                type: "REAL",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "RelativeY",
                table: "SeatAssignments",
                type: "REAL",
                nullable: false,
                defaultValue: 0.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RelativeX",
                table: "SeatAssignments");

            migrationBuilder.DropColumn(
                name: "RelativeY",
                table: "SeatAssignments");
        }
    }
}
