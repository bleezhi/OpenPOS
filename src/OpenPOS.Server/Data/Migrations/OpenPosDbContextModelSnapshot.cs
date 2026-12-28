using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using OpenPOS.Server.Data;

namespace OpenPOS.Server.Data.Migrations;

[DbContext(typeof(OpenPosDbContext))]
public sealed class OpenPosDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "10.0.0");
        modelBuilder.Entity("OpenPOS.Server.Models.Category", entity =>
        {
            entity.Property<Guid>("Id").HasColumnType("uuid");
            entity.Property<DateTimeOffset>("CreatedAt").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
            entity.Property<string>("Description").HasMaxLength(500).HasColumnType("character varying(500)");
            entity.Property<string>("Name").IsRequired().HasMaxLength(120).HasColumnType("character varying(120)");
            entity.HasKey("Id");
            entity.HasIndex("Name").IsUnique();
            entity.ToTable("categories");
        });
        modelBuilder.Entity("OpenPOS.Server.Models.Product", entity =>
        {
            entity.Property<Guid>("Id").HasColumnType("uuid");
            entity.Property<string>("Barcode").HasMaxLength(64).HasColumnType("character varying(64)");
            entity.Property<Guid?>("CategoryId").HasColumnType("uuid");
            entity.Property<DateTimeOffset>("CreatedAt").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
            entity.Property<string>("Description").HasMaxLength(1000).HasColumnType("character varying(1000)");
            entity.Property<bool>("IsActive").HasColumnType("boolean");
            entity.Property<string>("Name").IsRequired().HasMaxLength(180).HasColumnType("character varying(180)");
            entity.Property<string>("Sku").IsRequired().HasMaxLength(64).HasColumnType("character varying(64)");
            entity.Property<decimal>("TaxRate").HasPrecision(5, 2).HasColumnType("numeric(5,2)");
            entity.Property<decimal>("UnitPrice").HasPrecision(12, 2).HasColumnType("numeric(12,2)");
            entity.Property<DateTimeOffset>("UpdatedAt").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
            entity.HasKey("Id");
            entity.HasIndex("Barcode").IsUnique().HasFilter("\"Barcode\" IS NOT NULL");
            entity.HasIndex("CategoryId");
            entity.HasIndex("Name");
            entity.HasIndex("Sku").IsUnique();
            entity.ToTable("products");
        });
        modelBuilder.Entity("OpenPOS.Server.Models.Product", entity =>
        {
            entity.HasOne("OpenPOS.Server.Models.Category", "Category")
                .WithMany("Products")
                .HasForeignKey("CategoryId")
                .OnDelete(DeleteBehavior.SetNull);
            entity.Navigation("Category");
        });
        modelBuilder.Entity("OpenPOS.Server.Models.Category", entity =>
        {
            entity.Navigation("Products");
        });
    }
}
