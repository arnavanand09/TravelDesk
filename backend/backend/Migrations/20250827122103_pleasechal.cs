using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class pleasechal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TravelRequests_AspNetUsers_UserId",
                table: "TravelRequests");

            migrationBuilder.AddColumn<DateTime>(
                name: "AssignedToTravelAdminAt",
                table: "TravelRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "BookingStartedAt",
                table: "TravelRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CompletedAt",
                table: "TravelRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ManagerComments",
                table: "TravelRequests",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TravelAdminComments",
                table: "TravelRequests",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TravelAdminId",
                table: "TravelRequests",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BookingDocuments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TravelRequestId = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    FilePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    DocumentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UploadedBy = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Comments = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BookingDocuments_AspNetUsers_UploadedBy",
                        column: x => x.UploadedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_BookingDocuments_TravelRequests_TravelRequestId",
                        column: x => x.TravelRequestId,
                        principalTable: "TravelRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TravelRequests_TravelAdminId",
                table: "TravelRequests",
                column: "TravelAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingDocuments_TravelRequestId",
                table: "BookingDocuments",
                column: "TravelRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingDocuments_UploadedBy",
                table: "BookingDocuments",
                column: "UploadedBy");

            migrationBuilder.AddForeignKey(
                name: "FK_TravelRequests_AspNetUsers_TravelAdminId",
                table: "TravelRequests",
                column: "TravelAdminId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TravelRequests_AspNetUsers_UserId",
                table: "TravelRequests",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TravelRequests_AspNetUsers_TravelAdminId",
                table: "TravelRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_TravelRequests_AspNetUsers_UserId",
                table: "TravelRequests");

            migrationBuilder.DropTable(
                name: "BookingDocuments");

            migrationBuilder.DropIndex(
                name: "IX_TravelRequests_TravelAdminId",
                table: "TravelRequests");

            migrationBuilder.DropColumn(
                name: "AssignedToTravelAdminAt",
                table: "TravelRequests");

            migrationBuilder.DropColumn(
                name: "BookingStartedAt",
                table: "TravelRequests");

            migrationBuilder.DropColumn(
                name: "CompletedAt",
                table: "TravelRequests");

            migrationBuilder.DropColumn(
                name: "ManagerComments",
                table: "TravelRequests");

            migrationBuilder.DropColumn(
                name: "TravelAdminComments",
                table: "TravelRequests");

            migrationBuilder.DropColumn(
                name: "TravelAdminId",
                table: "TravelRequests");

            migrationBuilder.AddForeignKey(
                name: "FK_TravelRequests_AspNetUsers_UserId",
                table: "TravelRequests",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
