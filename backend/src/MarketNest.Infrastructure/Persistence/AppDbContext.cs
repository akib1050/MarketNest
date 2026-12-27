using MarketNest.Application;
using MarketNest.Domain;
using MarketNest.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketNest.Infrastructure.Persistence;

/// <summary>
/// The SQL Server model, used for local development and tests. <see cref="PostgresAppDbContext"/> adapts it
/// for PostgreSQL in production; each keeps its own migrations.
/// </summary>
public class AppDbContext : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected AppDbContext(DbContextOptions options) : base(options) { }

    /// <summary>SQL for the non-negative stock check, in the provider's identifier quoting.</summary>
    protected virtual string StockCheckSql => "[Stock] >= 0";

    /// <summary>Maps the optimistic-concurrency token on product variants.</summary>
    protected virtual void ConfigureVariantConcurrency(EntityTypeBuilder<ProductVariant> variant) =>
        variant.Property(x => x.RowVersion).IsRowVersion();

    public DbSet<SellerProfile> Sellers => Set<SellerProfile>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<SellerOrder> SellerOrders => Set<SellerOrder>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<SellerProfile>(e =>
        {
            e.Property(x => x.StoreName).HasMaxLength(80);
            e.Property(x => x.Slug).HasMaxLength(100);
            e.Property(x => x.CommissionRate).HasPrecision(5, 4);
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId);
        });

        b.Entity<Category>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Slug).HasMaxLength(120);
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasOne(x => x.Parent).WithMany(x => x.Children).HasForeignKey(x => x.ParentId);
        });

        b.Entity<Product>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Slug).HasMaxLength(220);
            e.Property(x => x.Brand).HasMaxLength(100);
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => new { x.Status, x.CreatedAt });
            e.HasOne(x => x.Seller).WithMany().HasForeignKey(x => x.SellerId);
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
            e.HasMany(x => x.Variants).WithOne(x => x.Product).HasForeignKey(x => x.ProductId);
            e.HasMany(x => x.Images).WithOne().HasForeignKey(x => x.ProductId);
        });

        b.Entity<ProductVariant>(e =>
        {
            e.Property(x => x.Sku).HasMaxLength(64);
            e.Property(x => x.Name).HasMaxLength(100);
            ConfigureVariantConcurrency(e);
            e.ToTable(t => t.HasCheckConstraint("CK_ProductVariants_Stock", StockCheckSql));
        });

        b.Entity<ProductImage>().Property(x => x.Url).HasMaxLength(1000);

        b.Entity<Cart>(e =>
        {
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId);
            e.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.CartId);
        });

        b.Entity<CartItem>(e =>
        {
            e.HasIndex(x => new { x.CartId, x.VariantId }).IsUnique();
            e.HasOne(x => x.Variant).WithMany().HasForeignKey(x => x.VariantId);
        });

        b.Entity<Order>(e =>
        {
            e.Property(x => x.OrderNumber).HasMaxLength(32);
            e.Property(x => x.PaymentReference).HasMaxLength(200);
            e.HasIndex(x => x.OrderNumber).IsUnique();
            e.HasIndex(x => new { x.CustomerId, x.CreatedAt });
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.CustomerId);
            e.HasMany(x => x.SellerOrders).WithOne(x => x.Order).HasForeignKey(x => x.OrderId);
            e.OwnsOne(x => x.ShippingAddress, a =>
            {
                a.Property(x => x.FullName).HasMaxLength(100);
                a.Property(x => x.Line1).HasMaxLength(200);
                a.Property(x => x.Line2).HasMaxLength(200);
                a.Property(x => x.City).HasMaxLength(100);
                a.Property(x => x.PostalCode).HasMaxLength(20);
                a.Property(x => x.Country).HasMaxLength(100);
                a.Property(x => x.Phone).HasMaxLength(30);
            });
            e.Navigation(x => x.ShippingAddress).IsRequired();
        });

        b.Entity<SellerOrder>(e =>
        {
            e.Property(x => x.TrackingNumber).HasMaxLength(100);
            e.HasIndex(x => new { x.SellerId, x.CreatedAt });
            e.HasOne(x => x.Seller).WithMany().HasForeignKey(x => x.SellerId);
            e.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.SellerOrderId);
        });

        b.Entity<OrderItem>(e =>
        {
            e.Property(x => x.ProductName).HasMaxLength(200);
            e.Property(x => x.VariantName).HasMaxLength(100);
            e.Property(x => x.Sku).HasMaxLength(64);
            e.Property(x => x.ImageUrl).HasMaxLength(1000);
            e.Ignore(x => x.LineTotal);
            e.HasOne(x => x.Variant).WithMany().HasForeignKey(x => x.VariantId);
        });

        b.Entity<RefreshToken>(e =>
        {
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        // Ids are assigned in code, so EF must treat a new object reached through a navigation as an insert.
        // Deletes never cascade across aggregates: only a parent's own children go with it.
        var ownedChildren = new HashSet<(Type Child, Type Parent)>
        {
            (typeof(ProductVariant), typeof(Product)),
            (typeof(ProductImage), typeof(Product)),
            (typeof(CartItem), typeof(Cart)),
            (typeof(SellerOrder), typeof(Order)),
            (typeof(OrderItem), typeof(SellerOrder)),
        };
        foreach (var entityType in b.Model.GetEntityTypes().Where(t => typeof(Entity).IsAssignableFrom(t.ClrType)))
        {
            b.Entity(entityType.ClrType).Property(nameof(Entity.Id)).ValueGeneratedNever();
            foreach (var fk in entityType.GetForeignKeys().Where(fk => !fk.IsOwnership))
            {
                fk.DeleteBehavior = ownedChildren.Contains((entityType.ClrType, fk.PrincipalEntityType.ClrType))
                    ? DeleteBehavior.Cascade
                    : DeleteBehavior.Restrict;
            }
        }
    }
}
