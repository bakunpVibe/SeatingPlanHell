using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SeatingPlanHell.Api.Data;
using SeatingPlanHell.Api.Models;
using System.Security.Claims;

namespace SeatingPlanHell.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class SeatingController : ControllerBase
    {
        private readonly AppDbContext _context;

        public SeatingController(AppDbContext context)
        {
            _context = context;
        }

        private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpPost("assign")]
        public async Task<IActionResult> AssignSeat([FromBody] SeatAssignmentRequest request)
        {
            var userId = GetUserId();
            var seat = await _context.SeatAssignments
                .Include(s => s.Table)
                .FirstOrDefaultAsync(s => 
                s.TableId == request.TableId && s.SeatIndex == request.SeatIndex && s.Table.UserId == userId);

            if (seat == null) return NotFound("Seat not found on table.");

            // Remove guest from any other seat
            if (request.GuestId.HasValue)
            {
                // Ensure guest belongs to user
                var guest = await _context.Guests.FirstOrDefaultAsync(g => g.Id == request.GuestId.Value && g.UserId == userId);
                if (guest == null) return BadRequest("Invalid guest.");

                var previousSeat = await _context.SeatAssignments
                    .Include(s => s.Table)
                    .FirstOrDefaultAsync(s => s.GuestId == request.GuestId.Value && s.Table.UserId == userId);
                
                if (previousSeat != null) previousSeat.GuestId = null;
            }

            seat.GuestId = request.GuestId;
            await _context.SaveChangesAsync();
            return Ok(seat);
        }

        [HttpGet("conflicts")]
        public async Task<ActionResult<dynamic>> GetConflicts([FromQuery] int hallId)
        {
            var userId = GetUserId();
            var tables = await _context.Tables
                .Include(t => t.Seats)
                .ThenInclude(s => s.Guest)
                .Where(t => t.UserId == userId && t.HallId == hallId && t.Type == "GuestTable")
                .ToListAsync();

            var relations = await _context.Relations.Where(r => r.UserId == userId).ToListAsync();
            var warnings = new List<dynamic>();

            foreach (var table in tables)
            {
                var seatedGuests = table.Seats.Where(s => s.GuestId != null).ToList();

                for (int i = 0; i < seatedGuests.Count; i++)
                {
                    for (int j = i + 1; j < seatedGuests.Count; j++)
                    {
                        var g1 = seatedGuests[i];
                        var g2 = seatedGuests[j];

                        int seatDiff = Math.Abs(g1.SeatIndex - g2.SeatIndex);
                        bool isNeighbor = seatDiff == 1 || (table.Shape == "round" && seatDiff == table.Capacity - 1);

                        var relation = relations.FirstOrDefault(r => 
                            (r.Guest1Id == g1.GuestId && r.Guest2Id == g2.GuestId) ||
                            (r.Guest1Id == g2.GuestId && r.Guest2Id == g1.GuestId));

                        if (relation != null)
                        {
                            if (relation.RelationType == "conflict")
                            {
                                warnings.Add(new
                                {
                                    Type = "danger",
                                    Title = $"🚨 Wróg u bram: {table.Name}",
                                    Desc = $"{g1.Guest.Name} i {g2.Guest.Name} są przy tym samym stole!{(isNeighbor ? " CO GORSZA - SIEDZĄ OBOK SIEBIE!" : "")}"
                                });
                            }
                            else if (relation.RelationType == "ex")
                            {
                                warnings.Add(new
                                {
                                    Type = "warning",
                                    Title = $"👀 Kłopotliwi ex: {table.Name}",
                                    Desc = $"{g1.Guest.Name} i {g2.Guest.Name} mogą narobić kwasu.{(isNeighbor ? " SĄSIADUJĄ, BĘDZIE DRAMA." : "")}"
                                });
                            }
                            else if (relation.RelationType == "family_drama")
                            {
                                warnings.Add(new
                                {
                                    Type = "warning",
                                    Title = $"📉 Dramat rodzinny: {table.Name}",
                                    Desc = $"Nie daj {g1.Guest.Name} i {g2.Guest.Name} rozmawiać o spadku."
                                });
                            }
                        }
                    }
                }
            }

            return Ok(warnings);
        }

        [HttpPost("chaos-mode")]
        public async Task<IActionResult> TriggerChaosMode([FromQuery] int hallId)
        {
            var userId = GetUserId();
            var chaoticIds = await _context.Relations
                .Where(r => r.UserId == userId && r.RelationType != "love")
                .SelectMany(r => new[] { r.Guest1Id, r.Guest2Id })
                .Distinct()
                .ToListAsync();

            if (!chaoticIds.Any()) return BadRequest("No conflicts to exploit!");

            var firstTable = await _context.Tables
                .Include(t => t.Seats)
                .FirstOrDefaultAsync(t => t.UserId == userId && t.HallId == hallId && t.Type == "GuestTable");
                
            if (firstTable == null) return BadRequest("No tables available in this hall.");

            int currentSeat = 0;
            foreach(var gid in chaoticIds)
            {
                if (currentSeat >= firstTable.Seats.Count) break; 
                
                var seat = firstTable.Seats.ElementAt(currentSeat);
                seat.GuestId = gid;
                currentSeat++;
            }

            await _context.SaveChangesAsync();
            return Ok(new { message = "Chaos unleashed." });
        }
    }

    public class SeatAssignmentRequest
    {
        public int TableId { get; set; }
        public int SeatIndex { get; set; }
        public int? GuestId { get; set; }
    }
}
