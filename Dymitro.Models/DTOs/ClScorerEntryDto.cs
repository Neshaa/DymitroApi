namespace Dymitro.Models.DTOs
{
    // One row of the (multi-row) Champions League scorer entry form.
    // PlayerId is set when the player was picked from the suggestions list;
    // otherwise FirstName/LastName/Country are used to find-or-create the player.
    public class ClScorerEntryDto
    {
        public int? PlayerId { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Country { get; set; }
        public string? Club { get; set; }
        public int Year { get; set; }
        public int Goals { get; set; }
    }
}
