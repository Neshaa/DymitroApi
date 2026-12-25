using Dapper;
using Dymitro.Contracts;
using Dymitro.DAL.Dapper.Context;
using Dymitro.Models.Domain;
using Dymitro.Models.DTOs;
using System.Diagnostics.Metrics;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Dymitro.Services
{
    public class FootballService : IFootballService
    {
        private readonly DapperContext _context;

        public FootballService(DapperContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<FootballTeamDto>> GetFootballTeamsAsync(string? name, string? country, string? continent)
        {
            var sql = "SELECT id, name, country, continent, active FROM public.footballteams where 1=1";

            var parameters = new DynamicParameters();

            if (!string.IsNullOrWhiteSpace(name))
            {
                sql += " AND name ILIKE @Name";
                parameters.Add("Name", $"%{name}%");
            }

            if (!string.IsNullOrWhiteSpace(country))
            {
                sql += " AND country ILIKE @Country";
                parameters.Add("Country", $"%{country}%");
            }

            if (!string.IsNullOrWhiteSpace(continent))
            {
                sql += " AND continent ILIKE @Continent";
                parameters.Add("Continent", $"%{continent}%");
            }

            sql += " ORDER BY name, country";

            using var connection = _context.CreateConnection();
            var result = await connection.QueryAsync<FootballTeam>(sql, parameters);

            return result.Select(t => new FootballTeamDto
            {
                Id = t.Id,
                Name = t.Name,
                Country = t.Country,
                Continent = t.Continent,
                Active = t.Active
            });
        }

        public async Task<IEnumerable<FootballTeamDto>> GetFootballTeamsSuggestionsAsync(string search)
        {
            if (string.IsNullOrWhiteSpace(search))
                return Enumerable.Empty<FootballTeamDto>();

            const string sql = @"SELECT id, name, country, continent, active FROM public.footballteams
                                 WHERE name ILIKE @Search OR country ILIKE @Search
                                 ORDER BY name
                                 LIMIT 10";

            using var connection = _context.CreateConnection();
            var result = await connection.QueryAsync<FootballTeam>(sql, new { Search = $"%{search}%" });

            return result.Select(t => new FootballTeamDto
            {
                Id = t.Id,
                Name = t.Name,
                Country = t.Country,
                Continent = t.Continent,
                Active = t.Active
            });
        }

        public async Task<bool> CreateFootballTeamAsync(FootballTeamDto team)
        {
            const string sql = @"
                INSERT INTO public.footballteams (name, country, continent, active)
                VALUES (@Name, @Country, @Continent, @Active)";

            using var connection = _context.CreateConnection();
            int rows = await connection.ExecuteAsync(sql, new
            {
                team.Name,
                team.Country,
                team.Continent,
                team.Active
            });

            return rows > 0;
        }

        public async Task<bool> UpdateFootballTeamAsync(int id, FootballTeamDto team)
        {
            const string sql = @"
                UPDATE public.footballteams
                SET name = @Name,
                    country = @Country,
                    continent = @Continent,
                    active = @Active
                WHERE id = @Id";

            using var connection = _context.CreateConnection();
            int rows = await connection.ExecuteAsync(sql, new
            {
                Id = id,
                team.Name,
                team.Country,
                team.Continent,
                team.Active
            });

            return rows > 0;
        }

        public async Task<IEnumerable<WorldCupStatsDto>> GetWorldCupStatistics(int year)
        {
            List<WorldCupStatsDto> FinallResult = new List<WorldCupStatsDto>();

            int prevSeason = 0;

            if (year == 1952)
            {
                prevSeason = 1938;
            }
            else
            {
                prevSeason = year - 4;
            }

            var currentSeason = await GetStatsByYear(year);
            var previousSeason = await GetStatsByYear(prevSeason);

            var query = (from curr in currentSeason
                         join pre in previousSeason
                               on curr.Team.Id equals pre.Team.Id
                          into temp
                         from j in temp.DefaultIfEmpty(new WorldCupStatsDto())
                         select new WorldCupStatsDto
                         {
                             Team = new FootballTeamDto
                             {
                                 Id = curr.Team.Id,
                                 Name = curr.Team.Name,
                                 Country = curr.Team.Country,
                                 Active = curr.Team.Active
                             },

                             NoOfPlayers = curr.NoOfPlayers,
                             Position = curr.Position,
                             PositionMove = (j.Position == 0 ? 0 : j.Position - curr.Position)
                         }
            ).OrderByDescending(x => x.NoOfPlayers).ToList();

            foreach (var item in query)
            {
                FinallResult.Add(new WorldCupStatsDto
                {
                    Team = item.Team,
                    NoOfPlayers = item.NoOfPlayers,
                    Position = item.Position,
                    PositionMove = item.PositionMove
                });
            }

            return FinallResult;
        }

        public async Task<IEnumerable<WorldCupStatsDto>> GetWorldCupStatisticsByCountry(int year)
        {
            List<WorldCupStatsDto> FinallResult = new List<WorldCupStatsDto>();

            int prevSeason = 0;

            if (year == 1952)
            {
                prevSeason = 1938;
            }
            else
            {
                prevSeason = year - 4;
            }

            var currentSeason = await GetStatsByCountryByYear(year);
            var previousSeason = await GetStatsByCountryByYear(prevSeason);

            var query = (from curr in currentSeason
                         join pre in previousSeason
                               on curr.Team.Country equals pre.Team.Country
                          into temp
                         from j in temp.DefaultIfEmpty(new WorldCupStatsDto())
                         select new WorldCupStatsDto
                         {
                             Team = new FootballTeamDto
                             {
                                 Id = curr.Team.Id,
                                 Name = curr.Team.Name,
                                 Country = curr.Team.Country,
                             },

                             NoOfPlayers = curr.NoOfPlayers,
                             Position = curr.Position,
                             PositionMove = (j.Position == 0 ? 0 : j.Position - curr.Position)
                         }
                        ).OrderByDescending(x => x.NoOfPlayers).ToList();


            foreach (var item in query)
            {
                FinallResult.Add(new WorldCupStatsDto
                {
                    Team = item.Team,
                    NoOfPlayers = item.NoOfPlayers,
                    Position = item.Position,
                    PositionMove = item.PositionMove,
                });
            }

            return FinallResult;
        }

        public async Task<int> InsertData(WCTeamDto requset)
        {
            const string sqlSelect = @"SELECT id, teamid, year, noofplayers FROM public.worldcupplayers
                                       WHERE teamId = @teamId AND year = @year";

            using var connection = _context.CreateConnection();
            var dataFromBase = await connection.QueryAsync<WorldCupPlayers>(sqlSelect, new
            {
                teamId = requset.Team.Id,
                year = requset.Year
            });

            if (!dataFromBase.Any())
            {
                const string sqlIns = @"
                    INSERT INTO public.worldcupplayers (teamid, year, noofplayers)
                    VALUES (@teamId, @year, @noOfPlayers)";

                int rows = await connection.ExecuteAsync(sqlIns, new
                {
                    teamId = requset.Team.Id,
                    year = requset.Year,
                    noOfPlayers = requset.No
                });

                return rows;
            }
            else
            {
                const string sqlUpd = @"
                    UPDATE public.worldcupplayers
                    SET noofplayers = @noOfPlayers
                    WHERE teamId = @teamId AND year = @year";

                int rows = await connection.ExecuteAsync(sqlUpd, new
                {
                    teamId = requset.Team.Id,
                    year = requset.Year,
                    noOfPlayers = requset.No
                });

                return rows;
            }
        }

        public async Task<IEnumerable<FootballPlayerDto>> GetFootballPlayersAsync(string? name, string? country, string? active)
        {
            var sql = @"SELECT id, firstname AS FirstName, lastname AS LastName, country, active, islegend AS IsLegend
                        FROM public.footballplayers WHERE 1=1";

            var parameters = new DynamicParameters();

            if (!string.IsNullOrWhiteSpace(name))
            {
                sql += " AND (firstname ILIKE @Name OR lastname ILIKE @Name OR (firstname || ' ' || lastname) ILIKE @Name)";
                parameters.Add("Name", $"%{name}%");
            }

            if (!string.IsNullOrWhiteSpace(country))
            {
                sql += " AND country ILIKE @Country";
                parameters.Add("Country", $"%{country}%");
            }

            if (!string.IsNullOrWhiteSpace(active))
            {
                sql += " AND active = @Active";
                parameters.Add("Active", short.Parse(active));
            }

            sql += " ORDER BY lastname, firstname";

            using var connection = _context.CreateConnection();
            return await connection.QueryAsync<FootballPlayerDto>(sql, parameters);
        }

        public async Task<IEnumerable<FootballPlayerDto>> GetFootballPlayersSuggestionsAsync(string search)
        {
            if (string.IsNullOrWhiteSpace(search))
                return Enumerable.Empty<FootballPlayerDto>();

            // Restricted to players with a CL goal in the last 20 seasons of data — the
            // full player table spans decades of World Cups too, so an unfiltered search
            // (e.g. "Thomas") would return far too many unrelated/inactive names.
            const string sql = @"
                SELECT p.id, p.firstname AS FirstName, p.lastname AS LastName, p.country, p.active, p.islegend AS IsLegend
                FROM public.footballplayers p
                WHERE (p.firstname ILIKE @Search OR p.lastname ILIKE @Search OR (p.firstname || ' ' || p.lastname) ILIKE @Search)
                  AND EXISTS (
                      SELECT 1 FROM public.clscorers c
                      WHERE c.playerid = p.id
                        AND c.year >= (SELECT MAX(year) FROM public.clscorers) - 20
                  )
                ORDER BY p.lastname, p.firstname
                LIMIT 10";

            using var connection = _context.CreateConnection();
            return await connection.QueryAsync<FootballPlayerDto>(sql, new { Search = $"%{search}%" });
        }

        public async Task<bool> CreateFootballPlayerAsync(FootballPlayerDto player)
        {
            const string sql = @"
                INSERT INTO public.footballplayers (firstname, lastname, country, active, islegend)
                VALUES (@FirstName, @LastName, @Country, @Active, @IsLegend)";

            using var connection = _context.CreateConnection();
            int rows = await connection.ExecuteAsync(sql, new
            {
                player.FirstName,
                player.LastName,
                player.Country,
                Active = player.Active ?? (short)1,
                IsLegend = player.IsLegend ?? false
            });

            return rows > 0;
        }

        public async Task<bool> UpdateFootballPlayerAsync(int id, FootballPlayerDto player)
        {
            const string sql = @"
                UPDATE public.footballplayers
                SET firstname = @FirstName, lastname = @LastName, country = @Country, active = @Active, islegend = @IsLegend
                WHERE id = @Id";

            using var connection = _context.CreateConnection();
            int rows = await connection.ExecuteAsync(sql, new
            {
                Id = id,
                player.FirstName,
                player.LastName,
                player.Country,
                player.Active,
                IsLegend = player.IsLegend ?? false
            });

            return rows > 0;
        }

        public async Task<IEnumerable<ClTopScorerDto>> GetClTopScorersAsync(int? year)
        {
            var current = await GetClScorerRowsAsync(year);

            // Position move only makes sense against a specific previous season — "All-time" has none.
            var previousPositions = new Dictionary<int, int>();
            if (year.HasValue)
            {
                var previous = await GetClScorerRowsAsync(year.Value - 1);
                previousPositions = previous.ToDictionary(r => r.Id, r => r.Position);
            }

            return current.Select(r => new ClTopScorerDto
            {
                Position = r.Position,
                Player = new FootballPlayerDto
                {
                    Id = r.Id,
                    FirstName = r.FirstName,
                    LastName = r.LastName,
                    Country = r.Country,
                    Active = r.Active,
                    IsLegend = r.IsLegend
                },
                Club = r.Club,
                TotalGoals = r.TotalGoals,
                // 0 covers both "unchanged" and "first time entered this season" — neither gets an arrow.
                PositionMove = previousPositions.TryGetValue(r.Id, out var prevPosition) ? prevPosition - r.Position : 0
            }).ToList();
        }

        private async Task<List<ClTopScorerRow>> GetClScorerRowsAsync(int? year)
        {
            // A season's ranking is cumulative (everything up to and including that year),
            // matching the World Cup convention — not just that single season's goals.
            var sql = @"
                SELECT p.id AS Id, p.firstname AS FirstName, p.lastname AS LastName, p.country AS Country, p.active AS Active, p.islegend AS IsLegend,
                       SUM(c.goals) AS TotalGoals,
                       (array_agg(c.club ORDER BY c.goals DESC, c.year DESC))[1] AS Club
                FROM public.clscorers c
                JOIN public.footballplayers p ON c.playerid = p.id
                WHERE (@Year IS NULL OR c.year <= @Year)
                GROUP BY p.id, p.firstname, p.lastname, p.country, p.active, p.islegend
                ORDER BY TotalGoals DESC, LENGTH(p.firstname || ' ' || p.lastname) DESC, (p.firstname || ' ' || p.lastname) ASC";

            using var connection = _context.CreateConnection();
            var rows = (await connection.QueryAsync<ClTopScorerRow>(sql, new { Year = year })).ToList();

            int position = 1;
            foreach (var row in rows)
                row.Position = position++;

            return rows;
        }

        public async Task<IEnumerable<ClTopClubDto>> GetClTopClubsAsync(int? year)
        {
            var current = await GetClClubRowsAsync(year);

            // Position move only makes sense against a specific previous season — "All-time" has none.
            var previousPositions = new Dictionary<string, int>();
            if (year.HasValue)
            {
                var previous = await GetClClubRowsAsync(year.Value - 1);
                previousPositions = previous.ToDictionary(r => r.Club, r => r.Position);
            }

            return current.Select(r => new ClTopClubDto
            {
                Position = r.Position,
                Club = r.Club,
                TotalGoals = r.TotalGoals,
                // 0 covers both "unchanged" and "first time entered this season" — neither gets an arrow.
                PositionMove = previousPositions.TryGetValue(r.Club, out var prevPosition) ? prevPosition - r.Position : 0
            }).ToList();
        }

        private async Task<List<ClTopClubRow>> GetClClubRowsAsync(int? year)
        {
            // Cumulative up to and including the selected year — see GetClScorerRowsAsync.
            var sql = @"
                SELECT club AS Club, SUM(goals) AS TotalGoals
                FROM public.clscorers
                WHERE (@Year IS NULL OR year <= @Year)
                GROUP BY club
                ORDER BY TotalGoals DESC, club ASC";

            using var connection = _context.CreateConnection();
            var rows = (await connection.QueryAsync<ClTopClubRow>(sql, new { Year = year })).ToList();

            int position = 1;
            foreach (var row in rows)
                row.Position = position++;

            return rows;
        }

        public async Task<IEnumerable<ClTopNationalityDto>> GetClTopNationalitiesAsync(int? year)
        {
            var current = await GetClNationalityRowsAsync(year);

            // Position move only makes sense against a specific previous season — "All-time" has none.
            var previousPositions = new Dictionary<string, int>();
            if (year.HasValue)
            {
                var previous = await GetClNationalityRowsAsync(year.Value - 1);
                previousPositions = previous.ToDictionary(r => r.Country, r => r.Position);
            }

            return current.Select(r => new ClTopNationalityDto
            {
                Position = r.Position,
                Country = r.Country,
                TotalGoals = r.TotalGoals,
                // 0 covers both "unchanged" and "first time entered this season" — neither gets an arrow.
                PositionMove = previousPositions.TryGetValue(r.Country, out var prevPosition) ? prevPosition - r.Position : 0
            }).ToList();
        }

        private async Task<List<ClTopNationalityRow>> GetClNationalityRowsAsync(int? year)
        {
            // Cumulative up to and including the selected year — see GetClScorerRowsAsync.
            var sql = @"
                SELECT p.country AS Country, SUM(c.goals) AS TotalGoals
                FROM public.clscorers c
                JOIN public.footballplayers p ON c.playerid = p.id
                WHERE (@Year IS NULL OR c.year <= @Year) AND p.country IS NOT NULL
                GROUP BY p.country
                ORDER BY TotalGoals DESC, LENGTH(p.country) DESC, p.country ASC";

            using var connection = _context.CreateConnection();
            var rows = (await connection.QueryAsync<ClTopNationalityRow>(sql, new { Year = year })).ToList();

            int position = 1;
            foreach (var row in rows)
                row.Position = position++;

            return rows;
        }

        public async Task<int> InsertClScorersAsync(IEnumerable<ClScorerEntryDto> entries)
        {
            using var connection = _context.CreateConnection();
            int inserted = 0;

            foreach (var entry in entries)
            {
                if (string.IsNullOrWhiteSpace(entry.Club) || entry.Year <= 0)
                    continue;

                int? playerId = entry.PlayerId;

                if (playerId == null)
                {
                    if (string.IsNullOrWhiteSpace(entry.FirstName) && string.IsNullOrWhiteSpace(entry.LastName))
                        continue;

                    const string findSql = @"
                        SELECT id FROM public.footballplayers
                        WHERE firstname ILIKE @FirstName AND lastname ILIKE @LastName
                        LIMIT 1";

                    playerId = await connection.QuerySingleOrDefaultAsync<int?>(findSql, new
                    {
                        FirstName = entry.FirstName ?? "",
                        LastName = entry.LastName ?? ""
                    });

                    if (playerId == null)
                    {
                        const string insertPlayerSql = @"
                            INSERT INTO public.footballplayers (firstname, lastname, country, active)
                            VALUES (@FirstName, @LastName, @Country, 1)
                            RETURNING id";

                        playerId = await connection.QuerySingleAsync<int>(insertPlayerSql, new
                        {
                            entry.FirstName,
                            entry.LastName,
                            entry.Country
                        });
                    }
                }

                const string insertScorerSql = @"
                    INSERT INTO public.clscorers (playerid, club, year, goals)
                    VALUES (@PlayerId, @Club, @Year, @Goals)";

                inserted += await connection.ExecuteAsync(insertScorerSql, new
                {
                    PlayerId = playerId,
                    entry.Club,
                    entry.Year,
                    entry.Goals
                });
            }

            return inserted;
        }

        private class ClTopScorerRow
        {
            public int Id { get; set; }
            public string? FirstName { get; set; }
            public string? LastName { get; set; }
            public string? Country { get; set; }
            public short? Active { get; set; }
            public bool IsLegend { get; set; }
            public int TotalGoals { get; set; }
            public string? Club { get; set; }
            public int Position { get; set; }
        }

        private class ClTopClubRow
        {
            public string Club { get; set; } = null!;
            public int TotalGoals { get; set; }
            public int Position { get; set; }
        }

        private class ClTopNationalityRow
        {
            public string Country { get; set; } = null!;
            public int TotalGoals { get; set; }
            public int Position { get; set; }
        }

        #region Private
        private async Task<List<WorldCupStatsDto>> GetStatsByYear(int year)
        {
            List<WorldCupStatsDto> AllDto = new List<WorldCupStatsDto>();
            int i = 1;

            var sql = @"SELECT SUM(wc.noofplayers) as noofplayers, ft.Name, ft.Country, ft.Id as TeamId
                            FROM worldcupplayers wc	left join footballteams ft on wc.Teamid = ft.Id";

            var parameters = new DynamicParameters();

            sql += " WHERE wc.Year <= @Year";
            parameters.Add("Year", year);

            sql += " GROUP BY ft.Name, ft.Country, ft.Id ORDER BY 1 DESC, LENGTH(ft.Name) DESC, ft.Name ASC";

            using var connection = _context.CreateConnection();
            var result = await connection.QueryAsync<WorldCupStats>(sql, parameters);

            foreach (var item in result)
            {
                var pre = new FootballTeamDto
                {
                    Name = item.Name,
                    Country = item.Country,
                    Id = item.TeamId
                };

                AllDto.Add(new WorldCupStatsDto
                {
                    Position = i,
                    Team = pre,
                    NoOfPlayers = item.NoOfPlayers,
                    Year = year,
                });

                i++;
            }

            return AllDto;
        }

        private async Task<List<WorldCupStatsDto>> GetStatsByCountryByYear(int year)
        {
            List<WorldCupStatsDto> AllDto = new List<WorldCupStatsDto>();
            int i = 1;

            var sql = @"SELECT SUM(wc.noofplayers) as noofplayers, ft.Country
                            FROM worldcupplayers wc	left join footballteams ft on wc.Teamid = ft.Id";

            var parameters = new DynamicParameters();

            sql += " WHERE wc.Year <= @Year";
            parameters.Add("Year", year);

            sql += " GROUP BY ft.Country ORDER BY 1 DESC, LENGTH(ft.Country) DESC, ft.Country ASC";

            using var connection = _context.CreateConnection();
            var result = await connection.QueryAsync<WorldCupStats>(sql, parameters);

            foreach (var item in result)
            {
                AllDto.Add(new WorldCupStatsDto
                {
                    Position = i,
                    Team = new FootballTeamDto { Country = item.Country },
                    NoOfPlayers = item.NoOfPlayers
                    //Year = year,
                });

                i++;
            }

            return AllDto;
        }

        #endregion    
    }
}
