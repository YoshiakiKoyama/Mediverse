using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using Symphonia.Backend.Data;
using Symphonia.Backend.Services;

var builder = WebApplication.CreateBuilder(args);

// Schema changes run only on an explicit command, never on API startup.
if (args is ["--migrate"] or ["--baseline-users"])
{
    var connection = builder.Configuration.GetConnectionString("Migrations")
        ?? throw new InvalidOperationException("Set ConnectionStrings__Migrations for this command.");
    SchemaMigrations.Run(connection, args[0] == "--baseline-users");
    return;
}

// Each request gets its own EF Core context for tracking database changes.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySQL(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Missing connection string: DefaultConnection.")));

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ScoreService>();

// Validate the signing key at startup so configuration errors surface before the first login.
var section = builder.Configuration.GetRequiredSection("Jwt");
var key = Convert.FromBase64String(section["Key"]
    ?? throw new InvalidOperationException("Set Jwt:Key in User Secrets or Jwt__Key in the environment."));
if (key.Length < 32)
    throw new InvalidOperationException("Jwt:Key must contain at least 32 decoded bytes.");

var jwt = new JwtSettings(
    section.GetRequiredSection("Issuer").Value!,
    section.GetRequiredSection("Audience").Value!,
    section.GetValue<int>("ExpirationMinutes"),
    new SymmetricSecurityKey(key));
if (jwt.ExpirationMinutes <= 0 || string.IsNullOrWhiteSpace(jwt.Issuer) || string.IsNullOrWhiteSpace(jwt.Audience))
    throw new InvalidOperationException("Check JWT issuer, audience and expiration.");

// Token creation and validation share the same issuer, audience and signing key.
builder.Services.AddSingleton(jwt);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Keep the original "sub" claim name for the profile lookup.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwt.Key,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

// Expose the API description only during development.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Populate HttpContext.User before checking access to protected endpoints.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
