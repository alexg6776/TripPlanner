using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Models;

namespace TripPlanner.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
    {
        public DbSet<Trip> Trips { get; set; }
        public DbSet<TripParticipant> TripParticipants { get; set; }
        public DbSet<Activity> Activities { get; set; }
        public DbSet<MediaItem> MediaItems { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<AiTripSummary> AiTripSummaries { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Trip>()
                .HasOne(t => t.Organizer)
                .WithMany()
                .HasForeignKey(t => t.OrganizerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TripParticipant>()
                .HasKey(tp => new { tp.TripId, tp.UserId });

            modelBuilder.Entity<TripParticipant>()
                .HasOne(tp => tp.Trip)
                .WithMany(t => t.Participants)
                .HasForeignKey(tp => tp.TripId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TripParticipant>()
                .HasOne(tp => tp.User)
                .WithMany()
                .HasForeignKey(tp => tp.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Activity>()
                .HasOne(a => a.Trip)
                .WithMany(t => t.Activities)
                .HasForeignKey(a => a.TripId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Activity>()
                .HasOne(a => a.AssignedUser)
                .WithMany()
                .HasForeignKey(a => a.AssignedUserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<MediaItem>()
                .HasOne(m => m.Activity)
                .WithMany(a => a.MediaItems)
                .HasForeignKey(m => m.ActivityId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Comment>()
                .HasOne(c => c.Activity)
                .WithMany(a => a.Comments)
                .HasForeignKey(c => c.ActivityId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Comment>()
                .HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AiTripSummary>()
                .HasOne(s => s.Trip)
                .WithMany(t => t.AiSummaries)
                .HasForeignKey(s => s.TripId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Trip>()
                .HasIndex(t => t.StartDate);

            modelBuilder.Entity<Activity>()
                .HasIndex(a => new { a.TripId, a.StartDate });

            modelBuilder.Entity<Activity>()
                .HasIndex(a => new { a.AssignedUserId, a.Status, a.EndDate });

            modelBuilder.Entity<Comment>()
                .HasIndex(c => new { c.ActivityId, c.CreatedAt });

            modelBuilder.Entity<MediaItem>()
                .HasIndex(m => new { m.ActivityId, m.MediaType });
        }
    }
}
