using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Symphonia.Backend.Data;

namespace Symphonia.Backend.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
public class UsersController(AppDbContext dbContext) : ControllerBase
{
    /// <summary>Loads the current profile using the account ID from the validated token.</summary>
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        if (!Guid.TryParseExact(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, "D", out var id)
            || id == Guid.Empty)
            return Unauthorized();

        // Select only profile fields so the password hash stays out of the response.
        var profile = await dbContext.Users
            .Where(user => user.Id == id)
            .Select(user => new
            {
                UserId = user.Id,
                user.Username,
                user.Email,
                user.CreatedAt,
                user.LastLoginAt
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (profile is null) return Unauthorized();
        // Combine sums before dividing so every performance has equal weight.
        var totals = await dbContext.Set<Models.SongStatistics>()
            .Where(s => s.UserId == id)
            .GroupBy(s => s.UserId)
            .Select(g => new
            {
                Plays = g.Sum(s => s.Plays), Songs = g.Count(),
                AverageAccuracy = g.Sum(s => s.AccuracySum) / g.Sum(s => s.Plays),
                BestAccuracy = g.Max(s => s.BestAccuracy),
                HighestCombo = g.Max(s => s.HighestCombo), SRanks = g.Sum(s => s.SRanks),
                Perfect = g.Sum(s => s.Perfect), Great = g.Sum(s => s.Great),
                Good = g.Sum(s => s.Good), Miss = g.Sum(s => s.Miss),
                FirstPlayed = g.Min(s => s.FirstPlayed), LastPlayed = g.Max(s => s.LastPlayed)
            }).SingleOrDefaultAsync(cancellationToken);

        return Ok(new { profile.UserId, profile.Username, profile.Email, profile.CreatedAt,
            profile.LastLoginAt, statistics = totals });
    }
}
