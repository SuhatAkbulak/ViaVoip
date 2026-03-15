using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ViaGuard.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "via_ProjectSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Agi_ApiKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Project_ApiKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Project_SecretKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Weaviate_Host = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Weaviate_Port = table.Column<int>(type: "int", nullable: true),
                    Weaviate_ApiKey = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Weaviate_MainVectorType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_via_ProjectSettings", x => x.Id));

            migrationBuilder.CreateTable(
                name: "VirtualPBXs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    host = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    username = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    password = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    externalNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    isActive = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    ConnectionType = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    TrunkName = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    OutboundContext = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    SipDomain = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    CreateTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_VirtualPBXs", x => x.Id));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "via_ProjectSettings");
            migrationBuilder.DropTable(name: "VirtualPBXs");
        }
    }
}
