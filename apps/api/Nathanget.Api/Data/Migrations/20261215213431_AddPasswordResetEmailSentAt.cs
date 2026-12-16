using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nathanget.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPasswordResetEmailSentAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PasswordResetEmailSentAt",
                table: "AspNetUsers",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PasswordResetEmailSentAt",
                table: "AspNetUsers");
        }
    }
}
