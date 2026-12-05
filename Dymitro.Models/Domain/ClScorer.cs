namespace Dymitro.Models.Domain
{
    public class ClScorer
    {
        public int Id { get; set; }
        public int PlayerId { get; set; }
        public string? Club { get; set; }
        public int Year { get; set; }
        public int Goals { get; set; }
    }
}
