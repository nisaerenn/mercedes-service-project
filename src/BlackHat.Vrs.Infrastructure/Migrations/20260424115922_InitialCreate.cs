using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlackHat.Vrs.Infrastructure.Migrations
{
    /// <inheritdoc />
    // InitialCreate migration'ı projenin ilk veritabanı şemasını oluşturur.
    // Roller, kullanıcılar, araçlar, randevular, iş emirleri, stok ve fatura tablolarını içerir.
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        // Migration uygulanırken ilk tablo, ilişki ve index yapısını oluşturur.
        // Uygulamanın temel domain şemasını SQL Server üzerinde hazırlar.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Hizmetler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ServiceName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    BasePrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EstimatedMinutes = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hizmetler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Roller",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roller", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Yedek_Parcalar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PartName = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    PartCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    StockQuantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CriticalThreshold = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Yedek_Parcalar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Kullanicilar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kullanicilar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Kullanicilar_Roller_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roller",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Araclar",
                columns: table => new
                {
                    Vin = table.Column<string>(type: "nvarchar(17)", maxLength: 17, nullable: false),
                    Plate = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Model = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ModelYear = table.Column<int>(type: "int", nullable: false),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Araclar", x => x.Vin);
                    table.ForeignKey(
                        name: "FK_Araclar_Kullanicilar_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Randevular",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VehicleVin = table.Column<string>(type: "nvarchar(17)", maxLength: 17, nullable: false),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    AppointmentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    AppointmentTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Randevular", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Randevular_Araclar_VehicleVin",
                        column: x => x.VehicleVin,
                        principalTable: "Araclar",
                        principalColumn: "Vin",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Randevular_Kullanicilar_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Is_Emirleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkOrderNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AppointmentId = table.Column<int>(type: "int", nullable: false),
                    AdvisorId = table.Column<int>(type: "int", nullable: false),
                    TechnicianId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    FaultDescription = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    TechnicalNotes = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    LaborTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PartsTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsLocked = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Is_Emirleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Is_Emirleri_Kullanicilar_AdvisorId",
                        column: x => x.AdvisorId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Is_Emirleri_Kullanicilar_TechnicianId",
                        column: x => x.TechnicianId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Is_Emirleri_Randevular_AppointmentId",
                        column: x => x.AppointmentId,
                        principalTable: "Randevular",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Faturalar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    WorkOrderId = table.Column<int>(type: "int", nullable: false),
                    IssueDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SubTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    VatRate = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    VatAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    GrandTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsFinalized = table.Column<bool>(type: "bit", nullable: false),
                    CreatedByAdvisorId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Faturalar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Faturalar_Is_Emirleri_WorkOrderId",
                        column: x => x.WorkOrderId,
                        principalTable: "Is_Emirleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Faturalar_Kullanicilar_CreatedByAdvisorId",
                        column: x => x.CreatedByAdvisorId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Is_Detaylari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkOrderId = table.Column<int>(type: "int", nullable: false),
                    ServiceId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LineTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Is_Detaylari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Is_Detaylari_Hizmetler_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Hizmetler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Is_Detaylari_Is_Emirleri_WorkOrderId",
                        column: x => x.WorkOrderId,
                        principalTable: "Is_Emirleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Parca_Kullanimi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkOrderId = table.Column<int>(type: "int", nullable: false),
                    SparePartId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LineTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsedByTechnicianId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Parca_Kullanimi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Parca_Kullanimi_Is_Emirleri_WorkOrderId",
                        column: x => x.WorkOrderId,
                        principalTable: "Is_Emirleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Parca_Kullanimi_Kullanicilar_UsedByTechnicianId",
                        column: x => x.UsedByTechnicianId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Parca_Kullanimi_Yedek_Parcalar_SparePartId",
                        column: x => x.SparePartId,
                        principalTable: "Yedek_Parcalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Tedarik_Talepleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SparePartId = table.Column<int>(type: "int", nullable: false),
                    WorkOrderId = table.Column<int>(type: "int", nullable: true),
                    RequestedQuantity = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tedarik_Talepleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Tedarik_Talepleri_Is_Emirleri_WorkOrderId",
                        column: x => x.WorkOrderId,
                        principalTable: "Is_Emirleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Tedarik_Talepleri_Kullanicilar_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Tedarik_Talepleri_Yedek_Parcalar_SparePartId",
                        column: x => x.SparePartId,
                        principalTable: "Yedek_Parcalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Araclar_CustomerId",
                table: "Araclar",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Araclar_Plate",
                table: "Araclar",
                column: "Plate",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Faturalar_CreatedByAdvisorId",
                table: "Faturalar",
                column: "CreatedByAdvisorId");

            migrationBuilder.CreateIndex(
                name: "IX_Faturalar_InvoiceNo",
                table: "Faturalar",
                column: "InvoiceNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Faturalar_WorkOrderId",
                table: "Faturalar",
                column: "WorkOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Is_Detaylari_ServiceId",
                table: "Is_Detaylari",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Is_Detaylari_WorkOrderId",
                table: "Is_Detaylari",
                column: "WorkOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Is_Emirleri_AdvisorId",
                table: "Is_Emirleri",
                column: "AdvisorId");

            migrationBuilder.CreateIndex(
                name: "IX_Is_Emirleri_AppointmentId",
                table: "Is_Emirleri",
                column: "AppointmentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Is_Emirleri_TechnicianId",
                table: "Is_Emirleri",
                column: "TechnicianId");

            migrationBuilder.CreateIndex(
                name: "IX_Is_Emirleri_WorkOrderNo",
                table: "Is_Emirleri",
                column: "WorkOrderNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_Email",
                table: "Kullanicilar",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_RoleId",
                table: "Kullanicilar",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_Parca_Kullanimi_SparePartId",
                table: "Parca_Kullanimi",
                column: "SparePartId");

            migrationBuilder.CreateIndex(
                name: "IX_Parca_Kullanimi_UsedByTechnicianId",
                table: "Parca_Kullanimi",
                column: "UsedByTechnicianId");

            migrationBuilder.CreateIndex(
                name: "IX_Parca_Kullanimi_WorkOrderId",
                table: "Parca_Kullanimi",
                column: "WorkOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_AppointmentDate_AppointmentTime",
                table: "Randevular",
                columns: new[] { "AppointmentDate", "AppointmentTime" });

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_CustomerId",
                table: "Randevular",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_VehicleVin",
                table: "Randevular",
                column: "VehicleVin");

            migrationBuilder.CreateIndex(
                name: "IX_Roller_Name",
                table: "Roller",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tedarik_Talepleri_CreatedByUserId",
                table: "Tedarik_Talepleri",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Tedarik_Talepleri_SparePartId",
                table: "Tedarik_Talepleri",
                column: "SparePartId");

            migrationBuilder.CreateIndex(
                name: "IX_Tedarik_Talepleri_WorkOrderId",
                table: "Tedarik_Talepleri",
                column: "WorkOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Yedek_Parcalar_PartCode",
                table: "Yedek_Parcalar",
                column: "PartCode",
                unique: true,
                filter: "[PartCode] IS NOT NULL");
        }

        /// <inheritdoc />
        // Migration geri alınırken ilk şemada oluşturulan tabloları kaldırır.
        // Veritabanını migration öncesi duruma döndürmek için kullanılır.
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Faturalar");

            migrationBuilder.DropTable(
                name: "Is_Detaylari");

            migrationBuilder.DropTable(
                name: "Parca_Kullanimi");

            migrationBuilder.DropTable(
                name: "Tedarik_Talepleri");

            migrationBuilder.DropTable(
                name: "Hizmetler");

            migrationBuilder.DropTable(
                name: "Is_Emirleri");

            migrationBuilder.DropTable(
                name: "Yedek_Parcalar");

            migrationBuilder.DropTable(
                name: "Randevular");

            migrationBuilder.DropTable(
                name: "Araclar");

            migrationBuilder.DropTable(
                name: "Kullanicilar");

            migrationBuilder.DropTable(
                name: "Roller");
        }
    }
}
