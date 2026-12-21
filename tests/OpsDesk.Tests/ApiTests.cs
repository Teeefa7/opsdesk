using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace OpsDesk.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"opsdesk-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting("ConnectionStrings:Sqlite", $"Data Source={_db}");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { File.Delete(_db); } catch { /* best effort */ }
    }
}

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private record LoginResult(string Token, string Email, string FullName, string[] Roles);

    private async Task<HttpClient> ClientAs(string email)
    {
        var client = factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Demo#2026" });
        res.EnsureSuccessStatusCode();
        var login = await res.Content.ReadFromJsonAsync<LoginResult>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401()
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = "admin@opsdesk.demo", password = "wrong" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Anonymous_request_is_rejected()
    {
        var res = await factory.CreateClient().GetAsync("/api/orders");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Orders_are_paged_and_filtered()
    {
        var client = await ClientAs("viewer@opsdesk.demo");
        var page = await client.GetFromJsonAsync<Paged>("/api/orders?page=2&pageSize=10&status=Delivered");
        Assert.Equal(2, page!.Page);
        Assert.Equal(10, page.Items.Length);
        Assert.All(page.Items, o => Assert.Equal("Delivered", o.Status));
        Assert.True(page.TotalCount > 10);
    }

    [Fact]
    public async Task Viewer_cannot_change_order_status_but_manager_can()
    {
        var viewer = await ClientAs("viewer@opsdesk.demo");
        var denied = await viewer.PutAsJsonAsync("/api/orders/1/status", new { status = "Shipped" });
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        var manager = await ClientAs("manager@opsdesk.demo");
        var ok = await manager.PutAsJsonAsync("/api/orders/1/status", new { status = "Shipped" });
        Assert.Equal(HttpStatusCode.NoContent, ok.StatusCode);
    }

    [Fact]
    public async Task Only_admin_can_read_audit_log()
    {
        var manager = await ClientAs("manager@opsdesk.demo");
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.GetAsync("/api/admin/audit")).StatusCode);
        var admin = await ClientAs("admin@opsdesk.demo");
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/audit")).StatusCode);
    }

    [Theory]
    [InlineData("xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [InlineData("pdf", "application/pdf")]
    [InlineData("zip", "application/zip")]
    public async Task Reports_download_in_each_format(string format, string contentType)
    {
        var manager = await ClientAs("manager@opsdesk.demo");
        var res = await manager.GetAsync($"/api/reports/sales-by-category/{format}");
        res.EnsureSuccessStatusCode();
        Assert.Equal(contentType, res.Content.Headers.ContentType!.MediaType);
        Assert.True((await res.Content.ReadAsByteArrayAsync()).Length > 1000);
    }

    [Fact]
    public async Task Product_update_rejects_negative_stock()
    {
        var manager = await ClientAs("manager@opsdesk.demo");
        var res = await manager.PutAsJsonAsync("/api/products/1", new { unitPrice = 10m, stockQuantity = -5, reorderLevel = 5, isActive = true });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    private record Paged(OrderItem[] Items, int Page, int PageSize, int TotalCount);
    private record OrderItem(int Id, string OrderNumber, string Status, decimal Total);
}
