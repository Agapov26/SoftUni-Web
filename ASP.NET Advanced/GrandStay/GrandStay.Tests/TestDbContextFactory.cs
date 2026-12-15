using GrandStay.Data;
using Microsoft.EntityFrameworkCore;

namespace GrandStay.Tests
{
    public static class TestDbContextFactory
    {
        public static ApplicationDbContext Create()
        {
            DbContextOptions<ApplicationDbContext> options =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options;

            return new ApplicationDbContext(options);
        }
    }
}