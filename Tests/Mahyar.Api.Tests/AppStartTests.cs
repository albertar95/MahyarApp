namespace Mahyar.Api.Tests
{
    /// <summary>Proves the composition root is complete. Needs no SQL Server: building the host opens no connection.</summary>
    public class AppStartTests
    {
        [Fact]
        public void App_starts_with_every_dependency_registered()
        {
            const string dummyConnectionString =
                "Server=localhost,1;Database=MahyarAppStartDummy;User Id=dummy;Password=dummy;TrustServerCertificate=True;Connect Timeout=1";

            using var factory = new MahyarApiFactory(dummyConnectionString);

            // CreateClient builds the host. ValidateOnBuild checks every registered service and its dependencies;
            // ValidateScopes rejects a singleton that depends on a scoped service.
            using var client = factory.CreateClient();

            Assert.NotNull(client);
        }
    }
}
