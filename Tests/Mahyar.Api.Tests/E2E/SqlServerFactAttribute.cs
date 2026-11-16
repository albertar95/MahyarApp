namespace Mahyar.Api.Tests.E2E
{
    /// <summary>A Fact that is skipped, with a clear reason, when no SQL Server connection string is configured.</summary>
    public sealed class SqlServerFactAttribute : FactAttribute
    {
        public const string ConnectionStringVariable = "ConnectionStrings__Mahyar";

        public SqlServerFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionStringVariable)))
            {
                Skip = "Environment variable ConnectionStrings__Mahyar is not set. "
                    + "Point it at a SQL Server instance (the tests create and drop their own database) to run the end-to-end tests.";
            }
        }
    }
}
