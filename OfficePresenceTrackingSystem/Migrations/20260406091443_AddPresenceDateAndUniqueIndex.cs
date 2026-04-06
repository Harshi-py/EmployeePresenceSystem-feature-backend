using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OfficePresenceTrackingSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddPresenceDateAndUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "LogoutTime",
                table: "PresenceRecords",
                newName: "LastLogout");

            migrationBuilder.RenameColumn(
                name: "LoginTime",
                table: "PresenceRecords",
                newName: "Date");

            migrationBuilder.AlterColumn<string>(
                name: "EmployeeName",
                table: "PresenceRecords",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<DateTime>(
                name: "FirstLogin",
                table: "PresenceRecords",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PresenceRecords_EmployeeName_Date",
                table: "PresenceRecords",
                columns: new[] { "EmployeeName", "Date" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PresenceRecords_EmployeeName_Date",
                table: "PresenceRecords");

            migrationBuilder.DropColumn(
                name: "FirstLogin",
                table: "PresenceRecords");

            migrationBuilder.RenameColumn(
                name: "LastLogout",
                table: "PresenceRecords",
                newName: "LogoutTime");

            migrationBuilder.RenameColumn(
                name: "Date",
                table: "PresenceRecords",
                newName: "LoginTime");

            migrationBuilder.AlterColumn<string>(
                name: "EmployeeName",
                table: "PresenceRecords",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");
        }
    }
}
