using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SP2026.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ChangeUserIdToGuid : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---------- Phase A: drop all FKs so columns can be altered ----------
            migrationBuilder.DropForeignKey(name: "FK_Reports_Users_UserId", table: "Reports");
            migrationBuilder.DropForeignKey(name: "FK_Comments_Reports_ReportId", table: "Comments");
            migrationBuilder.DropForeignKey(name: "FK_Images_Reports_ReportId", table: "Images");
            migrationBuilder.DropForeignKey(name: "FK_StatusHistories_Reports_ReportId", table: "StatusHistories");


            migrationBuilder.DropIndex(name: "IX_Reports_UserId", table: "Reports");
            migrationBuilder.DropIndex(name: "IX_Comments_ReportId", table: "Comments");
            migrationBuilder.DropIndex(name: "IX_Images_ReportId", table: "Images");
            migrationBuilder.DropIndex(name: "IX_StatusHistories_ReportId", table: "StatusHistories");


            // ---------- Phase B: add new Guid columns 

            migrationBuilder.AddColumn<Guid>(name: "NewId", table: "Users", type: "uniqueidentifier", nullable: true);

            migrationBuilder.AddColumn<Guid>(name: "NewId", table: "Reports", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "NewUserId", table: "Reports", type: "uniqueidentifier", nullable: true);

            migrationBuilder.AddColumn<Guid>(name: "NewId", table: "Comments", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "NewReportId", table: "Comments", type: "uniqueidentifier", nullable: true);

            migrationBuilder.AddColumn<Guid>(name: "NewId", table: "Images", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "NewReportId", table: "Images", type: "uniqueidentifier", nullable: true);

            migrationBuilder.AddColumn<Guid>(name: "NewId", table: "StatusHistories", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "NewReportId", table: "StatusHistories", type: "uniqueidentifier", nullable: true);

            // ---------- Phase C: populate ----------
            // Users first (no dependencies)
            migrationBuilder.Sql("UPDATE Users SET NewId = NEWID();");

            // Reports: own new id + FK to Users' new id
            migrationBuilder.Sql("UPDATE Reports SET NewId = NEWID();");
            migrationBuilder.Sql(@"
        UPDATE r
        SET r.NewUserId = u.NewId
        FROM Reports r
        INNER JOIN Users u ON r.UserId = u.Id;
    ");

            // Comments: own new id + FK to Reports' new id
            migrationBuilder.Sql("UPDATE Comments SET NewId = NEWID();");
            migrationBuilder.Sql(@"
        UPDATE c
        SET c.NewReportId = r.NewId
        FROM Comments c
        INNER JOIN Reports r ON c.ReportId = r.Id;
    ");

            // Images: same pattern
            migrationBuilder.Sql("UPDATE Images SET NewId = NEWID();");
            migrationBuilder.Sql(@"
        UPDATE i
        SET i.NewReportId = r.NewId
        FROM Images i
        INNER JOIN Reports r ON i.ReportId = r.Id;
    ");

            // StatusHistories: same pattern
            migrationBuilder.Sql("UPDATE StatusHistories SET NewId = NEWID();");
            migrationBuilder.Sql(@"
        UPDATE sh
        SET sh.NewReportId = r.NewId
        FROM StatusHistories sh
        INNER JOIN Reports r ON sh.ReportId = r.Id;
    ");

            // ---------- Phase D: drop old PKs and old int columns ----------
            migrationBuilder.DropPrimaryKey(name: "PK_Users", table: "Users");
            migrationBuilder.DropPrimaryKey(name: "PK_Reports", table: "Reports");
            migrationBuilder.DropPrimaryKey(name: "PK_Comments", table: "Comments");
            migrationBuilder.DropPrimaryKey(name: "PK_Images", table: "Images");
            migrationBuilder.DropPrimaryKey(name: "PK_StatusHistories", table: "StatusHistories");

            migrationBuilder.DropColumn(name: "Id", table: "Users");

            migrationBuilder.DropColumn(name: "Id", table: "Reports");
            migrationBuilder.DropColumn(name: "UserId", table: "Reports");

            migrationBuilder.DropColumn(name: "Id", table: "Comments");
            migrationBuilder.DropColumn(name: "ReportId", table: "Comments");

            migrationBuilder.DropColumn(name: "Id", table: "Images");
            migrationBuilder.DropColumn(name: "ReportId", table: "Images");

            migrationBuilder.DropColumn(name: "Id", table: "StatusHistories");
            migrationBuilder.DropColumn(name: "ReportId", table: "StatusHistories");

            // ---------- Phase E: rename new columns into place ----------
            migrationBuilder.RenameColumn(name: "NewId", table: "Users", newName: "Id");

            migrationBuilder.RenameColumn(name: "NewId", table: "Reports", newName: "Id");
            migrationBuilder.RenameColumn(name: "NewUserId", table: "Reports", newName: "UserId");

            migrationBuilder.RenameColumn(name: "NewId", table: "Comments", newName: "Id");
            migrationBuilder.RenameColumn(name: "NewReportId", table: "Comments", newName: "ReportId");

            migrationBuilder.RenameColumn(name: "NewId", table: "Images", newName: "Id");
            migrationBuilder.RenameColumn(name: "NewReportId", table: "Images", newName: "ReportId");

            migrationBuilder.RenameColumn(name: "NewId", table: "StatusHistories", newName: "Id");
            migrationBuilder.RenameColumn(name: "NewReportId", table: "StatusHistories", newName: "ReportId");

            // ---------- Phase F: enforce NOT NULL ----------
            migrationBuilder.AlterColumn<Guid>(name: "Id", table: "Users", type: "uniqueidentifier", nullable: false);

            migrationBuilder.AlterColumn<Guid>(name: "Id", table: "Reports", type: "uniqueidentifier", nullable: false);
            migrationBuilder.AlterColumn<Guid>(name: "UserId", table: "Reports", type: "uniqueidentifier", nullable: false);

            migrationBuilder.AlterColumn<Guid>(name: "Id", table: "Comments", type: "uniqueidentifier", nullable: false);
            migrationBuilder.AlterColumn<Guid>(name: "ReportId", table: "Comments", type: "uniqueidentifier", nullable: false);

            migrationBuilder.AlterColumn<Guid>(name: "Id", table: "Images", type: "uniqueidentifier", nullable: false);
            migrationBuilder.AlterColumn<Guid>(name: "ReportId", table: "Images", type: "uniqueidentifier", nullable: false);

            migrationBuilder.AlterColumn<Guid>(name: "Id", table: "StatusHistories", type: "uniqueidentifier", nullable: false);
            migrationBuilder.AlterColumn<Guid>(name: "ReportId", table: "StatusHistories", type: "uniqueidentifier", nullable: false);

            // ---------- Phase G: re-add PKs ----------
            migrationBuilder.AddPrimaryKey(name: "PK_Users", table: "Users", column: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_Reports", table: "Reports", column: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_Comments", table: "Comments", column: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_Images", table: "Images", column: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_StatusHistories", table: "StatusHistories", column: "Id");

            // ---------- Phase H: re-add FKs ----------
            migrationBuilder.CreateIndex(name: "IX_Reports_UserId", table: "Reports", column: "UserId");
            migrationBuilder.CreateIndex(name: "IX_Comments_ReportId", table: "Comments", column: "ReportId");
            migrationBuilder.CreateIndex(name: "IX_Images_ReportId", table: "Images", column: "ReportId");
            migrationBuilder.CreateIndex(name: "IX_StatusHistories_ReportId", table: "StatusHistories", column: "ReportId");

            migrationBuilder.AddForeignKey(
                    name: "FK_Reports_Users_UserId", table: "Reports", column: "UserId",
                    principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Comments_Reports_ReportId", table: "Comments", column: "ReportId",
                principalTable: "Reports", principalColumn: "Id", onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Images_Reports_ReportId", table: "Images", column: "ReportId",
                principalTable: "Reports", principalColumn: "Id", onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StatusHistories_Reports_ReportId", table: "StatusHistories", column: "ReportId",
                principalTable: "Reports", principalColumn: "Id", onDelete: ReferentialAction.Cascade);

        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("This migration is not reversible because it regenerates all primary keys.");
        }
    }
}
