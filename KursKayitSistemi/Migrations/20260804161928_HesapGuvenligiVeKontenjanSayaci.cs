using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KursKayitSistemi.Migrations
{
    /// <summary>
    /// Replaces clear-text credentials with PBKDF2 hashes, moves the administrator out of
    /// source code into its own table, and adds the seat counter that makes the capacity
    /// check atomic.
    ///
    /// Not reversible for data: <c>Ogrenciler.Sifre</c> held clear-text passwords and is
    /// dropped rather than converted — a hash cannot be derived into the old column, and
    /// existing accounts must register again. On a database that already has rows, the new
    /// unique indexes will fail if duplicate student numbers, e-mails, course names or
    /// instructor names exist; clean those up before applying.
    /// </summary>
    public partial class HesapGuvenligiVeKontenjanSayaci : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Kurslar_Egitmenler_EgitmenId",
                table: "Kurslar");

            migrationBuilder.DropIndex(
                name: "IX_Basvurular_KursId",
                table: "Basvurular");

            migrationBuilder.DropColumn(
                name: "Sifre",
                table: "Ogrenciler");

            migrationBuilder.AddColumn<string>(
                name: "SifreHash",
                table: "Ogrenciler",
                type: "TEXT",
                maxLength: 256,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "KayitliSayisi",
                table: "Kurslar",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            // Seed the counter from the applications that already exist. Leaving it at the
            // default of 0 would make every existing course look empty, and the capacity
            // check would happily enrol students past Kontenjan.
            migrationBuilder.Sql(@"
                UPDATE Kurslar
                SET KayitliSayisi = (
                    SELECT COUNT(*) FROM Basvurular WHERE Basvurular.KursId = Kurslar.Id
                );");

            migrationBuilder.CreateTable(
                name: "Yoneticiler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KullaniciAdi = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    SifreHash = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    AdSoyad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Yoneticiler", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ogrenciler_Email",
                table: "Ogrenciler",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ogrenciler_OgrenciNo",
                table: "Ogrenciler",
                column: "OgrenciNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kurslar_KursAdi",
                table: "Kurslar",
                column: "KursAdi",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Egitmenler_AdSoyad",
                table: "Egitmenler",
                column: "AdSoyad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Basvurular_KursId_OgrenciId",
                table: "Basvurular",
                columns: new[] { "KursId", "OgrenciId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Yoneticiler_KullaniciAdi",
                table: "Yoneticiler",
                column: "KullaniciAdi",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Kurslar_Egitmenler_EgitmenId",
                table: "Kurslar",
                column: "EgitmenId",
                principalTable: "Egitmenler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Kurslar_Egitmenler_EgitmenId",
                table: "Kurslar");

            migrationBuilder.DropTable(
                name: "Yoneticiler");

            migrationBuilder.DropIndex(
                name: "IX_Ogrenciler_Email",
                table: "Ogrenciler");

            migrationBuilder.DropIndex(
                name: "IX_Ogrenciler_OgrenciNo",
                table: "Ogrenciler");

            migrationBuilder.DropIndex(
                name: "IX_Kurslar_KursAdi",
                table: "Kurslar");

            migrationBuilder.DropIndex(
                name: "IX_Egitmenler_AdSoyad",
                table: "Egitmenler");

            migrationBuilder.DropIndex(
                name: "IX_Basvurular_KursId_OgrenciId",
                table: "Basvurular");

            migrationBuilder.DropColumn(
                name: "SifreHash",
                table: "Ogrenciler");

            migrationBuilder.DropColumn(
                name: "KayitliSayisi",
                table: "Kurslar");

            migrationBuilder.AddColumn<string>(
                name: "Sifre",
                table: "Ogrenciler",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Basvurular_KursId",
                table: "Basvurular",
                column: "KursId");

            migrationBuilder.AddForeignKey(
                name: "FK_Kurslar_Egitmenler_EgitmenId",
                table: "Kurslar",
                column: "EgitmenId",
                principalTable: "Egitmenler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
