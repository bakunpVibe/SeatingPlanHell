using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SeatingPlanHell.Api.Models
{
    public class Hall
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [JsonIgnore]
        public User? User { get; set; }

        [JsonIgnore]
        public List<Table> Tables { get; set; } = new();
    }
}
