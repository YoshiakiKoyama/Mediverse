using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Symphonia.Backend.DTOs;
using Symphonia.Backend.Services;

namespace Symphonia.Backend.Controllers;

[ApiController]
[Authorize]
[Route("api/scores")]
public sealed class ScoresController(ScoreService scores) : ControllerBase
{
    /// <summary>Merge up to ten personal records, or send an empty list to download them.</summary>
    [HttpPost("sync")]
    public async Task<ActionResult<ScoreSyncResponse>> Sync(
        ScoreSyncRequest request, CancellationToken cancellationToken)
    {
        // Only the validated token determines which player's records can change.
        if (!Guid.TryParseExact(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, "D", out var userId)
            || userId == Guid.Empty)
            return Unauthorized();

        try
        {
            var result = await scores.SyncAsync(userId, request, cancellationToken);
            return result is null ? Unauthorized() : Ok(result);
        }
        catch (Models.InvalidProgressException)
        {
            return BadRequest(new { message = "Device counters cannot move backwards." });
        }
        catch (ScoreConflictException)
        {
            return Conflict(new { message = "Performance ID is already in use." });
        }
    }
}
