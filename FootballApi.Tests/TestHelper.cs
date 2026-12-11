using AutoMapper;
using FootballApi.Profiles;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FootballApi.Tests;

internal static class TestHelper
{
    public static (AppDbContext Context, SqliteConnection Connection) CreateInMemoryDb()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new AppDbContext(options);
        context.Database.EnsureCreated();

        return (context, connection);
    }

    public static IMapper CreateMapper()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<ClubProfile>();
            cfg.AddProfile<CoachProfile>();
            cfg.AddProfile<FacilityProfile>();
            cfg.AddProfile<MatchProfile>();
            cfg.AddProfile<PlayerProfile>();
        });
        return config.CreateMapper();
    }
}
