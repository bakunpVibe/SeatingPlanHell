using Microsoft.EntityFrameworkCore;
using SeatingPlanHell.Api.Models;

namespace SeatingPlanHell.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Hall> Halls { get; set; }
        public DbSet<Guest> Guests { get; set; }
        public DbSet<Relation> Relations { get; set; }
        public DbSet<Table> Tables { get; set; }
        public DbSet<SeatAssignment> SeatAssignments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Guest can have multiple relations, but EF might get confused with two foreign keys to the same table.
            modelBuilder.Entity<Relation>()
                .HasOne(r => r.Guest1)
                .WithMany()
                .HasForeignKey(r => r.Guest1Id)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Relation>()
                .HasOne(r => r.Guest2)
                .WithMany()
                .HasForeignKey(r => r.Guest2Id)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
