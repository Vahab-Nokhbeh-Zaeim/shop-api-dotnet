using Microsoft.EntityFrameworkCore;

namespace ShopApi.Data;

public sealed class ProductRecord
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
}

public sealed class OrderRecord
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public List<OrderLineRecord> Lines { get; set; } = [];
}

public sealed class OrderLineRecord
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public OrderRecord? Order { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public sealed class ShopDbContext(DbContextOptions<ShopDbContext> options) : DbContext(options)
{
    public DbSet<ProductRecord> Products => Set<ProductRecord>();
    public DbSet<OrderRecord> Orders => Set<OrderRecord>();
    public DbSet<OrderLineRecord> OrderLines => Set<OrderLineRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductRecord>(entity =>
        {
            entity.ToTable("products");
            entity.HasKey(product => product.Id);
            entity.Property(product => product.Name).HasMaxLength(160).IsRequired();
            entity.Property(product => product.Category).HasMaxLength(100).IsRequired();
            entity.Property(product => product.Price).IsRequired();
            entity.Property(product => product.Stock).IsRequired();
            entity.HasIndex(product => product.Category);
        });

        modelBuilder.Entity<OrderRecord>(entity =>
        {
            entity.ToTable("orders");
            entity.HasKey(order => order.Id);
            entity.Property(order => order.CustomerName).HasMaxLength(160).IsRequired();
            entity.Property(order => order.CreatedAt).IsRequired();
            entity.HasMany(order => order.Lines)
                .WithOne(line => line.Order)
                .HasForeignKey(line => line.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderLineRecord>(entity =>
        {
            entity.ToTable("order_lines");
            entity.HasKey(line => line.Id);
            entity.Property(line => line.ProductName).HasMaxLength(160).IsRequired();
            entity.Property(line => line.Quantity).IsRequired();
            entity.Property(line => line.UnitPrice).IsRequired();
        });
    }
}
