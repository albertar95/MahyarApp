using Mahyar.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.Tests.Persistence
{
    public class MahyarDbContextModelTests
    {
        [Fact]
        public void Model_maps_User_to_the_identity_schema_with_a_unique_index_on_Email()
        {
            // Only the model is read: no connection to SQL Server is opened.
            var options = new DbContextOptionsBuilder<MahyarDbContext>()
                .UseSqlServer("Server=.;Database=ModelOnly;Trusted_Connection=True")
                .Options;

            using var context = new MahyarDbContext(options);
            var model = context.Model;

            Assert.NotNull(model);

            var user = model.FindEntityType(typeof(User));
            Assert.NotNull(user);
            Assert.Equal("identity", user!.GetSchema());

            var emailIndex = Assert.Single(
                user.GetIndexes(),
                index => index.Properties.Count == 1 && index.Properties[0].Name == nameof(User.Email));
            Assert.True(emailIndex.IsUnique);
        }
    }
}
