using EzCondo.BackEndServer.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EzCondo.BackEndServer.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261208192000_PreserveLegacyContractMetadata")]
public sealed class PreserveLegacyContractMetadata : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE tenant.contracts ADD COLUMN IF NOT EXISTS contract_url text;
            ALTER TABLE tenant.contracts DROP CONSTRAINT ck_contracts_file_size_positive;
            ALTER TABLE tenant.contracts ADD CONSTRAINT ck_contracts_file_size_positive
                CHECK (file_size_bytes > 0 OR (file_size_bytes = 0 AND storage_key = ''));
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // The earlier migration also preserves the legacy column and metadata-only rows.
    }
}
