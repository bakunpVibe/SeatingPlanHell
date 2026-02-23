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
    public class RelationsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public RelationsController(AppDbContext context)
        {
            _context = context;
        }

        private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Relation>>> GetRelations()
        {
            return await _context.Relations.Where(r => r.UserId == GetUserId()).ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<Relation>> PostRelation(Relation relation)
        {
            var userId = GetUserId();
            
            var guest1 = await _context.Guests.FirstOrDefaultAsync(g => g.Id == relation.Guest1Id && g.UserId == userId);
            var guest2 = await _context.Guests.FirstOrDefaultAsync(g => g.Id == relation.Guest2Id && g.UserId == userId);
            
            if (guest1 == null || guest2 == null) return BadRequest("Invalid guests.");

            var exists = await _context.Relations.AnyAsync(r => 
                r.UserId == userId &&
                ((r.Guest1Id == relation.Guest1Id && r.Guest2Id == relation.Guest2Id) ||
                 (r.Guest1Id == relation.Guest2Id && r.Guest2Id == relation.Guest1Id)));

            if (exists) return BadRequest("Relation already exists between these guests.");

            relation.UserId = userId;
            _context.Relations.Add(relation);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetRelations), new { id = relation.Id }, relation);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRelation(int id)
        {
            var relation = await _context.Relations.FirstOrDefaultAsync(r => r.Id == id && r.UserId == GetUserId());
            if (relation == null) return NotFound();

            _context.Relations.Remove(relation);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
