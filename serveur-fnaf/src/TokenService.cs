using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace CartesAutomobiles.Api;

public sealed class TokenService(IConfiguration configuration)
{
    private readonly string _issuer = configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer missing");
    private readonly string _audience = configuration["Jwt:Audience"] ?? throw new InvalidOperationException("Jwt:Audience missing");
    private readonly byte[] _secret = Encoding.UTF8.GetBytes(configuration["Jwt:Secret"] ?? throw new InvalidOperationException("Jwt:Secret missing"));
    private readonly int _accessMinutes = configuration.GetValue("Jwt:AccessMinutes", 30);
    private readonly int _refreshDays = configuration.GetValue("Jwt:RefreshDays", 7);

    public TokenResponse Create(UserRecord user)
    {
        var access = Write(user, "access", DateTime.UtcNow.AddMinutes(_accessMinutes));
        var refresh = Write(user, "refresh", DateTime.UtcNow.AddDays(_refreshDays));
        return new TokenResponse(access, refresh, _accessMinutes * 60,
            new { user.Id, user.Username, user.DisplayName, user.Balance });
    }

    public Guid ValidateRefresh(string token)
    {
        try
        {
            var principal = new JwtSecurityTokenHandler().ValidateToken(token, ValidationParameters(), out _);
            if (principal.FindFirstValue("token_type") != "refresh")
                throw new ApiException(StatusCodes.Status401Unauthorized, "INVALID_REFRESH_TOKEN", "Le jeton de renouvellement est invalide.");
            return Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
        }
        catch (ApiException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new ApiException(StatusCodes.Status401Unauthorized, "INVALID_REFRESH_TOKEN", "Le jeton de renouvellement est invalide.");
        }
    }

    public TokenValidationParameters ValidationParameters() => new()
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(_secret),
        ValidateIssuer = true,
        ValidIssuer = _issuer,
        ValidateAudience = true,
        ValidAudience = _audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30)
    };

    private string Write(UserRecord user, string type, DateTime expires)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim("display_name", user.DisplayName),
            new Claim("token_type", type)
        };
        var credentials = new SigningCredentials(new SymmetricSecurityKey(_secret), SecurityAlgorithms.HmacSha256);
        var jwt = new JwtSecurityToken(_issuer, _audience, claims, expires: expires, signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }
}
