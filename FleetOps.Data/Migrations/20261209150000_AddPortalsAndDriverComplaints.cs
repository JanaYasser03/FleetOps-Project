using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FleetOps.Migrations
{
    /// <inheritdoc />
    [Microsoft.EntityFrameworkCore.Infrastructure.DbContext(typeof(FleetOps.Data.ApplicationDbContext))]
    [Migration("20261209150000_AddPortalsAndDriverComplaints")]
    public partial class AddPortalsAndDriverComplaints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH('Customer', 'UserId') IS NULL
                BEGIN
                    ALTER TABLE [Customer] ADD [UserId] nvarchar(450) NULL;
                END
                """);

            migrationBuilder.CreateTable(
                name: "DriverComplaint",
                columns: table => new
                {
                    ComplaintId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DriverId = table.Column<int>(type: "int", nullable: false),
                    VehicleId = table.Column<int>(type: "int", nullable: false),
                    IssueType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DriverComplaint", x => x.ComplaintId);
                    table.ForeignKey(
                        name: "FK_DriverComplaint_Driver_DriverId",
                        column: x => x.DriverId,
                        principalTable: "Driver",
                        principalColumn: "DriverId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DriverComplaint_Vehicle_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicle",
                        principalColumn: "VehicleId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Customer_UserId' AND object_id = OBJECT_ID(N'Customer'))
                BEGIN
                    CREATE UNIQUE INDEX [IX_Customer_UserId] ON [Customer] ([UserId]) WHERE [UserId] IS NOT NULL;
                END
                """);

            migrationBuilder.CreateIndex(name: "IX_DriverComplaint_DriverId", table: "DriverComplaint", column: "DriverId");
            migrationBuilder.CreateIndex(name: "IX_DriverComplaint_VehicleId", table: "DriverComplaint", column: "VehicleId");
            migrationBuilder.CreateIndex(name: "IX_DriverComplaint_Status_CreatedAt", table: "DriverComplaint", columns: new[] { "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "DriverComplaint");
            migrationBuilder.DropIndex(name: "IX_Customer_UserId", table: "Customer");
            migrationBuilder.DropColumn(name: "UserId", table: "Customer");
        }
    }
}
