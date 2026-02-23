namespace SeatingPlanHell.Api.Models
{
    public class Guest
    {
        public int Id { get; set; }
        public int UserId { get; set; } // Multi-tenancy
        public string Name { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
    }
}
