namespace Dymitro.Models.DTOs
{
    public class ClTopNationalityDto
    {
        public int Position { get; set; }
        public string Country { get; set; } = null!;
        public int TotalGoals { get; set; }
        public int PositionMove { get; set; }
    }
}
