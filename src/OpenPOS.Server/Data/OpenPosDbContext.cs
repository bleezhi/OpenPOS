using Microsoft.EntityFrameworkCore;
using OpenPOS.Server.Models;

namespace OpenPOS.Server.Data;

public sealed class OpenPosDbContext(DbContextOptions<OpenPosDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StaffUser> StaffUsers => Set<StaffUser>();
    public DbSet<Store> Stores => Set<Store>();
    public DbSet<RegisterDevice> Registers => Set<RegisterDevice>();
    public DbSet<CashShift> Shifts => Set<CashShift>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleLine> SaleLines => Set<SaleLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(e => { e.ToTable("categories"); e.HasKey(x => x.Id); e.Property(x => x.Name).HasMaxLength(120).IsRequired(); e.Property(x => x.Description).HasMaxLength(500); e.HasIndex(x => x.Name).IsUnique(); e.Property(x => x.CreatedAt).HasDefaultValueSql("now()"); });
        modelBuilder.Entity<Product>(e => { e.ToTable("products"); e.HasKey(x => x.Id); e.Property(x => x.Sku).HasMaxLength(64).IsRequired(); e.Property(x => x.Name).HasMaxLength(180).IsRequired(); e.Property(x => x.Description).HasMaxLength(1000); e.Property(x => x.Barcode).HasMaxLength(64); e.Property(x => x.UnitPrice).HasPrecision(12,2); e.Property(x => x.TaxRate).HasPrecision(5,2); e.Property(x => x.CreatedAt).HasDefaultValueSql("now()"); e.HasIndex(x => x.Sku).IsUnique(); e.HasIndex(x => x.Barcode).IsUnique().HasFilter("\"barcode\" IS NOT NULL"); e.HasIndex(x => x.Name); e.HasOne(x => x.Category).WithMany(x => x.Products).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.SetNull); });
        modelBuilder.Entity<StaffUser>(e => { e.ToTable("staff_users"); e.HasKey(x => x.Id); e.Property(x => x.Username).HasMaxLength(80).IsRequired(); e.Property(x => x.PasswordHash).HasMaxLength(256).IsRequired(); e.Property(x => x.Role).HasMaxLength(20).IsRequired(); e.HasIndex(x => x.Username).IsUnique(); });
        modelBuilder.Entity<Store>(e => { e.ToTable("stores"); e.HasKey(x => x.Id); e.Property(x => x.Code).HasMaxLength(32).IsRequired(); e.Property(x => x.Name).HasMaxLength(160).IsRequired(); e.Property(x => x.Address).HasMaxLength(300); e.HasIndex(x => x.Code).IsUnique(); });
        modelBuilder.Entity<RegisterDevice>(e => { e.ToTable("registers"); e.HasKey(x => x.Id); e.Property(x => x.Code).HasMaxLength(32).IsRequired(); e.Property(x => x.Name).HasMaxLength(100).IsRequired(); e.Property(x => x.DeviceType).HasMaxLength(24).IsRequired(); e.Property(x => x.RegistrationTokenHash).HasMaxLength(64).IsRequired(); e.HasIndex(x => new { x.StoreId, x.Code }).IsUnique(); e.HasOne(x => x.Store).WithMany().HasForeignKey(x => x.StoreId).OnDelete(DeleteBehavior.Restrict); });
        modelBuilder.Entity<CashShift>(e => { e.ToTable("cash_shifts"); e.HasKey(x => x.Id); e.Property(x => x.OpeningFloat).HasPrecision(12,2); e.Property(x => x.ClosingCash).HasPrecision(12,2); e.Property(x => x.ExpectedCash).HasPrecision(12,2); e.Property(x => x.Status).HasMaxLength(16); e.HasOne(x => x.Register).WithMany().HasForeignKey(x => x.RegisterId).OnDelete(DeleteBehavior.Restrict); e.HasOne(x => x.Cashier).WithMany().HasForeignKey(x => x.CashierId).OnDelete(DeleteBehavior.Restrict); });
        modelBuilder.Entity<Sale>(e => { e.ToTable("sales"); e.HasKey(x => x.Id); e.Property(x => x.ReceiptNumber).HasMaxLength(40).IsRequired(); e.HasIndex(x => x.ReceiptNumber).IsUnique(); e.Property(x => x.Subtotal).HasPrecision(12,2); e.Property(x => x.TaxTotal).HasPrecision(12,2); e.Property(x => x.Total).HasPrecision(12,2); e.Property(x => x.AmountTendered).HasPrecision(12,2); e.Property(x => x.ChangeDue).HasPrecision(12,2); e.HasOne(x => x.Shift).WithMany().HasForeignKey(x => x.ShiftId).OnDelete(DeleteBehavior.Restrict); e.HasMany(x => x.Lines).WithOne(x => x.Sale).HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Cascade); });
        modelBuilder.Entity<SaleLine>(e => { e.ToTable("sale_lines"); e.HasKey(x => x.Id); e.Property(x => x.ProductName).HasMaxLength(180); e.Property(x => x.Sku).HasMaxLength(64); e.Property(x => x.Quantity).HasPrecision(12,3); e.Property(x => x.UnitPrice).HasPrecision(12,2); e.Property(x => x.TaxRate).HasPrecision(5,2); e.Property(x => x.LineTotal).HasPrecision(12,2); });
    }
}