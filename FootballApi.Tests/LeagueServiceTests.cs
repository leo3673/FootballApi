using FootballApi.Models;
using FootballApi.Service;
using Xunit;

namespace FootballApi.Tests;

public class LeagueServiceTests
{
    [Fact]
    public async Task GetLeagueStandingsAsync_ComputesPointsGoalDifferenceAndSorting()
    {
        var (context, connection) = TestHelper.CreateInMemoryDb();
        await using var _ = context;
        await using var __ = connection;

        var arsenal = new Club { ClubID = 1, ClubName = "Arsenal", Abbreviation = "ARS", LeagueId = 1 };
        var chelsea = new Club { ClubID = 2, ClubName = "Chelsea", Abbreviation = "CHE", LeagueId = 1 };
        var liverpool = new Club { ClubID = 3, ClubName = "Liverpool", Abbreviation = "LIV", LeagueId = 1 };
        var barcelona = new Club { ClubID = 4, ClubName = "Barcelona", Abbreviation = "BAR", LeagueId = 2 };

        context.clubs.AddRange(arsenal, chelsea, liverpool, barcelona);

        // League 1 matches (2022-2023):
        // Arsenal 3-0 Chelsea (Arsenal: 3 pts, GD +3; Chelsea: 0 pts, GD -3)
        // Chelsea 2-0 Liverpool (Chelsea: 3 pts, GD -1; Liverpool: 0 pts, GD -2)
        // Arsenal 1-1 Liverpool (Arsenal: 4 pts, GD +3; Liverpool: 1 pt, GD -2)
        // League 2 match (should be ignored when querying League 1)
        context.matches.AddRange(
            new Match { MatchID = 1, LeagueId = 1, Season = "2022-2023", HomeClubID = 1, AwayClubID = 2, HomeGoals = 3, AwayGoals = 0 },
            new Match { MatchID = 2, LeagueId = 1, Season = "2022-2023", HomeClubID = 2, AwayClubID = 3, HomeGoals = 2, AwayGoals = 0 },
            new Match { MatchID = 3, LeagueId = 1, Season = "2022-2023", HomeClubID = 1, AwayClubID = 3, HomeGoals = 1, AwayGoals = 1 },
            new Match { MatchID = 4, LeagueId = 2, Season = "2022-2023", HomeClubID = 4, AwayClubID = 1, HomeGoals = 5, AwayGoals = 0 }
        );
        await context.SaveChangesAsync();

        var service = new LeagueService(context);

        var standings = (await service.GetLeagueStandingsAsync(1)).ToList();

        Assert.Equal(3, standings.Count);

        // 1st: Arsenal (1W 1D 0L = 4 pts, GF 4, GA 1, GD +3)
        Assert.Equal("Arsenal", standings[0].clubName);
        Assert.Equal(2, standings[0].played);
        Assert.Equal(1, standings[0].wins);
        Assert.Equal(1, standings[0].draws);
        Assert.Equal(0, standings[0].losses);
        Assert.Equal(4, standings[0].points);
        Assert.Equal(3, standings[0].goalDifference);

        // 2nd: Chelsea (1W 0D 1L = 3 pts, GF 2, GA 3, GD -1)
        Assert.Equal("Chelsea", standings[1].clubName);
        Assert.Equal(3, standings[1].points);
        Assert.Equal(-1, standings[1].goalDifference);

        // 3rd: Liverpool (0W 1D 1L = 1 pt, GF 1, GA 3, GD -2)
        Assert.Equal("Liverpool", standings[2].clubName);
        Assert.Equal(1, standings[2].points);
        Assert.Equal(-2, standings[2].goalDifference);
    }

    [Fact]
    public async Task GetLeagueStandingsAsync_TieBreaksByGoalDifferenceThenGoalsFor()
    {
        var (context, connection) = TestHelper.CreateInMemoryDb();
        await using var _ = context;
        await using var __ = connection;

        context.clubs.AddRange(
            new Club { ClubID = 1, ClubName = "Manchester City", Abbreviation = "MCI", LeagueId = 1 },
            new Club { ClubID = 2, ClubName = "Newcastle United", Abbreviation = "NEW", LeagueId = 1 },
            new Club { ClubID = 3, ClubName = "Everton", Abbreviation = "EVE", LeagueId = 1 }
        );

        // Manchester City beats Everton 3-2 (3 pts, GD +1, GF 3)
        // Newcastle United beats Everton 1-0 (3 pts, GD +1, GF 1)
        context.matches.AddRange(
            new Match { MatchID = 1, LeagueId = 1, Season = "2022-2023", HomeClubID = 1, AwayClubID = 3, HomeGoals = 3, AwayGoals = 2 },
            new Match { MatchID = 2, LeagueId = 1, Season = "2022-2023", HomeClubID = 2, AwayClubID = 3, HomeGoals = 1, AwayGoals = 0 }
        );
        await context.SaveChangesAsync();

        var service = new LeagueService(context);

        var standings = (await service.GetLeagueStandingsAsync(1)).ToList();

        Assert.Equal("Manchester City", standings[0].clubName);
        Assert.Equal("Newcastle United", standings[1].clubName);
        Assert.Equal("Everton", standings[2].clubName);
    }
}
