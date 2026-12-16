namespace Dymitro.Models.Domain
{
    public class FootballPlayer
    {
        public int Id { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Country { get; set; }
        public short? Active { get; set; }
        public bool IsLegend { get; set; }
    }
}
