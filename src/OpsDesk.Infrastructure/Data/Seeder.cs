using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OpsDesk.Domain.Entities;

namespace OpsDesk.Infrastructure.Data;

/// <summary>Seeds deterministic fake data so screenshots and tests are reproducible.</summary>
public static class Seeder
{
    public const string DemoPassword = "Demo#2026";

    public static async Task SeedAsync(AppDbContext db, UserManager<AppUser> users, RoleManager<IdentityRole> roles, DateTime? today = null)
    {
        foreach (var r in Roles.All)
            if (!await roles.RoleExistsAsync(r)) await roles.CreateAsync(new IdentityRole(r));

        await EnsureUser(users, "admin@opsdesk.demo", "Mona Adel", Roles.Admin);
        await EnsureUser(users, "manager@opsdesk.demo", "Karim Samir", Roles.Manager);
        await EnsureUser(users, "viewer@opsdesk.demo", "Laila Fawzy", Roles.Viewer);

        if (await db.Products.AnyAsync()) return;

        var rnd = new Random(42);
        var now = (today ?? DateTime.UtcNow).Date;

        var categories = new[] { "Laptops", "Monitors", "Accessories", "Networking", "Storage", "Printers" }
            .Select(n => new Category { Name = n }).ToList();
        db.Categories.AddRange(categories);

        string[] adjectives = { "Pro", "Air", "Max", "Lite", "Plus", "Ultra", "Core", "Edge" };
        var products = new List<Product>();
        for (int i = 1; i <= 120; i++)
        {
            var cat = categories[(i - 1) % categories.Count];
            products.Add(new Product
            {
                Sku = $"SKU-{1000 + i}",
                Name = $"{cat.Name.TrimEnd('s')} {adjectives[rnd.Next(adjectives.Length)]} {rnd.Next(100, 999)}",
                Category = cat,
                UnitPrice = Math.Round((decimal)(rnd.NextDouble() * 900 + 15), 2),
                StockQuantity = rnd.Next(0, 400),
                ReorderLevel = rnd.Next(10, 60),
            });
        }
        db.Products.AddRange(products);

        string[] first = { "Nile", "Delta", "Atlas", "Cedar", "Falcon", "Oasis", "Pyramid", "Horizon", "Summit", "Harbor", "Lotus", "Crescent" };
        string[] second = { "Trading", "Systems", "Clinics", "Logistics", "Retail", "Labs", "Foods", "Pharma", "Studios", "Group" };
        (string City, string Country)[] places = { ("Cairo", "Egypt"), ("Alexandria", "Egypt"), ("Dubai", "UAE"), ("Riyadh", "Saudi Arabia"), ("Amman", "Jordan"), ("London", "UK"), ("Berlin", "Germany"), ("Austin", "USA") };
        var customers = new List<Customer>();
        for (int i = 0; i < 80; i++)
        {
            var p = places[rnd.Next(places.Length)];
            var name = $"{first[i % first.Length]} {second[(i / first.Length + i) % second.Length]}";
            customers.Add(new Customer
            {
                Name = name + (i >= 60 ? $" {i}" : ""),
                Email = $"orders{i}@{name.Replace(" ", "").ToLowerInvariant()}.example",
                City = p.City, Country = p.Country,
                CreatedAt = now.AddDays(-rnd.Next(30, 700)),
            });
        }
        db.Customers.AddRange(customers);
        await db.SaveChangesAsync();

        var orders = new List<Order>();
        for (int i = 1; i <= 2400; i++)
        {
            var date = now.AddDays(-rnd.Next(0, 365)).AddMinutes(rnd.Next(0, 1440));
            var ageDays = (now - date.Date).TotalDays;
            var status = ageDays switch
            {
                < 3 => rnd.Next(2) == 0 ? OrderStatus.Pending : OrderStatus.Processing,
                < 10 => rnd.Next(3) == 0 ? OrderStatus.Processing : OrderStatus.Shipped,
                _ => rnd.Next(18) == 0 ? OrderStatus.Cancelled : OrderStatus.Delivered,
            };
            var order = new Order
            {
                OrderNumber = $"SO-{date:yyMM}-{i:D5}",
                CustomerId = customers[rnd.Next(customers.Count)].Id,
                OrderDate = date,
                Status = status,
            };
            int lines = rnd.Next(1, 5);
            for (int l = 0; l < lines; l++)
            {
                var prod = products[rnd.Next(products.Count)];
                order.Lines.Add(new OrderLine { ProductId = prod.Id, Quantity = rnd.Next(1, 6), UnitPrice = prod.UnitPrice });
            }
            order.Total = order.Lines.Sum(x => x.Quantity * x.UnitPrice);
            orders.Add(order);
        }
        db.Orders.AddRange(orders);

        string[] actions = { "Login", "Update", "Create", "Export" };
        for (int i = 0; i < 40; i++)
        {
            db.AuditEntries.Add(new AuditEntry
            {
                Timestamp = now.AddHours(-rnd.Next(1, 24 * 14)),
                UserName = new[] { "admin@opsdesk.demo", "manager@opsdesk.demo" }[rnd.Next(2)],
                Action = actions[rnd.Next(actions.Length)],
                EntityType = new[] { "Order", "Product", "Report", "User" }[rnd.Next(4)],
                EntityId = rnd.Next(1, 2400).ToString(),
            });
        }
        await db.SaveChangesAsync();
    }

    private static async Task EnsureUser(UserManager<AppUser> users, string email, string name, string role)
    {
        if (await users.FindByEmailAsync(email) is not null) return;
        var u = new AppUser { UserName = email, Email = email, FullName = name, EmailConfirmed = true };
        var res = await users.CreateAsync(u, DemoPassword);
        if (!res.Succeeded) throw new InvalidOperationException(string.Join("; ", res.Errors.Select(e => e.Description)));
        await users.AddToRoleAsync(u, role);
    }
}
