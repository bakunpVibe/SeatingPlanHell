using System.Text.Json.Serialization;

namespace SeatingPlanHell.Api.Models
{
    public class Table
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int HallId { get; set; }

        public string Name { get; set; } = string.Empty;
        public string Shape { get; set; } = "round"; // round, rectangular
        public string Type { get; set; } = "GuestTable"; // GuestTable, DJ_Booth, DanceFloor
        public int Capacity { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Rotation { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }

        [JsonIgnore]
        public User? User { get; set; }

        [JsonIgnore]
        public Hall? Hall { get; set; }

        // The seat assignments connected to this table
        public ICollection<SeatAssignment> Seats { get; set; } = new List<SeatAssignment>();
    }
}
