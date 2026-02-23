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
    public class TablesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public TablesController(AppDbContext context)
        {
            _context = context;
        }

        private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Table>>> GetTables([FromQuery] int hallId)
        {
            return await _context.Tables
                .Include(t => t.Seats)
                .Where(t => t.UserId == GetUserId() && t.HallId == hallId)
                .ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<Table>> PostTable(Table table)
        {
            table.UserId = GetUserId();
            var hall = await _context.Halls.FirstOrDefaultAsync(h => h.Id == table.HallId && h.UserId == table.UserId);
            if (hall == null) return Unauthorized("Invalid Hall ID.");
            
            // Generate seats only for GuestTable
            if (table.Type == "GuestTable")
            {
                table.Seats = new List<SeatAssignment>();
                for (int i = 0; i < table.Capacity; i++)
                {
                    table.Seats.Add(new SeatAssignment { SeatIndex = i });
                }
                CalculateSeatCoordinates(table);
            }

            _context.Tables.Add(table);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetTables), new { id = table.Id }, table);
        }

        [HttpPut("{id}/name")]
        public async Task<IActionResult> UpdateName(int id, [FromBody] UpdateNameDto dto)
        {
            var table = await _context.Tables.FirstOrDefaultAsync(t => t.Id == id && t.UserId == GetUserId());
            if (table == null) return NotFound();

            table.Name = dto.Name;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpPut("{id}/position")]
        public async Task<IActionResult> UpdatePosition(int id, [FromBody] TablePositionDto dto)
        {
            // ... (keep as before)
            var table = await _context.Tables.FirstOrDefaultAsync(t => t.Id == id && t.UserId == GetUserId());
            if (table == null) return NotFound();

            table.X = dto.X;
            table.Y = dto.Y;
            table.Rotation = dto.Rotation;
            table.Width = dto.Width;
            table.Height = dto.Height;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpPut("{id}/capacity")]
        public async Task<IActionResult> UpdateCapacity(int id, [FromBody] UpdateCapacityDto dto)
        {
            var table = await _context.Tables
                .Include(t => t.Seats)
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == GetUserId());
            
            if (table == null) return NotFound();
            if (table.Type != "GuestTable") return BadRequest("Cannot change capacity of non-guest table.");

            if (dto.Capacity < 1) return BadRequest("Capacity must be at least 1.");

            double oldW = table.Width;
            double oldH = table.Height;

            if (dto.Width > 0 && dto.Height > 0)
            {
                table.Width = dto.Width;
                table.Height = dto.Height;
            }

            // Remove extra seats
            if (dto.Capacity < table.Capacity)
            {
                var seatsToRemove = table.Seats.Where(s => s.SeatIndex >= dto.Capacity).ToList();
                foreach(var seat in seatsToRemove)
                {
                    seat.GuestId = null;
                }
                _context.SeatAssignments.RemoveRange(seatsToRemove);
            }
            // Add new seats
            else if (dto.Capacity > table.Capacity)
            {
                for (int i = table.Capacity; i < dto.Capacity; i++)
                {
                    table.Seats.Add(new SeatAssignment { SeatIndex = i });
                }
            }

            table.Capacity = dto.Capacity;
            
            if (table.Shape == "round")
            {
                CalculateSeatCoordinates(table);
            }
            else
            {
                // Rectangular: scale existing seats proportionally
                double scaleX = oldW > 0 ? table.Width / oldW : 1;
                double scaleY = oldH > 0 ? table.Height / oldH : 1;

                foreach (var seat in table.Seats)
                {
                    if (seat.Id != 0) // Existing seat
                    {
                        seat.RelativeX *= scaleX;
                        seat.RelativeY *= scaleY;
                    }
                }

                // Give newly added seats their proper perimeter mathematically
                var tempTable = new Table {
                    Width = table.Width,
                    Height = table.Height,
                    Capacity = table.Capacity,
                    Shape = "rectangular",
                    Seats = new List<SeatAssignment>()
                };
                for(int i = 0; i < table.Capacity; i++) tempTable.Seats.Add(new SeatAssignment{ SeatIndex = i });
                CalculateSeatCoordinates(tempTable); 
                
                foreach(var seat in table.Seats)
                {
                    if (seat.Id == 0) // Unsaved new seat
                    {
                        var idealSeat = tempTable.Seats.First(s => s.SeatIndex == seat.SeatIndex);
                        seat.RelativeX = idealSeat.RelativeX;
                        seat.RelativeY = idealSeat.RelativeY;
                    }
                }
            }

            await _context.SaveChangesAsync();
            return Ok(table);
        }

        [HttpPut("{id}/seats/positions")]
        public async Task<IActionResult> UpdateSeatPositions(int id, [FromBody] List<SeatPositionDto> dtos)
        {
            var table = await _context.Tables
                .Include(t => t.Seats)
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == GetUserId());

            if (table == null) return NotFound();

            foreach (var dto in dtos)
            {
                var seat = table.Seats.FirstOrDefault(s => s.Id == dto.Id);
                if (seat != null)
                {
                    seat.RelativeX = dto.RelativeX;
                    seat.RelativeY = dto.RelativeY;
                }
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTable(int id)
        {
            var table = await _context.Tables.FirstOrDefaultAsync(t => t.Id == id && t.UserId == GetUserId());
            if (table == null) return NotFound();

            _context.Tables.Remove(table);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private void CalculateSeatCoordinates(Table table)
        {
            double w = table.Width / 2;
            double h = table.Height / 2;
            var seatsList = table.Seats.OrderBy(s => s.SeatIndex).ToList();

            for (int i = 0; i < seatsList.Count; i++)
            {
                var seat = seatsList[i];
                if (table.Shape == "round")
                {
                    double angle = (360.0 / table.Capacity) * i;
                    double rad = angle * Math.PI / 180.0;
                    double r = w + 20; // 20px padding
                    seat.RelativeX = Math.Cos(rad) * r;
                    seat.RelativeY = Math.Sin(rad) * r;
                }
                else
                {
                    // Perimeter logic mapped from frontend
                    double fullW = table.Width;
                    double fullH = table.Height;
                    double perimeter = 2 * fullW + 2 * fullH;
                    double spacing = perimeter / table.Capacity;
                    double d = (i * spacing) + (spacing / 2);
                    
                    double x = 0; double y = 0;
                    if (d < fullW) { x = d; y = -20; }
                    else if (d < fullW + fullH) { x = fullW + 20; y = d - fullW; }
                    else if (d < 2 * fullW + fullH) { x = fullW - (d - (fullW + fullH)); y = fullH + 20; }
                    else { x = -20; y = fullH - (d - (2 * fullW + fullH)); }
                    
                    // Frontend renders from top-left. Relative is center-based
                    seat.RelativeX = x - w;
                    seat.RelativeY = y - h;
                }
            }
        }
    }

    public class UpdateNameDto { public string Name { get; set; } = string.Empty; }
    
    public class SeatPositionDto
    {
        public int Id { get; set; }
        public double RelativeX { get; set; }
        public double RelativeY { get; set; }
    }

    public class UpdateCapacityDto
    {
        public int Capacity { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
    }

    public class TablePositionDto
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Rotation { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
    }
}
