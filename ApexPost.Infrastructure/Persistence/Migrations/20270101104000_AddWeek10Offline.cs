using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ApexPost.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApexPostDbContext))]
[Migration("20270101104000_AddWeek10Offline")]
public sealed partial class AddWeek10Offline : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE dbo.IdempotencyKeys (
                Id uniqueidentifier NOT NULL CONSTRAINT PK_IdempotencyKeys PRIMARY KEY,
                DeviceId uniqueidentifier NOT NULL, Actor nvarchar(100) NOT NULL,
                RequestHash varchar(64) NOT NULL, StatusCode int NOT NULL,
                ContentType nvarchar(200) NULL, Location nvarchar(500) NULL,
                Response varbinary(max) NOT NULL,
                CreatedAtUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
                CreatedBy nvarchar(100) NOT NULL DEFAULT 'system', ModifiedAtUtc datetime2 NULL
            );
            CREATE TABLE dbo.Intakes (
                Id uniqueidentifier NOT NULL CONSTRAINT PK_Intakes PRIMARY KEY,
                IdempotencyKey uniqueidentifier NOT NULL,
                DeviceId uniqueidentifier NOT NULL, TrackingNumber varchar(12) NOT NULL,
                Condition nvarchar(20) NOT NULL, Notes nvarchar(2000) NOT NULL,
                Latitude float NULL, Longitude float NULL, Accuracy float NULL,
                CapturedAt datetime2 NOT NULL,
                CreatedAtUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
                CreatedBy nvarchar(100) NOT NULL DEFAULT 'system', ModifiedAtUtc datetime2 NULL
            );
            CREATE UNIQUE INDEX IX_Intakes_IdempotencyKey ON dbo.Intakes(IdempotencyKey);
            CREATE INDEX IX_Intakes_TrackingNumber ON dbo.Intakes(TrackingNumber);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("Intakes");
        migrationBuilder.DropTable("IdempotencyKeys");
    }

}
