using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlackHat.Vrs.Infrastructure.Migrations
{
    /// <inheritdoc />
    // AddVehicleModelsAndUniqueAppointmentSlots migration'ı araç model tablosunu ve randevu slot unique indexini ekler.
    // EF Core database update sırasında mevcut şemayı yeni iş kurallarına uyumlu hale getirir.
    public partial class AddVehicleModelsAndUniqueAppointmentSlots : Migration
    {
        /// <inheritdoc />
        // Migration uygulanırken VehicleModels tablosunu ve tarih+saat benzersiz indexini oluşturur.
        // Randevu slot çakışmalarını veritabanı seviyesinde engeller.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Randevular_AppointmentDate_AppointmentTime",
                table: "Randevular");

            migrationBuilder.CreateTable(
                name: "VehicleModels",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Brand = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ModelName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleModels", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_AppointmentDate_AppointmentTime",
                table: "Randevular",
                columns: new[] { "AppointmentDate", "AppointmentTime" },
                unique: true,
                filter: "[Status] <> 'Iptal' AND [Status] <> 'Reddedildi'");

            migrationBuilder.CreateIndex(
                name: "IX_VehicleModels_Brand_ModelName",
                table: "VehicleModels",
                columns: new[] { "Brand", "ModelName" },
                unique: true);
        }

        /// <inheritdoc />
        // Migration geri alınırken eklenen tablo ve unique index değişikliklerini kaldırır.
        // Önceki randevu index yapısını geri kurar.
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VehicleModels");

            migrationBuilder.DropIndex(
                name: "IX_Randevular_AppointmentDate_AppointmentTime",
                table: "Randevular");

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_AppointmentDate_AppointmentTime",
                table: "Randevular",
                columns: new[] { "AppointmentDate", "AppointmentTime" });
        }
    }
}
