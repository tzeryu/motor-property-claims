using Claims.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Claims.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ClaimsDbContext))]
[Migration("20261227120000_AddUnifiedIncident")]
public partial class AddUnifiedIncident : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Incidents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IncidentNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                ReportedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IncidentDate = table.Column<DateOnly>(type: "date", nullable: false),
                Location = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Incidents", x => x.Id);
                table.ForeignKey(
                    name: "FK_Incidents_AspNetUsers_ReportedByUserId",
                    column: x => x.ReportedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.AddColumn<Guid>(
            name: "IncidentId",
            table: "Claims",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Claims_IncidentId",
            table: "Claims",
            column: "IncidentId");

        migrationBuilder.CreateIndex(
            name: "IX_Incidents_IncidentNumber",
            table: "Incidents",
            column: "IncidentNumber",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Incidents_ReportedByUserId",
            table: "Incidents",
            column: "ReportedByUserId");

        migrationBuilder.AddForeignKey(
            name: "FK_Claims_Incidents_IncidentId",
            table: "Claims",
            column: "IncidentId",
            principalTable: "Incidents",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Claims_Incidents_IncidentId",
            table: "Claims");

        migrationBuilder.DropIndex(name: "IX_Claims_IncidentId", table: "Claims");
        migrationBuilder.DropColumn(name: "IncidentId", table: "Claims");
        migrationBuilder.DropTable(name: "Incidents");
    }
}
