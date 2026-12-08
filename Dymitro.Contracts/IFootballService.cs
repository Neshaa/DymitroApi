using Dymitro.Models.DTOs;

namespace Dymitro.Contracts
{
    public interface IFootballService
    {
        Task<IEnumerable<FootballTeamDto>> GetFootballTeamsAsync(string? name, string? country, string? continent);
        Task<IEnumerable<FootballTeamDto>> GetFootballTeamsSuggestionsAsync(string search);
        Task<bool> CreateFootballTeamAsync(FootballTeamDto team);
        Task<bool> UpdateFootballTeamAsync(int id, FootballTeamDto team);
        Task<IEnumerable<WorldCupStatsDto>> GetWorldCupStatistics(int year);

        Task<IEnumerable<WorldCupStatsDto>> GetWorldCupStatisticsByCountry(int year);

        Task<int> InsertData(WCTeamDto requset);

        Task<IEnumerable<FootballPlayerDto>> GetFootballPlayersAsync(string? name, string? country, string? active);
        Task<IEnumerable<FootballPlayerDto>> GetFootballPlayersSuggestionsAsync(string search);
        Task<bool> CreateFootballPlayerAsync(FootballPlayerDto player);
        Task<bool> UpdateFootballPlayerAsync(int id, FootballPlayerDto player);

        Task<IEnumerable<ClTopScorerDto>> GetClTopScorersAsync(int? year);
        Task<IEnumerable<ClTopClubDto>> GetClTopClubsAsync(int? year);
        Task<IEnumerable<ClTopNationalityDto>> GetClTopNationalitiesAsync(int? year);
        Task<int> InsertClScorersAsync(IEnumerable<ClScorerEntryDto> entries);
    }
}
