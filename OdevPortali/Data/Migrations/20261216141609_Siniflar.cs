using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OdevPortali.Data.Migrations
{
    /// <inheritdoc />
    public partial class Siniflar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // NOT: EF bu migration'a DersKayitlari tablosunu en başta silerek başlıyordu. Mevcut kayıtlar
            // kaybolmasın diye tablo en sonda, veriler sınıf yapısına aktarıldıktan sonra silinir.
            migrationBuilder.AddColumn<int>(
                name: "SinifId",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Siniflar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Siniflar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DersSiniflari",
                columns: table => new
                {
                    DersId = table.Column<int>(type: "int", nullable: false),
                    SinifId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DersSiniflari", x => new { x.DersId, x.SinifId });
                    table.ForeignKey(
                        name: "FK_DersSiniflari_Dersler_DersId",
                        column: x => x.DersId,
                        principalTable: "Dersler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DersSiniflari_Siniflar_SinifId",
                        column: x => x.SinifId,
                        principalTable: "Siniflar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OdevSiniflari",
                columns: table => new
                {
                    OdevId = table.Column<int>(type: "int", nullable: false),
                    SinifId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OdevSiniflari", x => new { x.OdevId, x.SinifId });
                    table.ForeignKey(
                        name: "FK_OdevSiniflari_Odevler_OdevId",
                        column: x => x.OdevId,
                        principalTable: "Odevler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OdevSiniflari_Siniflar_SinifId",
                        column: x => x.SinifId,
                        principalTable: "Siniflar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_SinifId",
                table: "AspNetUsers",
                column: "SinifId");

            migrationBuilder.CreateIndex(
                name: "IX_DersSiniflari_SinifId",
                table: "DersSiniflari",
                column: "SinifId");

            migrationBuilder.CreateIndex(
                name: "IX_OdevSiniflari_SinifId",
                table: "OdevSiniflari",
                column: "SinifId");

            migrationBuilder.CreateIndex(
                name: "IX_Siniflar_Ad",
                table: "Siniflar",
                column: "Ad",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_Siniflar_SinifId",
                table: "AspNetUsers",
                column: "SinifId",
                principalTable: "Siniflar",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // ---------- Mevcut verinin sınıf yapısına aktarılması ----------
            // Öğrenci varsa bütün öğrenciler tek bir sınıfa toplanır; derse kayıtlı öğrencisi olan dersler
            // bu sınıfa açılır ve o derslerin ödevleri bu sınıfa verilmiş sayılır. Böylece kimse dersini kaybetmez;
            // admin daha sonra Sınıflar sayfasından yeni sınıflar açıp öğrencileri dağıtabilir.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM AspNetUserRoles WHERE RoleId = 3)
BEGIN
    INSERT INTO Siniflar (Ad, Aciklama, OlusturmaTarihi)
    VALUES (N'Bilgisayar Müh. 2-A', N'Sınıf yapısına geçmeden önceki öğrenciler', GETDATE());
    DECLARE @sinif int = SCOPE_IDENTITY();

    UPDATE AspNetUsers SET SinifId = @sinif
    WHERE Id IN (SELECT UserId FROM AspNetUserRoles WHERE RoleId = 3);

    INSERT INTO DersSiniflari (DersId, SinifId)
    SELECT DISTINCT DersId, @sinif FROM DersKayitlari;

    INSERT INTO OdevSiniflari (OdevId, SinifId)
    SELECT o.Id, @sinif FROM Odevler o
    WHERE o.DersId IN (SELECT DISTINCT DersId FROM DersKayitlari);
END");

            // Ders kaydı artık sınıftan geldiği için eski ara tablo kaldırılır
            migrationBuilder.DropTable(
                name: "DersKayitlari");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Geri alma: önce DersKayitlari yeniden kurulur ve sınıflardan doldurulur, sonra sınıf tabloları silinir
            migrationBuilder.CreateTable(
                name: "DersKayitlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DersId = table.Column<int>(type: "int", nullable: false),
                    OgrenciId = table.Column<int>(type: "int", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DersKayitlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DersKayitlari_AspNetUsers_OgrenciId",
                        column: x => x.OgrenciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DersKayitlari_Dersler_DersId",
                        column: x => x.DersId,
                        principalTable: "Dersler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DersKayitlari_DersId_OgrenciId",
                table: "DersKayitlari",
                columns: new[] { "DersId", "OgrenciId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DersKayitlari_OgrenciId",
                table: "DersKayitlari",
                column: "OgrenciId");

            // Bir öğrenci, sınıfının açık olduğu her derse kayıtlı olur
            migrationBuilder.Sql(@"
INSERT INTO DersKayitlari (DersId, OgrenciId, OlusturmaTarihi)
SELECT ds.DersId, u.Id, GETDATE()
FROM DersSiniflari ds
JOIN AspNetUsers u ON u.SinifId = ds.SinifId;");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_Siniflar_SinifId",
                table: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "DersSiniflari");

            migrationBuilder.DropTable(
                name: "OdevSiniflari");

            migrationBuilder.DropTable(
                name: "Siniflar");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_SinifId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "SinifId",
                table: "AspNetUsers");
        }
    }
}
