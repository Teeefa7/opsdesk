using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using OpsDesk.Domain.Entities;
using OpsDesk.Infrastructure.Data;

namespace OpsDesk.Api.Services;

public class TokenService(IConfiguration config)
{
    public string Create(AppUser user, IEnumerable<string> roles)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email!),
            new(ClaimTypes.Name, user.Email!),
            new("name", user.FullName),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var token = new JwtSecurityToken(config["Jwt:Issuer"], config["Jwt:Audience"], claims,
            expires: DateTime.UtcNow.AddHours(8), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

/// <summary>Writes who did what to the audit log in the same unit of work as the change.</summary>
public class AuditService(AppDbContext db, IHttpContextAccessor http)
{
    public void Record(string action, string entityType, string entityId, string? details = null) =>
        db.AuditEntries.Add(new AuditEntry
        {
            Timestamp = DateTime.UtcNow,
            UserName = http.HttpContext?.User.Identity?.Name ?? "system",
            Action = action, EntityType = entityType, EntityId = entityId, Details = details,
        });
}

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public static class Paging
{
    public static (int Page, int Size) Normalize(int? page, int? size) =>
        (Math.Max(1, page ?? 1), Math.Clamp(size ?? 20, 5, 100));
}
