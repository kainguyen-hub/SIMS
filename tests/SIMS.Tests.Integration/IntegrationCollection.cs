using Xunit;

namespace SIMS.Tests.Integration;

[CollectionDefinition("SIMS integration", DisableParallelization = true)]
public sealed class IntegrationCollection : ICollectionFixture<CustomWebApplicationFactory>
{
}
