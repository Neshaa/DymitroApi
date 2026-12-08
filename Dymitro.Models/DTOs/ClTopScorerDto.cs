namespace Dymitro.Models.DTOs
{
    public class ClTopScorerDto
    {
        public int Position { get; set; }
        public FootballPlayerDto Player { get; set; } = null!;
        public string? Club { get; set; }
        public int TotalGoals { get; set; }
        public int PositionMove { get; set; }
    }
}
