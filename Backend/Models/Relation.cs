namespace SeatingPlanHell.Api.Models
{
    public class Relation
    {
        public int Id { get; set; }
        public int UserId { get; set; } // Multi-tenancy
        public int Guest1Id { get; set; }
        public int Guest2Id { get; set; }
        
        // "conflict", "ex", "family_drama", "love"
        public string RelationType { get; set; } = string.Empty; 

        // Navigation properties (optional but can be useful)
        public Guest? Guest1 { get; set; }
        public Guest? Guest2 { get; set; }
    }
}
