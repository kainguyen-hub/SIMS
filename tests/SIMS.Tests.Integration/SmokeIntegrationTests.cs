using System.Net;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Infrastructure;

namespace SIMS.Tests.Integration;

[Collection("SIMS integration")]
public sealed class SmokeIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;

    public SmokeIntegrationTests(CustomWebApplicationFactory factory) => this.factory = factory;

    [Fact]
    public async Task Application_UsesTestDatabase_ReturnsLoginPage()
    {
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.GetAsync("/Account/Login");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<SimsDbContext>();
        Assert.True(await database.Database.CanConnectAsync());
    }
}
