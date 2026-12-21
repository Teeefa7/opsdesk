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
        var clock = today ?? DateTime.UtcNow;
        var now = clock.Date;

        var categories = new[] { "Laptops", "Monitors", "Accessories", "Networking", "Storage", "Printers" }
            .Select(n => new Category { Name = n }).ToList();
        db.Categories.AddRange(categories);

        var singular = new Dictionary<string, string>
        {
            ["Laptops"] = "Laptop", ["Monitors"] = "Monitor", ["Accessories"] = "Accessory",
            ["Networking"] = "Router", ["Storage"] = "SSD", ["Printers"] = "Printer",
        };
        string[] adjectives = { "Pro", "Air", "Max", "Lite", "Plus", "Ultra", "Core", "Edge" };
        var products = new List<Product>();
        for (int i = 1; i <= 120; i++)
        {
            var cat = categories[(i - 1) % categories.Count];
            products.Add(new Product
            {
                Sku = $"SKU-{1000 + i}",
                Name = $"{singular[cat.Name]} {adjectives[rnd.Next(adjectives.Length)]} {rnd.Next(100, 999)}",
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
            if (date > clock) date = date.AddDays(-1); // no orders later than "now" today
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

        // A believable two weeks of audit history, in the same shape the API writes.
        string[] staff = { "admin@opsdesk.demo", "manager@opsdesk.demo" };
        string[] flow = { "Pending", "Processing", "Shipped", "Delivered" };
        string[] formats = { "xlsx", "pdf", "zip" };
        // Recent orders that have moved on from Pending, so each log line matches the order's current status.
        var recent = orders.Where(o => (now - o.OrderDate.Date).TotalDays < 10 && o.Status is OrderStatus.Processing or OrderStatus.Shipped).ToList();
        for (int i = 0; i < 40; i++)
        {
            var who = staff[rnd.Next(staff.Length)];
            var entry = new AuditEntry { Timestamp = now.AddMinutes(-rnd.Next(30, 60 * 24 * 14)), UserName = who };
            switch (rnd.Next(5))
            {
                case 0:
                    entry.Action = "Login"; entry.EntityType = "User"; entry.EntityId = who;
                    break;
                case 1:
                case 2:
                    var order = recent[rnd.Next(recent.Count)];
                    var step = Array.IndexOf(flow, order.Status.ToString());
                    entry.Action = "Update"; entry.EntityType = "Order"; entry.EntityId = order.OrderNumber;
                    entry.Details = $"Status {flow[step - 1]} -> {flow[step]}";
                    break;
                case 3:
                    var p = products[rnd.Next(products.Count)];
                    var added = rnd.Next(20, 120);
                    entry.Action = "Update"; entry.EntityType = "Product"; entry.EntityId = p.Sku;
                    entry.Details = $"Price {p.UnitPrice} -> {p.UnitPrice}, stock {p.StockQuantity} -> {p.StockQuantity + added}";
                    break;
                default:
                    entry.Action = "Export"; entry.EntityType = "Report"; entry.EntityId = "sales-by-category";
                    entry.Details = formats[rnd.Next(formats.Length)];
                    break;
            }
            db.AuditEntries.Add(entry);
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
