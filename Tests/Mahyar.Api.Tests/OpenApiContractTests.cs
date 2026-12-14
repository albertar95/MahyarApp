using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mahyar.Api.Tests
{
    /// <summary>
    /// API v1 is frozen (OD10): the served OpenAPI document must equal the committed one. Needs no SQL Server.
    /// After an intended change, run the test once with the environment variable UPDATE_OPENAPI=1 and commit the file.
    /// </summary>
    public class OpenApiContractTests
    {
        private const string ContractPath = "Documentations/05-Phase4/2.api/openapi-v1.json";

        [Fact]
        public async Task Served_document_matches_the_committed_contract()
        {
            const string dummyConnectionString =
                "Server=localhost,1;Database=MahyarContractDummy;User Id=dummy;Password=dummy;TrustServerCertificate=True;Connect Timeout=1";

            using var factory = new MahyarApiFactory(dummyConnectionString);
            using var client = factory.CreateClient();
            var served = JsonNode.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"))!;
            var path = Path.Combine(RepositoryRoot(), ContractPath);

            if (Environment.GetEnvironmentVariable("UPDATE_OPENAPI") == "1")
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var text = served.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(path, text.ReplaceLineEndings("\n") + "\n");
            }

            Assert.True(File.Exists(path), $"The contract file {ContractPath} is missing.");
            var committed = JsonNode.Parse(await File.ReadAllTextAsync(path));

            Assert.True(
                JsonNode.DeepEquals(committed, served),
                $"The API differs from {ContractPath}. If the change is intended, run this test with UPDATE_OPENAPI=1.");
        }

        private static string RepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "MahyarApp.sln")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new InvalidOperationException("MahyarApp.sln was not found above the tests.");
        }
    }
}
