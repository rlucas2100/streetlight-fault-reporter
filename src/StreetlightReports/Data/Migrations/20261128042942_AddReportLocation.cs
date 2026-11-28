using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StreetlightReports.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReportLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "FaultReports",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "FaultReports",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_FaultReports_PinComplete",
                table: "FaultReports",
                sql: "(Latitude IS NULL AND Longitude IS NULL) OR (Latitude IS NOT NULL AND Longitude IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_FaultReports_PinComplete",
                table: "FaultReports");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "FaultReports");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "FaultReports");
        }
    }
}
