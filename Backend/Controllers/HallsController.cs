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
    public class HallsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public HallsController(AppDbContext context)
        {
            _context = context;
        }

        private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Hall>>> GetHalls()
        {
            return await _context.Halls
                .Where(h => h.UserId == GetUserId())
                .OrderByDescending(h => h.CreatedAt)
                .ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<Hall>> CreateHall(Hall hall)
        {
            hall.UserId = GetUserId();
            hall.CreatedAt = DateTime.UtcNow;

            _context.Halls.Add(hall);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetHalls), new { id = hall.Id }, hall);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> RenameHall(int id, [FromBody] RenameHallDto dto)
        {
            var hall = await _context.Halls.FirstOrDefaultAsync(h => h.Id == id && h.UserId == GetUserId());
            if (hall == null) return NotFound();

            hall.Name = dto.Name;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteHall(int id)
        {
            var hall = await _context.Halls.FirstOrDefaultAsync(h => h.Id == id && h.UserId == GetUserId());
            if (hall == null) return NotFound();

            _context.Halls.Remove(hall);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }

    public class RenameHallDto
    {
        public string Name { get; set; } = string.Empty;
    }
}
