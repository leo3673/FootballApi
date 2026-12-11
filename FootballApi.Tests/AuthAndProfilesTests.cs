using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AutoMapper;
using FootballApi.Controllers;
using FootballApi.Models;
using FootballApi.Profiles;
using FootballApi.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace FootballApi.Tests;

public class AuthAndProfilesTests
{
    private static IConfiguration CreateTestConfig() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:Key"] = "SuperSecretUnitTestKey_AtLeast32BytesLong!",
                ["JwtSettings:Issuer"] = "FootballTestIssuer",
                ["JwtSettings:Audience"] = "FootballTestAudience"
            })
            .Build();

    [Fact]
    public void Login_ValidCredentials_ReturnsOkWithReadableJwt()
    {
        var jwtService = new JWTService(CreateTestConfig());
        var controller = new AuthController(jwtService);

        var result = controller.Login(new LoginRequest { Username = "admin", Password = "password" });

        var ok = Assert.IsType<OkObjectResult>(result);
        var tokenString = ok.Value?.GetType().GetProperty("token")?.GetValue(ok.Value) as string;

        Assert.False(string.IsNullOrWhiteSpace(tokenString));

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);
        Assert.Equal("FootballTestIssuer", parsed.Issuer);
        Assert.Contains("FootballTestAudience", parsed.Audiences);
        Assert.Equal("admin", parsed.Claims.First(c => c.Type == ClaimTypes.Name).Value);
    }

    [Fact]
    public void Login_InvalidCredentials_ReturnsUnauthorized()
    {
        var jwtService = new JWTService(CreateTestConfig());
        var controller = new AuthController(jwtService);

        var result = controller.Login(new LoginRequest { Username = "admin", Password = "bad" });

        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public void AutoMapperProfiles_BuildWithoutErrors()
    {
        var mapper = TestHelper.CreateMapper();
        Assert.NotNull(mapper);
    }
}
