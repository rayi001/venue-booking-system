using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace VenueBookingSystem.Api.Services;

public sealed class SsoTokenValidator
{
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly Dictionary<string, ConfigurationManager<OpenIdConnectConfiguration>> _configurationManagers = new(StringComparer.OrdinalIgnoreCase);

    public SsoTokenValidator(IConfiguration configuration, IHttpClientFactory httpClientFactory)
    {
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<SsoIdentity> ValidateAsync(string provider, string idToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idToken) || idToken.StartsWith("mock_", StringComparison.OrdinalIgnoreCase))
            throw new SecurityTokenException("A valid identity-provider token is required.");

        var providerName = NormalizeProvider(provider);
        var clientId = _configuration[$"SsoSettings:{providerName}:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId) || clientId.Contains("00000000") || clientId.Contains("enterprise-google-client-id"))
            throw new InvalidOperationException($"{providerName} SSO is not configured with a real client ID.");

        var metadataAddress = providerName == "Google"
            ? "https://accounts.google.com/.well-known/openid-configuration"
            : $"https://login.microsoftonline.com/{_configuration["SsoSettings:Microsoft:TenantId"] ?? "common"}/v2.0/.well-known/openid-configuration";

        if (!_configurationManagers.TryGetValue(providerName, out var manager))
        {
            var documentRetriever = new HttpDocumentRetriever(_httpClientFactory.CreateClient())
            {
                RequireHttps = true
            };
            manager = new ConfigurationManager<OpenIdConnectConfiguration>(
                metadataAddress,
                new OpenIdConnectConfigurationRetriever(),
                documentRetriever);
            _configurationManagers[providerName] = manager;
        }

        var openIdConfiguration = await manager.GetConfigurationAsync(cancellationToken);
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = openIdConfiguration.SigningKeys,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidAudience = clientId,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(2),
            NameClaimType = "name"
        };

        if (providerName == "Google")
        {
            validationParameters.ValidIssuer = openIdConfiguration.Issuer;
        }
        else
        {
            validationParameters.IssuerValidator = (issuer, _, _) =>
            {
                if (issuer.StartsWith("https://login.microsoftonline.com/", StringComparison.OrdinalIgnoreCase)
                    && issuer.EndsWith("/v2.0", StringComparison.OrdinalIgnoreCase))
                    return issuer;

                throw new SecurityTokenInvalidIssuerException("The Microsoft token issuer is invalid.");
            };
        }

        var handler = new JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(idToken, validationParameters, out _);
        var email = principal.FindFirst("email")?.Value
            ?? principal.FindFirst("preferred_username")?.Value
            ?? principal.FindFirst("upn")?.Value;

        if (string.IsNullOrWhiteSpace(email))
            throw new SecurityTokenException("The identity-provider token did not contain an email address.");

        return new SsoIdentity(
            email.Trim().ToLowerInvariant(),
            principal.FindFirst("given_name")?.Value ?? principal.FindFirst(ClaimTypes.GivenName)?.Value,
            principal.FindFirst("family_name")?.Value ?? principal.FindFirst(ClaimTypes.Surname)?.Value);
    }

    private static string NormalizeProvider(string provider)
    {
        if (provider.Contains("google", StringComparison.OrdinalIgnoreCase))
            return "Google";
        if (provider.Contains("microsoft", StringComparison.OrdinalIgnoreCase)
            || provider.Contains("entra", StringComparison.OrdinalIgnoreCase))
            return "Microsoft";

        throw new SecurityTokenException("Unsupported SSO provider.");
    }
}

public sealed record SsoIdentity(string Email, string? FirstName, string? LastName);
