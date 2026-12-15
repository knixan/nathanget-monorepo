using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nathanget.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPendingRegistrations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "VerificationEmailSentAt",
                table: "AspNetUsers",
                newName: "AlreadyRegisteredEmailSentAt");

            migrationBuilder.CreateTable(
                name: "PendingRegistrations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    Username = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    FirstName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    BirthDate = table.Column<DateOnly>(type: "date", nullable: false),
                    SexAssignedAtBirth = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EmailSentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PendingRegistrations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PendingRegistrations_CreatedAt",
                table: "PendingRegistrations",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_PendingRegistrations_Email",
                table: "PendingRegistrations",
                column: "Email",
                unique: true);

            // Konton skapas från och med nu först när e-posten är bekräftad. De gamla obekräftade
            // har ingen länk som fungerar längre och skulle bara blockera sin adress och sitt
            // smeknamn. Går inte att ångra (Down återskapar dem inte).
            migrationBuilder.Sql("""DELETE FROM "AspNetUsers" WHERE NOT "EmailConfirmed";""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PendingRegistrations");

            migrationBuilder.RenameColumn(
                name: "AlreadyRegisteredEmailSentAt",
                table: "AspNetUsers",
                newName: "VerificationEmailSentAt");
        }
    }
}
