using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BaseCore.Repository
{
    public class MySqlDbContextFactory : IDesignTimeDbContextFactory<MySqlDbContext>
    {
        public MySqlDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<MySqlDbContext>();

            // Used by "dotnet ef" when no startup project host is available.
            var connectionString =
                "Server=PHIHUNG\\SQLEXPRESS01;Database=BaseCoreBookingMovie;Trusted_Connection=True;TrustServerCertificate=True";

            optionsBuilder.UseSqlServer(connectionString);

            return new MySqlDbContext(optionsBuilder.Options);
        }
    }
}
