using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeterManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameSimulatorKeyToDeviceRootKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "SimulatorMasterKey",
                table: "MeterKeys",
                newName: "DeviceRootKey");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "DeviceRootKey",
                table: "MeterKeys",
                newName: "SimulatorMasterKey");
        }
    }
}
