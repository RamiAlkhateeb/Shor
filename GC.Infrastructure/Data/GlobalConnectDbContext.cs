using GlobalConnect.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace GlobalConnect.Infrastructure.Data
{
    public class GlobalConnectDbContext : DbContext
    {
        public GlobalConnectDbContext(DbContextOptions<GlobalConnectDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // -----------------------------
            // 1. User Configuration
            // -----------------------------
            modelBuilder.Entity<User>()
                .HasKey(u => u.Id); // Int is PK


            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<AvailabilitySlot>()
                .HasOne(s => s.Provider)
                .WithMany(u => u.AvailabilitySlots)
                .HasForeignKey(s => s.ProviderId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<AvailabilitySlot>()
                .HasIndex(s => new { s.ProviderId, s.StartUtc })
                .IsUnique();

            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Provider)
                .WithMany(u => u.ProviderAppointments)
                .HasForeignKey(a => a.ProviderId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Patient)
                .WithMany(u => u.PatientAppointments)
                .HasForeignKey(a => a.PatientId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.AvailabilitySlot)
                .WithMany()
                .HasForeignKey(a => a.AvailabilitySlotId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Appointment>()
                .HasIndex(a => new { a.PatientId, a.StartUtc });
            modelBuilder.Entity<Appointment>()
                .HasIndex(a => new { a.ProviderId, a.StartUtc });

            modelBuilder.Entity<ProviderCalendarConnection>()
                .HasOne(c => c.Provider)
                .WithOne()
                .HasForeignKey<ProviderCalendarConnection>(c => c.ProviderId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<ProviderCalendarConnection>()
                .HasIndex(c => c.ProviderId)
                .IsUnique();

        }

        // The Tables in your Database
        public DbSet<User> Users { get; set; }
        public DbSet<AvailabilitySlot> AvailabilitySlots { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<ProviderCalendarConnection> ProviderCalendarConnections { get; set; }
    }
}
