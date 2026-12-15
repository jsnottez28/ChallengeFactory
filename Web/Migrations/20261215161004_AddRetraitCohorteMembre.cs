using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Web.Migrations
{
    /// <inheritdoc />
    public partial class AddRetraitCohorteMembre : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CommentaireRetrait",
                table: "CohorteMembres",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DateRetrait",
                table: "CohorteMembres",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RetireParId",
                table: "CohorteMembres",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CohorteMembres_RetireParId",
                table: "CohorteMembres",
                column: "RetireParId");

            migrationBuilder.AddForeignKey(
                name: "FK_CohorteMembres_AspNetUsers_RetireParId",
                table: "CohorteMembres",
                column: "RetireParId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CohorteMembres_AspNetUsers_RetireParId",
                table: "CohorteMembres");

            migrationBuilder.DropIndex(
                name: "IX_CohorteMembres_RetireParId",
                table: "CohorteMembres");

            migrationBuilder.DropColumn(
                name: "CommentaireRetrait",
                table: "CohorteMembres");

            migrationBuilder.DropColumn(
                name: "DateRetrait",
                table: "CohorteMembres");

            migrationBuilder.DropColumn(
                name: "RetireParId",
                table: "CohorteMembres");
        }
    }
}
