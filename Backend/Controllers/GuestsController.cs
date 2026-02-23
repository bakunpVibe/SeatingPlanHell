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
    public class GuestsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public GuestsController(AppDbContext context)
        {
            _context = context;
        }

        private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Guest>>> GetGuests()
        {
            return await _context.Guests.Where(g => g.UserId == GetUserId()).ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<Guest>> PostGuest(Guest guest)
        {
            guest.UserId = GetUserId();
            _context.Guests.Add(guest);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetGuests), new { id = guest.Id }, guest);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteGuest(int id)
        {
            var userId = GetUserId();
            var guest = await _context.Guests.FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId);
            if (guest == null) return NotFound();

            var relatedRelations = await _context.Relations
                .Where(r => r.UserId == userId && (r.Guest1Id == id || r.Guest2Id == id))
                .ToListAsync();
            _context.Relations.RemoveRange(relatedRelations);

            var seatAssignments = await _context.SeatAssignments
                .Include(s => s.Table)
                .Where(s => s.GuestId == id && s.Table.UserId == userId)
                .ToListAsync();
            foreach (var seat in seatAssignments)
            {
                seat.GuestId = null;
            }

            _context.Guests.Remove(guest);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
