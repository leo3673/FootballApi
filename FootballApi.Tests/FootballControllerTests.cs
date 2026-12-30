using FootballApi.Controllers;
using FootballApi.DTOs;
using FootballApi.Models;
using FootballApi.Service;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace FootballApi.Tests;

public class FootballControllerTests
{
    private sealed class StubLeagueService : ILeagueService
    {
        private readonly IEnumerable<LeagueStandingDto> _standings;
        public int? LastRequestedLeagueId { get; private set; }

        public StubLeagueService(IEnumerable<LeagueStandingDto> standings)
        {
            _standings = standings;
        }

        public Task<IEnumerable<LeagueStandingDto>> GetLeagueStandingsAsync(int leagueId)
        {
            LastRequestedLeagueId = leagueId;
            return Task.FromResult(_standings);
        }
    }

    [Fact]
    public async Task GetClubsByLeagueId_ReturnsOnlyClubsInRequestedLeague()
    {
        var (context, connection) = TestHelper.CreateInMemoryDb();
        await using var _ = context;
        await using var __ = connection;

        context.clubs.AddRange(
            new Club { ClubID = 1, ClubName = "Arsenal", Abbreviation = "ARS", LeagueId = 1 },
            new Club { ClubID = 2, ClubName = "Chelsea", Abbreviation = "CHE", LeagueId = 1 },
            new Club { ClubID = 3, ClubName = "Barcelona", Abbreviation = "BAR", LeagueId = 2 }
        );
        await context.SaveChangesAsync();

        var controller = new FootballController(context, new StubLeagueService([]), TestHelper.CreateMapper());

        var result = await controller.GetClubsByLeagueId(1);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var clubs = Assert.IsAssignableFrom<IEnumerable<ClubDto>>(ok.Value).ToList();
        Assert.Equal(2, clubs.Count);
        Assert.DoesNotContain(clubs, c => c.ClubName == "Barcelona");
    }

    [Fact]
    public async Task GetMatchGoalsByClubId_ComputesGoalsAndOpponentForHomeAndAwayMatches()
    {
        var (context, connection) = TestHelper.CreateInMemoryDb();
        await using var _ = context;
        await using var __ = connection;

        context.clubs.AddRange(
            new Club { ClubID = 1, ClubName = "Arsenal", Abbreviation = "ARS", LeagueId = 1 },
            new Club { ClubID = 2, ClubName = "Tottenham Hotspur", Abbreviation = "TOT", LeagueId = 1 },
            new Club { ClubID = 3, ClubName = "Chelsea", Abbreviation = "CHE", LeagueId = 1 }
        );
        context.matches.AddRange(
            new Match
            {
                MatchID = 1,
                LeagueId = 1,
                Season = "2022-2023",
                MatchDate = new DateTime(2022, 10, 1),
                HomeClubID = 1,
                AwayClubID = 2,
                HomeGoals = 3,
                AwayGoals = 1
            },
            new Match
            {
                MatchID = 2,
                LeagueId = 1,
                Season = "2022-2023",
                MatchDate = new DateTime(2022, 11, 6),
                HomeClubID = 3,
                AwayClubID = 1,
                HomeGoals = 0,
                AwayGoals = 1
            },
            // Different season should be excluded
            new Match
            {
                MatchID = 3,
                LeagueId = 1,
                Season = "2021-2022",
                MatchDate = new DateTime(2021, 9, 26),
                HomeClubID = 1,
                AwayClubID = 2,
                HomeGoals = 5,
                AwayGoals = 5
            }
        );
        await context.SaveChangesAsync();

        var controller = new FootballController(context, new StubLeagueService([]), TestHelper.CreateMapper());

        var result = await controller.GetMatchGoalsByClubId(1, "2022-2023");

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var stats = Assert.IsAssignableFrom<IEnumerable<GoalsPerMatchStatDto>>(ok.Value).ToList();

        Assert.Equal(2, stats.Count);
        Assert.Equal(3, stats[0].goals);
        Assert.Equal("Tottenham Hotspur", stats[0].opponent);
        Assert.Equal(1, stats[1].goals);
        Assert.Equal("Chelsea", stats[1].opponent);
    }

    [Fact]
    public async Task GetMatchWinLoseByClubId_CountsWinsDrawsAndLossesAcrossHomeAndAway()
    {
        var (context, connection) = TestHelper.CreateInMemoryDb();
        await using var _ = context;
        await using var __ = connection;

        context.clubs.AddRange(
            new Club { ClubID = 1, ClubName = "Arsenal", LeagueId = 1 },
            new Club { ClubID = 2, ClubName = "Chelsea", LeagueId = 1 }
        );
        context.matches.AddRange(
            new Match { MatchID = 1, LeagueId = 1, Season = "2022-2023", HomeClubID = 1, AwayClubID = 2, HomeGoals = 2, AwayGoals = 0 }, // win (home)
            new Match { MatchID = 2, LeagueId = 1, Season = "2022-2023", HomeClubID = 2, AwayClubID = 1, HomeGoals = 1, AwayGoals = 3 }, // win (away)
            new Match { MatchID = 3, LeagueId = 1, Season = "2022-2023", HomeClubID = 1, AwayClubID = 2, HomeGoals = 1, AwayGoals = 1 }, // draw
            new Match { MatchID = 4, LeagueId = 1, Season = "2022-2023", HomeClubID = 2, AwayClubID = 1, HomeGoals = 4, AwayGoals = 0 }  // loss (away)
        );
        await context.SaveChangesAsync();

        var controller = new FootballController(context, new StubLeagueService([]), TestHelper.CreateMapper());

        var result = await controller.GetMatchWinLoseByClubId(1, "2022-2023");

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var dto = Assert.IsType<WinLoseMatchStatDto>(ok.Value);

        Assert.Equal(2, dto.wins);
        Assert.Equal(1, dto.draws);
        Assert.Equal(1, dto.losses);
    }

    [Fact]
    public async Task GetLeagueStandingsByLeagueId_DelegatesToLeagueService()
    {
        var (context, connection) = TestHelper.CreateInMemoryDb();
        await using var _ = context;
        await using var __ = connection;

        var expected = new List<LeagueStandingDto>
        {
            new() { clubName = "Arsenal", abbreviation = "ARS", wins = 3 }
        };
        var stubService = new StubLeagueService(expected);
        var controller = new FootballController(context, stubService, TestHelper.CreateMapper());

        var result = await controller.GetLeagueStandingsByLeagueId(42);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(42, stubService.LastRequestedLeagueId);
        Assert.Same(expected, ok.Value);
    }

    [Fact]
    public async Task WarmUp_ExecutesSelect1AndReturnsOk()
    {
        var (context, connection) = TestHelper.CreateInMemoryDb();
        await using var _ = context;
        await using var __ = connection;

        var controller = new FootballController(context, new StubLeagueService([]), TestHelper.CreateMapper());

        var result = await controller.WarmUp();

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal("Api and db warmed", ok.Value);
    }

    [Fact]
    public async Task GetPersonNationalities_ReturnsDeduplicatedCoachesAndPlayers()
    {
        var (context, connection) = TestHelper.CreateInMemoryDb();
        await using var _ = context;
        await using var __ = connection;

        context.clubs.Add(new Club { ClubID = 1, ClubName = "Arsenal", Abbreviation = "ARS", LeagueId = 1 });
        context.coaches.AddRange(
            new Coach { CoachID = 1, FirstName = "Pep", LastName = "Guardiola", Country = "Spain", CountryCode = "ES", ClubID = 1, LeagueId = 1 },
            new Coach { CoachID = 2, FirstName = "No", LastName = "Country", Country = null, CountryCode = null, ClubID = 1, LeagueId = 1 }
        );
        context.players.AddRange(
            new Player { PlayerID = 1, FirstName = "Bukayo", LastName = "Saka", Country = "England", CountryCode = "GB", ClubID = 1, Season = "2024-2025" },
            new Player { PlayerID = 2, FirstName = "Bukayo", LastName = "Saka", Country = "England", CountryCode = "GB", ClubID = 1, Season = "2025-2026" }
        );
        await context.SaveChangesAsync();

        var controller = new FootballController(context, new StubLeagueService([]), TestHelper.CreateMapper());

        var result = await controller.GetPersonNationalities();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var people = Assert.IsAssignableFrom<IEnumerable<PersonNationalityDto>>(ok.Value).ToList();
        Assert.Equal(2, people.Count);
        Assert.Contains(people, p => p.FullName == "Pep Guardiola" && p.CountryCode == "ES");
        Assert.Contains(people, p => p.FullName == "Bukayo Saka" && p.CountryCode == "GB");
    }

    [Fact]
    public async Task GetMatchesByLeagueId_OrdersNewestFirstAndAppliesFilters()
    {
        var (context, connection) = TestHelper.CreateInMemoryDb();
        await using var _ = context;
        await using var __ = connection;

        context.clubs.AddRange(
            new Club { ClubID = 1, ClubName = "Arsenal", Abbreviation = "ARS", LeagueId = 1 },
            new Club { ClubID = 2, ClubName = "Chelsea", Abbreviation = "CHE", LeagueId = 1 },
            new Club { ClubID = 3, ClubName = "Liverpool", Abbreviation = "LIV", LeagueId = 1 },
            new Club { ClubID = 4, ClubName = "Barcelona", Abbreviation = "BAR", LeagueId = 2 }
        );
        context.matches.AddRange(
            new Match { MatchID = 1, LeagueId = 1, Season = "2024-2025", MatchDate = new DateTime(2024, 10, 1), HomeClubID = 1, AwayClubID = 2, HomeGoals = 2, AwayGoals = 0 },
            new Match { MatchID = 2, LeagueId = 1, Season = "2024-2025", MatchDate = new DateTime(2024, 11, 5), HomeClubID = 2, AwayClubID = 3, HomeGoals = 1, AwayGoals = 1 },
            new Match { MatchID = 3, LeagueId = 1, Season = "2024-2025", MatchDate = new DateTime(2024, 12, 1), HomeClubID = 3, AwayClubID = 1, HomeGoals = 0, AwayGoals = 3 },
            new Match { MatchID = 4, LeagueId = 2, Season = "2024-2025", MatchDate = new DateTime(2024, 12, 2), HomeClubID = 4, AwayClubID = 4, HomeGoals = 4, AwayGoals = 1 }
        );
        await context.SaveChangesAsync();

        var controller = new FootballController(context, new StubLeagueService([]), TestHelper.CreateMapper());

        // Default ordering: newest first, league 1 only
        var allResult = await controller.GetMatchesByLeagueId(1);
        var allOk = Assert.IsType<OkObjectResult>(allResult.Result);
        var allMatches = Assert.IsAssignableFrom<IEnumerable<LeagueMatchDto>>(allOk.Value).ToList();
        Assert.Equal(3, allMatches.Count);
        Assert.Equal(3, allMatches[0].matchID);
        Assert.Equal("LIV", allMatches[0].homeAbbreviation);
        Assert.Equal("ARS", allMatches[0].awayAbbreviation);

        // Club filter
        var clubResult = await controller.GetMatchesByLeagueId(1, clubId: 1);
        var clubOk = Assert.IsType<OkObjectResult>(clubResult.Result);
        var clubMatches = Assert.IsAssignableFrom<IEnumerable<LeagueMatchDto>>(clubOk.Value).ToList();
        Assert.Equal(2, clubMatches.Count);

        // Date filter
        var dateResult = await controller.GetMatchesByLeagueId(1, date: new DateTime(2024, 11, 5));
        var dateOk = Assert.IsType<OkObjectResult>(dateResult.Result);
        var dateMatches = Assert.IsAssignableFrom<IEnumerable<LeagueMatchDto>>(dateOk.Value).ToList();
        Assert.Single(dateMatches);
        Assert.Equal(2, dateMatches[0].matchID);
    }
}
