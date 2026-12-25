using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using Symphonia.Backend.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Symphonia.Backend.Models;
using Symphonia.Backend.DTOs;

namespace Symphonia.Backend.Services;

/// <summary>Creates accounts, verifies credentials and issues access tokens.</summary>
public class AuthService
{
    private readonly AppDbContext _dbContext;
    private readonly JwtSettings _jwt;
    private readonly PasswordHasher<User> _passwordHasher = new();

    public AuthService(AppDbContext dbContext, JwtSettings jwt)
    {
        _dbContext = dbContext;
        _jwt = jwt;
    }

    private async Task<bool> UserExistsAsync(string username, string email)
    {
        return await _dbContext.Users.AnyAsync(
            user => user.Username == username || user.Email == email
        );
    }

    /// <summary>Returns false when the username or email is already in use.</summary>
    public async Task<bool> RegisterAsync(RegisterRequest request)
    {
        // Check before hashing to avoid unnecessary work on duplicate requests.
        if (await UserExistsAsync(request.Username, request.Email))
        {
            return false;
        }

        var user = new User
        {
            Username = request.Username,
            Email = request.Email,
            PasswordHash = string.Empty
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        _dbContext.Users.Add(user);
        try
        {
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySql.Data.MySqlClient.MySqlException { Number: 1062 })
        {
            // A concurrent registration claimed the same unique username or email.
            return false;
        }

        return true;
    }

    private async Task<User?> FindUserAsync(string username)
    {
        return await _dbContext.Users.SingleOrDefaultAsync(user => user.Username == username);
    }

    /// <summary>Returns an access token and account details, or null for invalid credentials.</summary>
    public async Task<AuthResponse?> LoginAsync(LoginRequest request)
    {
        var user = await FindUserAsync(request.Username);
        if (user is null)
            return null;

        var result = _passwordHasher.VerifyHashedPassword(
            user, user.PasswordHash, request.Password);

        if (result == PasswordVerificationResult.Failed)
            return null;
        // A successful login lets us upgrade an older hash using the supplied password.
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        var token = GenerateToken(user);
        user.LastLoginAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();
        return new AuthResponse(user.Id, user.Username, token);
    }

    private string GenerateToken(User user)
    {
        // The subject identifies the account even if the username changes.
        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString("D")),
                new Claim(JwtRegisteredClaimNames.UniqueName, user.Username)
            },
            expires: DateTime.UtcNow.AddMinutes(_jwt.ExpirationMinutes),
            signingCredentials: new SigningCredentials(
                _jwt.Key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
