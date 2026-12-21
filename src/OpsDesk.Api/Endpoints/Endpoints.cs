using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OpsDesk.Api.Services;
using OpsDesk.Domain.Entities;
using OpsDesk.Infrastructure.Data;
using OpsDesk.Infrastructure.Reports;

namespace OpsDesk.Api.Endpoints;

public record LoginRequest(string Email, string Password);
public record LoginResponse(string Token, string Email, string FullName, IList<string> Roles);
public record UpdateStatusRequest(OrderStatus Status);
public record UpdateProductRequest(decimal UnitPrice, int StockQuantity, int ReorderLevel, bool IsActive);
public record UpdateRoleRequest(string Role);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/api/auth/login", async (LoginRequest req, UserManager<AppUser> users, TokenService tokens, AuditService audit, AppDbContext db) =>
        {
            var user = await users.FindByEmailAsync(req.Email);
            if (user is null || !await users.CheckPasswordAsync(user, req.Password)) return Results.Unauthorized();
            var roles = await users.GetRolesAsync(user);
            db.AuditEntries.Add(new AuditEntry { Timestamp = DateTime.UtcNow, UserName = user.Email!, Action = "Login", EntityType = "User", EntityId = user.Email! });
            await db.SaveChangesAsync();
            return Results.Ok(new LoginResponse(tokens.Create(user, roles), user.Email!, user.FullName, roles));
        }).WithTags("Auth").AllowAnonymous();
    }
}

public static class DashboardEndpoints
{
    public static void MapDashboardEndpoints(this WebApplication app)
    {
        app.MapGet("/api/dashboard/summary", async (AppDbContext db) =>
        {
            var today = DateTime.UtcNow.Date;
            var last30 = today.AddDays(-30);
            var prev30 = today.AddDays(-60);
            var monthStart = new DateTime(today.Year, today.Month, 1).AddMonths(-11);

            var valid = db.Orders.Where(o => o.Status != OrderStatus.Cancelled);
            var revenue30 = await valid.Where(o => o.OrderDate >= last30).SumAsync(o => (double)o.Total);
            var revenuePrev30 = await valid.Where(o => o.OrderDate >= prev30 && o.OrderDate < last30).SumAsync(o => (double)o.Total);
            var orders30 = await valid.CountAsync(o => o.OrderDate >= last30);
            var openOrders = await db.Orders.CountAsync(o => o.Status == OrderStatus.Pending || o.Status == OrderStatus.Processing);
            var lowStock = await db.Products.CountAsync(p => p.IsActive && p.StockQuantity <= p.ReorderLevel);

            var monthly = await valid.Where(o => o.OrderDate >= monthStart)
                .GroupBy(o => new { o.OrderDate.Year, o.OrderDate.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Revenue = g.Sum(o => (double)o.Total), Orders = g.Count() })
                .ToListAsync();
            var months = Enumerable.Range(0, 12).Select(i => monthStart.AddMonths(i)).Select(m =>
            {
                var row = monthly.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month);
                return new { Label = m.ToString("MMM yy"), Revenue = Math.Round(row?.Revenue ?? 0, 2), Orders = row?.Orders ?? 0 };
            });

            var byStatus = await db.Orders.Where(o => o.OrderDate >= last30)
                .GroupBy(o => o.Status).Select(g => new { Status = g.Key.ToString(), Count = g.Count() }).ToListAsync();

            var topProducts = await db.OrderLines
                .Where(l => l.Order!.OrderDate >= last30 && l.Order.Status != OrderStatus.Cancelled)
                .GroupBy(l => new { l.ProductId, l.Product!.Name })
                .Select(g => new { g.Key.Name, Units = g.Sum(x => x.Quantity), Revenue = g.Sum(x => (double)x.UnitPrice * x.Quantity) })
                .OrderByDescending(x => x.Revenue).Take(5).ToListAsync();

            return Results.Ok(new
            {
                Revenue30 = Math.Round(revenue30, 2),
                RevenueChangePct = revenuePrev30 == 0 ? 0 : Math.Round((revenue30 - revenuePrev30) / revenuePrev30 * 100, 1),
                Orders30 = orders30,
                AvgOrderValue = orders30 == 0 ? 0 : Math.Round(revenue30 / orders30, 2),
                OpenOrders = openOrders,
                LowStock = lowStock,
                Months = months,
                ByStatus = byStatus,
                TopProducts = topProducts,
            });
        }).WithTags("Dashboard").RequireAuthorization();
    }
}

public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/api/orders").WithTags("Orders").RequireAuthorization();

        g.MapGet("/", async (AppDbContext db, int? page, int? pageSize, string? search, OrderStatus? status,
            DateTime? from, DateTime? to, string? sort, string? dir) =>
        {
            var (p, size) = Paging.Normalize(page, pageSize);
            var q = db.Orders.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(o => o.OrderNumber.Contains(search) || o.Customer!.Name.Contains(search));
            if (status is not null) q = q.Where(o => o.Status == status);
            if (from is not null) q = q.Where(o => o.OrderDate >= from);
            if (to is not null) q = q.Where(o => o.OrderDate < to.Value.AddDays(1));
            var desc = !string.Equals(dir, "asc", StringComparison.OrdinalIgnoreCase);
            q = (sort?.ToLowerInvariant()) switch
            {
                "total" => desc ? q.OrderByDescending(o => (double)o.Total) : q.OrderBy(o => (double)o.Total),
                "customer" => desc ? q.OrderByDescending(o => o.Customer!.Name) : q.OrderBy(o => o.Customer!.Name),
                "status" => desc ? q.OrderByDescending(o => o.Status) : q.OrderBy(o => o.Status),
                _ => desc ? q.OrderByDescending(o => o.OrderDate) : q.OrderBy(o => o.OrderDate),
            };
            var total = await q.CountAsync();
            var items = await q.Skip((p - 1) * size).Take(size).Select(o => new
            {
                o.Id, o.OrderNumber, o.OrderDate, Status = o.Status.ToString(), o.Total,
                Customer = o.Customer!.Name, o.Customer.Country, Lines = o.Lines.Count,
            }).ToListAsync();
            return Results.Ok(new PagedResult<object>(items, p, size, total));
        });

        g.MapGet("/{id:int}", async (int id, AppDbContext db) =>
            await db.Orders.AsNoTracking().Where(o => o.Id == id).Select(o => new
            {
                o.Id, o.OrderNumber, o.OrderDate, Status = o.Status.ToString(), o.Total,
                Customer = new { o.Customer!.Name, o.Customer.Email, o.Customer.City, o.Customer.Country },
                Lines = o.Lines.Select(l => new { l.Product!.Sku, l.Product.Name, l.Quantity, l.UnitPrice }),
            }).FirstOrDefaultAsync() is { } order ? Results.Ok(order) : Results.NotFound());

        g.MapPut("/{id:int}/status", async (int id, UpdateStatusRequest req, AppDbContext db, AuditService audit) =>
        {
            var order = await db.Orders.FindAsync(id);
            if (order is null) return Results.NotFound();
            var old = order.Status;
            order.Status = req.Status;
            audit.Record("Update", "Order", order.OrderNumber, $"Status {old} -> {req.Status}");
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("CanEdit");
    }
}

public static class ProductEndpoints
{
    public static void MapProductEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/api/products").WithTags("Products").RequireAuthorization();

        g.MapGet("/", async (AppDbContext db, int? page, int? pageSize, string? search, int? categoryId, bool? lowStock) =>
        {
            var (p, size) = Paging.Normalize(page, pageSize);
            var q = db.Products.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => x.Name.Contains(search) || x.Sku.Contains(search));
            if (categoryId is not null) q = q.Where(x => x.CategoryId == categoryId);
            if (lowStock == true) q = q.Where(x => x.StockQuantity <= x.ReorderLevel);
            var total = await q.CountAsync();
            var items = await q.OrderBy(x => x.Sku).Skip((p - 1) * size).Take(size).Select(x => new
            {
                x.Id, x.Sku, x.Name, Category = x.Category!.Name, x.UnitPrice, x.StockQuantity, x.ReorderLevel, x.IsActive,
                LowStock = x.StockQuantity <= x.ReorderLevel,
            }).ToListAsync();
            return Results.Ok(new PagedResult<object>(items, p, size, total));
        });

        g.MapGet("/categories", async (AppDbContext db) =>
            await db.Categories.OrderBy(c => c.Name).Select(c => new { c.Id, c.Name }).ToListAsync());

        g.MapPut("/{id:int}", async (int id, UpdateProductRequest req, AppDbContext db, AuditService audit) =>
        {
            if (req.UnitPrice <= 0 || req.StockQuantity < 0 || req.ReorderLevel < 0)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["product"] = ["Price must be positive and quantities cannot be negative."] });
            var prod = await db.Products.FindAsync(id);
            if (prod is null) return Results.NotFound();
            audit.Record("Update", "Product", prod.Sku, $"Price {prod.UnitPrice} -> {req.UnitPrice}, stock {prod.StockQuantity} -> {req.StockQuantity}");
            prod.UnitPrice = req.UnitPrice; prod.StockQuantity = req.StockQuantity; prod.ReorderLevel = req.ReorderLevel; prod.IsActive = req.IsActive;
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("CanEdit");
    }
}

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/api/admin").WithTags("Admin").RequireAuthorization("AdminOnly");

        g.MapGet("/users", async (UserManager<AppUser> users) =>
        {
            var list = await users.Users.OrderBy(u => u.Email).ToListAsync();
            var result = new List<object>();
            foreach (var u in list)
                result.Add(new { u.Id, u.Email, u.FullName, Roles = await users.GetRolesAsync(u) });
            return Results.Ok(result);
        });

        g.MapPut("/users/{id}/role", async (string id, UpdateRoleRequest req, UserManager<AppUser> users, AuditService audit, AppDbContext db) =>
        {
            if (!Roles.All.Contains(req.Role)) return Results.BadRequest("Unknown role");
            var user = await users.FindByIdAsync(id);
            if (user is null) return Results.NotFound();
            var current = await users.GetRolesAsync(user);
            await users.RemoveFromRolesAsync(user, current);
            await users.AddToRoleAsync(user, req.Role);
            audit.Record("Update", "User", user.Email!, $"Role {string.Join(",", current)} -> {req.Role}");
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        g.MapGet("/audit", async (AppDbContext db, int? page, int? pageSize) =>
        {
            var (p, size) = Paging.Normalize(page, pageSize);
            var total = await db.AuditEntries.CountAsync();
            var items = await db.AuditEntries.AsNoTracking().OrderByDescending(a => a.Timestamp)
                .Skip((p - 1) * size).Take(size).ToListAsync();
            return Results.Ok(new PagedResult<AuditEntry>(items, p, size, total));
        });
    }
}

public static class ReportEndpoints
{
    public static void MapReportEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/api/reports").WithTags("Reports").RequireAuthorization("CanEdit");

        static (DateTime From, DateTime To) Range(DateTime? from, DateTime? to)
        {
            var t = (to ?? DateTime.UtcNow.Date).Date.AddDays(1);
            var f = (from ?? t.AddDays(-91)).Date;
            return (f, t);
        }

        g.MapGet("/sales-by-category", async (ReportService reports, DateTime? from, DateTime? to) =>
        {
            var (f, t) = Range(from, to);
            return Results.Ok(await reports.SalesByCategoryAsync(f, t));
        });

        g.MapGet("/sales-by-category/{format}", async (string format, ReportService reports, AuditService audit, AppDbContext db, DateTime? from, DateTime? to) =>
        {
            var (f, t) = Range(from, to);
            ReportFile? file = format.ToLowerInvariant() switch
            {
                "xlsx" => await reports.ExcelAsync(f, t),
                "pdf" => await reports.PdfAsync(f, t),
                "zip" => await reports.ZipAsync(f, t),
                _ => null,
            };
            if (file is null) return Results.BadRequest("Format must be xlsx, pdf or zip");
            audit.Record("Export", "Report", "sales-by-category", format);
            await db.SaveChangesAsync();
            return Results.File(file.Content, file.ContentType, file.FileName);
        });
    }
}
