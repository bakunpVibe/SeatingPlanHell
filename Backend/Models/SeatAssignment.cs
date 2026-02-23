namespace SeatingPlanHell.Api.Models
{
    public class SeatAssignment
    {
        public int Id { get; set; }
        
        // Which table does this seat belong to
        public int TableId { get; set; }
        public Table? Table { get; set; }

        // The specific index/position of the seat (0, 1, 2, ... capacity-1)
        public int SeatIndex { get; set; }

        public double RelativeX { get; set; }
        public double RelativeY { get; set; }

        // Who is sitting here? (can be null if empty)
        public int? GuestId { get; set; }
        public Guest? Guest { get; set; }
    }
}
