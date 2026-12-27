using MarketNest.Domain;
using MarketNest.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MarketNest.Infrastructure.Persistence;

/// <summary>Creates the roles every environment needs, and optionally demo accounts and a small catalogue.</summary>
public class DbSeeder(AppDbContext db, UserManager<AppUser> users, RoleManager<IdentityRole<Guid>> roles)
{
    public const string DemoPassword = "Passw0rd!";

    public async Task SeedRolesAsync()
    {
        foreach (var role in new[] { Roles.Customer, Roles.Seller, Roles.Admin })
        {
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole<Guid>(role) { Id = Guid.NewGuid() });
        }
    }

    public async Task SeedDemoDataAsync()
    {
        if (await db.Categories.AnyAsync()) return;

        await CreateUserAsync("admin@marketnest.dev", "Ada Admin", Roles.Customer, Roles.Admin);
        await CreateUserAsync("customer@marketnest.dev", "Casey Customer", Roles.Customer);
        var techUser = await CreateUserAsync("seller@marketnest.dev", "Sam Seller", Roles.Customer, Roles.Seller);
        var threadUser = await CreateUserAsync("seller2@marketnest.dev", "Uma Thread", Roles.Customer, Roles.Seller);

        var tech = NewSeller(techUser, "TechHaven", "Phones, laptops and audio gear.");
        var thread = NewSeller(threadUser, "Urban Thread", "Everyday clothing and home goods.");
        db.Sellers.AddRange(tech, thread);

        var electronics = NewCategory("Electronics");
        var phones = NewCategory("Phones", electronics);
        var laptops = NewCategory("Laptops", electronics);
        var audio = NewCategory("Audio", electronics);
        var fashion = NewCategory("Fashion");
        var men = NewCategory("Men", fashion);
        var women = NewCategory("Women", fashion);
        var home = NewCategory("Home & Kitchen");
        var sports = NewCategory("Sports & Outdoors");
        db.Categories.AddRange(electronics, phones, laptops, audio, fashion, men, women, home, sports);

        db.Products.AddRange(
            NewProduct(tech, phones, "Aurora X5 Smartphone", "Aurora",
                "6.5-inch OLED display, 50 MP camera and all-day battery.",
                ("128 GB / Midnight", 599m, 25), ("256 GB / Midnight", 699m, 12), ("256 GB / Glacier", 699m, 4)),
            NewProduct(tech, phones, "Pebble Mini Phone", "Pebble",
                "A compact phone that fits in one hand, with two-day battery life.",
                ("64 GB / Graphite", 299m, 40)),
            NewProduct(tech, laptops, "Nimbus Air 14 Laptop", "Nimbus",
                "1.2 kg ultrabook with a 14-inch 2.8K screen and 18-hour battery.",
                ("16 GB / 512 GB", 1199m, 8), ("32 GB / 1 TB", 1599m, 3)),
            NewProduct(tech, laptops, "ForgeBook Pro 16", "Forge",
                "Workstation laptop for developers and creators.",
                ("32 GB / 1 TB", 2199m, 5)),
            NewProduct(tech, audio, "EchoBuds Wireless Earbuds", "Echo",
                "Active noise cancelling earbuds with a 30-hour charging case.",
                ("Black", 129m, 60), ("White", 129m, 35)),
            NewProduct(tech, audio, "StudioOne Over-Ear Headphones", "Echo",
                "Reference-grade wired headphones with replaceable ear pads.",
                ("Standard", 249m, 0)),
            NewProduct(thread, men, "Classic Oxford Shirt", "Urban Thread",
                "Mid-weight cotton oxford with a button-down collar.",
                ("M / White", 49m, 30), ("L / White", 49m, 22), ("M / Blue", 49m, 18)),
            NewProduct(thread, men, "Selvedge Denim Jeans", "Urban Thread",
                "Straight-fit raw selvedge denim that ages with you.",
                ("32 / Indigo", 119m, 14), ("34 / Indigo", 119m, 9)),
            NewProduct(thread, women, "Merino Crew Sweater", "Urban Thread",
                "Soft, breathable extra-fine merino wool.",
                ("S / Oat", 89m, 16), ("M / Oat", 89m, 11), ("M / Forest", 89m, 2)),
            NewProduct(thread, women, "Everyday Tote Bag", "Urban Thread",
                "Full-grain leather tote with a zip pocket and laptop sleeve.",
                ("Tan", 159m, 7)),
            NewProduct(thread, home, "Stoneware Dinner Set", "Hearth",
                "16-piece hand-glazed stoneware set for four.",
                ("Sand", 139m, 10), ("Charcoal", 139m, 6)),
            NewProduct(thread, home, "Pour-Over Coffee Kit", "Hearth",
                "Glass dripper, carafe, filters and a gooseneck kettle.",
                ("Standard", 79m, 20)),
            NewProduct(thread, sports, "Trailhead 30L Backpack", "Northpath",
                "Weatherproof daypack with a ventilated back panel.",
                ("Slate", 99m, 15), ("Moss", 99m, 15)),
            NewProduct(tech, sports, "Pulse GPS Running Watch", "Pulse",
                "Dual-band GPS, heart rate and a two-week battery.",
                ("42 mm", 279m, 13)));

        await db.SaveChangesAsync();
    }

    private async Task<AppUser> CreateUserAsync(string email, string fullName, params string[] userRoles)
    {
        var user = new AppUser { Id = Guid.NewGuid(), UserName = email, Email = email, FullName = fullName, EmailConfirmed = true };
        var result = await users.CreateAsync(user, DemoPassword);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not seed {email}: {string.Join(" ", result.Errors.Select(e => e.Description))}");
        await users.AddToRolesAsync(user, userRoles);
        return user;
    }

    private static SellerProfile NewSeller(AppUser user, string storeName, string description) => new()
    {
        UserId = user.Id, StoreName = storeName, Slug = Slug.From(storeName), Description = description,
        Status = SellerStatus.Approved,
    };

    private static Category NewCategory(string name, Category? parent = null) =>
        new() { Name = name, Slug = Slug.From(name), ParentId = parent?.Id };

    private int _productIndex;

    private Product NewProduct(SellerProfile seller, Category category, string name, string brand, string description,
        params (string Name, decimal Price, int Stock)[] variants)
    {
        var slug = Slug.From(name);
        var product = new Product
        {
            SellerId = seller.Id, CategoryId = category.Id, Name = name, Slug = slug, Brand = brand,
            Description = description, Status = ProductStatus.Active,
            // Spread creation times so "newest" sorting is stable and meaningful.
            CreatedAt = DateTime.UtcNow.AddMinutes(-_productIndex++),
        };
        product.Variants = variants.Select((v, i) => new ProductVariant
        {
            ProductId = product.Id, Sku = $"{slug[..Math.Min(slug.Length, 12)].ToUpperInvariant()}-{i + 1}",
            Name = v.Name, Price = v.Price, Stock = v.Stock, CreatedAt = product.CreatedAt.AddSeconds(i),
        }).ToList();
        product.Images =
        [
            new ProductImage { ProductId = product.Id, Url = $"https://picsum.photos/seed/{slug}/800/800", SortOrder = 0 },
            new ProductImage { ProductId = product.Id, Url = $"https://picsum.photos/seed/{slug}-2/800/800", SortOrder = 1 },
        ];
        return product;
    }
}
