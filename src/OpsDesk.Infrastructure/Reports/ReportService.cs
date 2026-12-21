using System.Data;
using System.IO.Compression;
using System.Reflection;
using ClosedXML.Excel;
using Dapper;
using Microsoft.EntityFrameworkCore;
using OpsDesk.Infrastructure.Data;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace OpsDesk.Infrastructure.Reports;

public record CategorySalesRow(string Category, long Orders, long Units, decimal Revenue);
public record ReportFile(string FileName, string ContentType, byte[] Content);

/// <summary>
/// Builds the sales-by-category report as Excel and PDF, and bundles both in a ZIP.
/// The aggregate query uses Dapper with portable SQL, so it runs on SQL Server and SQLite.
/// </summary>
public class ReportService(AppDbContext db)
{
    private const string SalesByCategorySql = """
        SELECT c.Name AS Category,
               COUNT(DISTINCT o.Id) AS Orders,
               SUM(l.Quantity) AS Units,
               SUM(l.Quantity * l.UnitPrice) AS Revenue
        FROM Orders o
        JOIN OrderLines l ON l.OrderId = o.Id
        JOIN Products p ON p.Id = l.ProductId
        JOIN Categories c ON c.Id = p.CategoryId
        WHERE o.OrderDate >= @From AND o.OrderDate < @To AND o.Status <> 'Cancelled'
        GROUP BY c.Name
        ORDER BY Revenue DESC
        """;

    public async Task<IReadOnlyList<CategorySalesRow>> SalesByCategoryAsync(DateTime from, DateTime to)
    {
        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open) await conn.OpenAsync();
        var rows = await conn.QueryAsync<(string Category, long Orders, long Units, double Revenue)>(
            SalesByCategorySql, new { From = from, To = to });
        return rows.Select(r => new CategorySalesRow(r.Category, r.Orders, r.Units, Math.Round((decimal)r.Revenue, 2))).ToList();
    }

    public async Task<ReportFile> ExcelAsync(DateTime from, DateTime to)
    {
        var rows = await SalesByCategoryAsync(from, to);
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Sales by category");
        ws.Cell(1, 1).Value = $"Sales by category, {from:yyyy-MM-dd} to {to.AddDays(-1):yyyy-MM-dd}";
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);
        string[] headers = { "Category", "Orders", "Units", "Revenue (USD)" };
        for (int i = 0; i < headers.Length; i++) ws.Cell(3, i + 1).Value = headers[i];
        ws.Range(3, 1, 3, 4).Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.FromHtml("#E0E7FF"));
        int r = 4;
        foreach (var row in rows)
        {
            ws.Cell(r, 1).Value = row.Category;
            ws.Cell(r, 2).Value = row.Orders;
            ws.Cell(r, 3).Value = row.Units;
            ws.Cell(r, 4).Value = row.Revenue;
            r++;
        }
        ws.Cell(r, 1).Value = "Total";
        ws.Cell(r, 2).FormulaA1 = $"SUM(B4:B{r - 1})";
        ws.Cell(r, 3).FormulaA1 = $"SUM(C4:C{r - 1})";
        ws.Cell(r, 4).FormulaA1 = $"SUM(D4:D{r - 1})";
        ws.Range(r, 1, r, 4).Style.Font.SetBold();
        ws.Range(4, 4, r, 4).Style.NumberFormat.Format = "#,##0.00";
        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return new ReportFile($"sales-by-category-{from:yyyyMMdd}.xlsx",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", ms.ToArray());
    }

    public async Task<ReportFile> PdfAsync(DateTime from, DateTime to)
    {
        EmbeddedFontResolver.EnsureRegistered();
        var rows = await SalesByCategoryAsync(from, to);
        var doc = new PdfDocument();
        doc.Info.Title = "Sales by category";
        var page = doc.AddPage();
        using (var g = XGraphics.FromPdfPage(page))
        {
            var title = new XFont("DejaVu Sans", 18, XFontStyleEx.Bold);
            var head = new XFont("DejaVu Sans", 10, XFontStyleEx.Bold);
            var body = new XFont("DejaVu Sans", 10, XFontStyleEx.Regular);
            double x = 50, y = 60;
            g.DrawString("OpsDesk: Sales by category", title, XBrushes.Black, x, y);
            y += 22;
            g.DrawString($"{from:dd MMM yyyy} to {to.AddDays(-1):dd MMM yyyy}  |  excludes cancelled orders", body, XBrushes.Gray, x, y);
            y += 30;
            double[] cols = { x, x + 220, x + 310, x + 400 };
            string[] headers = { "Category", "Orders", "Units", "Revenue (USD)" };
            g.DrawRectangle(new XSolidBrush(XColor.FromArgb(224, 231, 255)), x - 6, y - 14, 500, 22);
            for (int i = 0; i < headers.Length; i++) g.DrawString(headers[i], head, XBrushes.Black, cols[i], y);
            y += 24;
            foreach (var row in rows)
            {
                g.DrawString(row.Category, body, XBrushes.Black, cols[0], y);
                g.DrawString(row.Orders.ToString("N0"), body, XBrushes.Black, cols[1], y);
                g.DrawString(row.Units.ToString("N0"), body, XBrushes.Black, cols[2], y);
                g.DrawString(row.Revenue.ToString("N2"), body, XBrushes.Black, cols[3], y);
                g.DrawLine(new XPen(XColors.LightGray, 0.5), x - 6, y + 7, x + 494, y + 7);
                y += 22;
            }
            g.DrawString("Total", head, XBrushes.Black, cols[0], y + 4);
            g.DrawString(rows.Sum(r => r.Orders).ToString("N0"), head, XBrushes.Black, cols[1], y + 4);
            g.DrawString(rows.Sum(r => r.Units).ToString("N0"), head, XBrushes.Black, cols[2], y + 4);
            g.DrawString(rows.Sum(r => r.Revenue).ToString("N2"), head, XBrushes.Black, cols[3], y + 4);

            // Simple horizontal bar chart of revenue share.
            y += 50;
            g.DrawString("Revenue by category", head, XBrushes.Black, x, y);
            y += 16;
            var max = rows.Count == 0 ? 1 : (double)rows.Max(r => r.Revenue);
            foreach (var row in rows)
            {
                var w = 330 * (double)row.Revenue / max;
                g.DrawString(row.Category, body, XBrushes.Black, x, y + 10);
                g.DrawRectangle(new XSolidBrush(XColor.FromArgb(79, 70, 229)), x + 110, y, w, 13);
                y += 20;
            }
            g.DrawString($"Generated {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC", body, XBrushes.Gray, x, page.Height.Point - 40);
        }
        using var ms = new MemoryStream();
        doc.Save(ms, false);
        return new ReportFile($"sales-by-category-{from:yyyyMMdd}.pdf", "application/pdf", ms.ToArray());
    }

    public async Task<ReportFile> ZipAsync(DateTime from, DateTime to)
    {
        var files = new[] { await ExcelAsync(from, to), await PdfAsync(from, to) };
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            foreach (var f in files)
            {
                var entry = zip.CreateEntry(f.FileName, CompressionLevel.Optimal);
                await using var s = entry.Open();
                await s.WriteAsync(f.Content);
            }
        }
        return new ReportFile($"reports-{from:yyyyMMdd}.zip", "application/zip", ms.ToArray());
    }
}

/// <summary>Serves the bundled DejaVu fonts to PDFsharp so PDFs render the same on Windows, Linux and Docker.</summary>
internal sealed class EmbeddedFontResolver : IFontResolver
{
    private static readonly object Gate = new();
    private static bool _registered;

    public static void EnsureRegistered()
    {
        lock (Gate)
        {
            if (_registered) return;
            if (GlobalFontSettings.FontResolver is null) GlobalFontSettings.FontResolver = new EmbeddedFontResolver();
            _registered = true;
        }
    }

    public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
        => new(isBold ? "DejaVuSans-Bold" : "DejaVuSans");

    public byte[]? GetFont(string faceName)
    {
        var asm = Assembly.GetExecutingAssembly();
        var name = asm.GetManifestResourceNames().First(n => n.EndsWith($"{faceName}.ttf"));
        using var s = asm.GetManifestResourceStream(name)!;
        using var ms = new MemoryStream();
        s.CopyTo(ms);
        return ms.ToArray();
    }
}
