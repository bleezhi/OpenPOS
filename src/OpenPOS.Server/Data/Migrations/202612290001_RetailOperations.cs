using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OpenPOS.Server.Data;

namespace OpenPOS.Server.Data.Migrations;

[DbContext(typeof(OpenPosDbContext))]
[Migration("202612290001_RetailOperations")]
public sealed class RetailOperations : Migration
{
 protected override void Up(MigrationBuilder m)
 {
  m.Sql("CREATE TABLE staff_users (\"Id\" uuid PRIMARY KEY, \"Username\" varchar(80) NOT NULL UNIQUE, \"PasswordHash\" varchar(256) NOT NULL, \"Role\" varchar(20) NOT NULL, \"IsActive\" boolean NOT NULL, \"CreatedAt\" timestamptz NOT NULL);");
  m.Sql("CREATE TABLE stores (\"Id\" uuid PRIMARY KEY, \"Code\" varchar(32) NOT NULL UNIQUE, \"Name\" varchar(160) NOT NULL, \"Address\" varchar(300), \"IsActive\" boolean NOT NULL, \"CreatedAt\" timestamptz NOT NULL);");
  m.Sql("CREATE TABLE registers (\"Id\" uuid PRIMARY KEY, \"StoreId\" uuid NOT NULL REFERENCES stores(\"Id\") ON DELETE RESTRICT, \"Code\" varchar(32) NOT NULL, \"Name\" varchar(100) NOT NULL, \"DeviceType\" varchar(24) NOT NULL, \"RegistrationTokenHash\" varchar(64) NOT NULL, \"IsActive\" boolean NOT NULL, \"CreatedAt\" timestamptz NOT NULL, \"LastSeenAt\" timestamptz, UNIQUE(\"StoreId\",\"Code\"));");
  m.Sql("CREATE TABLE cash_shifts (\"Id\" uuid PRIMARY KEY, \"RegisterId\" uuid NOT NULL REFERENCES registers(\"Id\") ON DELETE RESTRICT, \"CashierId\" uuid NOT NULL REFERENCES staff_users(\"Id\") ON DELETE RESTRICT, \"OpeningFloat\" numeric(12,2) NOT NULL, \"ClosingCash\" numeric(12,2), \"ExpectedCash\" numeric(12,2), \"OpenedAt\" timestamptz NOT NULL, \"ClosedAt\" timestamptz, \"Status\" varchar(16) NOT NULL);");
  m.Sql("CREATE UNIQUE INDEX \"IX_cash_shifts_one_open_per_register\" ON cash_shifts(\"RegisterId\") WHERE \"Status\"='open';");
  m.Sql("CREATE TABLE sales (\"Id\" uuid PRIMARY KEY, \"ShiftId\" uuid NOT NULL REFERENCES cash_shifts(\"Id\") ON DELETE RESTRICT, \"ReceiptNumber\" varchar(40) NOT NULL UNIQUE, \"Subtotal\" numeric(12,2) NOT NULL, \"TaxTotal\" numeric(12,2) NOT NULL, \"Total\" numeric(12,2) NOT NULL, \"PaymentMethod\" varchar(20) NOT NULL, \"AmountTendered\" numeric(12,2) NOT NULL, \"ChangeDue\" numeric(12,2) NOT NULL, \"Status\" varchar(16) NOT NULL, \"CreatedAt\" timestamptz NOT NULL);");
  m.Sql("CREATE TABLE sale_lines (\"Id\" uuid PRIMARY KEY, \"SaleId\" uuid NOT NULL REFERENCES sales(\"Id\") ON DELETE CASCADE, \"ProductId\" uuid NOT NULL, \"ProductName\" varchar(180) NOT NULL, \"Sku\" varchar(64) NOT NULL, \"Quantity\" numeric(12,3) NOT NULL, \"UnitPrice\" numeric(12,2) NOT NULL, \"TaxRate\" numeric(5,2) NOT NULL, \"LineTotal\" numeric(12,2) NOT NULL);");
 }
 protected override void Down(MigrationBuilder m) { m.Sql("DROP TABLE IF EXISTS sale_lines; DROP TABLE IF EXISTS sales; DROP TABLE IF EXISTS cash_shifts; DROP TABLE IF EXISTS registers; DROP TABLE IF EXISTS stores; DROP TABLE IF EXISTS staff_users;"); }
}