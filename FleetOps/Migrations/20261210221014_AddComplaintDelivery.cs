using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FleetOps.Migrations
{
    /// <inheritdoc />
    public partial class AddComplaintDelivery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DeliveryId",
                table: "DriverComplaint",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DriverComplaint_DeliveryId",
                table: "DriverComplaint",
                column: "DeliveryId");

            migrationBuilder.AddForeignKey(
                name: "FK_DriverComplaint_Delivery_DeliveryId",
                table: "DriverComplaint",
                column: "DeliveryId",
                principalTable: "Delivery",
                principalColumn: "DeliveryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DriverComplaint_Delivery_DeliveryId",
                table: "DriverComplaint");

            migrationBuilder.DropIndex(
                name: "IX_DriverComplaint_DeliveryId",
                table: "DriverComplaint");

            migrationBuilder.DropColumn(
                name: "DeliveryId",
                table: "DriverComplaint");
        }
    }
}
