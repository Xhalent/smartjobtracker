using Microsoft.EntityFrameworkCore;
using SmartJobTracker.Api.Models;

namespace SmartJobTracker.Api.Data
{
    public class SmartJobTrackerDbContext : DbContext
    {
        public SmartJobTrackerDbContext(DbContextOptions<SmartJobTrackerDbContext> options)
            : base(options)
        {
        }

        // DbSets for all entities
        public DbSet<User> Users { get; set; }
        public DbSet<Job> Jobs { get; set; }
        public DbSet<JobSubtask> JobSubtasks { get; set; }
        public DbSet<JobComment> JobComments { get; set; }
        public DbSet<JobAttachment> JobAttachments { get; set; }
        public DbSet<UserPreference> UserPreferences { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure User entity
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasIndex(e => e.Email).IsUnique();
                entity.HasIndex(e => e.Username).IsUnique();
                
                entity.Property(e => e.Email).IsRequired();
                entity.Property(e => e.Username).IsRequired();
                entity.Property(e => e.FirstName).IsRequired();
                entity.Property(e => e.LastName).IsRequired();
                entity.Property(e => e.PasswordHash).IsRequired();

                // Configure enum conversions
                entity.Property(e => e.Role)
                    .HasConversion<int>();
                
                entity.Property(e => e.Status)
                    .HasConversion<int>();
            });

            // Configure Job entity
            modelBuilder.Entity<Job>(entity =>
            {
                entity.Property(e => e.Title).IsRequired();
                
                // Configure enum conversions
                entity.Property(e => e.Status)
                    .HasConversion<int>();
                
                entity.Property(e => e.Priority)
                    .HasConversion<int>();
                
                entity.Property(e => e.Category)
                    .HasConversion<int?>();
                
                entity.Property(e => e.RecurrencePattern)
                    .HasConversion<int>();

                // Configure decimal precision
                entity.Property(e => e.EstimatedHours)
                    .HasColumnType("decimal(10,2)");
                
                entity.Property(e => e.ActualHours)
                    .HasColumnType("decimal(10,2)");

                // Configure relationships
                entity.HasOne(j => j.AssignedToUser)
                    .WithMany(u => u.AssignedJobs)
                    .HasForeignKey(j => j.AssignedToUserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Configure JobSubtask entity
            modelBuilder.Entity<JobSubtask>(entity =>
            {
                entity.Property(e => e.Title).IsRequired();

                entity.HasOne(js => js.Job)
                    .WithMany(j => j.Subtasks)
                    .HasForeignKey(js => js.JobId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure JobComment entity
            modelBuilder.Entity<JobComment>(entity =>
            {
                entity.Property(e => e.Content).IsRequired();

                entity.HasOne(jc => jc.Job)
                    .WithMany(j => j.Comments)
                    .HasForeignKey(jc => jc.JobId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(jc => jc.Author)
                    .WithMany(u => u.Comments)
                    .HasForeignKey(jc => jc.AuthorUserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Configure JobAttachment entity
            modelBuilder.Entity<JobAttachment>(entity =>
            {
                entity.Property(e => e.FileName).IsRequired();

                entity.HasOne(ja => ja.Job)
                    .WithMany(j => j.Attachments)
                    .HasForeignKey(ja => ja.JobId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure UserPreference entity
            modelBuilder.Entity<UserPreference>(entity =>
            {
                entity.Property(e => e.Key).IsRequired();
                entity.Property(e => e.Value).IsRequired();

                entity.HasIndex(e => new { e.UserId, e.Key }).IsUnique();

                entity.HasOne(up => up.User)
                    .WithMany(u => u.Preferences)
                    .HasForeignKey(up => up.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Seed data (optional)
            SeedData(modelBuilder);
        }

        private void SeedData(ModelBuilder modelBuilder)
        {
            // Seed default admin user
            modelBuilder.Entity<User>().HasData(
                new User
                {
                    Id = 1,
                    FirstName = "Admin",
                    LastName = "User",
                    Email = "admin@smartjobtracker.com",
                    Username = "admin",
                    PasswordHash = "AQAAAAEAACcQAAAAEH8VmMJQnKw5rUkX1qJ5G8vJ5K1X2M3N4O5P6Q7R8S9T0U1V2W3X4Y5Z6A7B8C9D0E1F2G", // This should be properly hashed
                    Role = UserRole.Admin,
                    Status = UserStatus.Active,
                    EmailVerifiedAt = new DateTime(2025, 7, 25, 6, 56, 38, 794, DateTimeKind.Utc).AddTicks(5884),
                    CreatedAt = new DateTime(2025, 7, 25, 6, 56, 38, 794, DateTimeKind.Utc).AddTicks(5884),
                    UpdatedAt = new DateTime(2025, 7, 25, 6, 56, 38, 794, DateTimeKind.Utc).AddTicks(5884)
                }
            );

            // Seed some sample job categories as examples
            modelBuilder.Entity<Job>().HasData(
                new Job
                {
                    Id = 1,
                    Title = "Setup Project Infrastructure",
                    Description = "Initialize the SmartJobTracker project with proper folder structure and dependencies",
                    Status = JobStatus.Completed,
                    Priority = JobPriority.High,
                    Category = JobCategory.Work,
                    AssignedToUserId = 1,
                    ProgressPercentage = 100,
                    CompletedDate = new DateTime(2025, 7, 25, 6, 56, 38, 794, DateTimeKind.Utc).AddTicks(5884),
                    CreatedAt = new DateTime(2025, 7, 24, 6, 56, 38, 794, DateTimeKind.Utc).AddTicks(6122),
                    UpdatedAt = new DateTime(2025, 7, 25, 6, 56, 38, 794, DateTimeKind.Utc).AddTicks(6257)
                }
            );
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            // Update timestamps automatically
            var entries = ChangeTracker.Entries()
                .Where(e => e.Entity is User || e.Entity is Job || e.Entity is UserPreference)
                .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

            foreach (var entry in entries)
            {
                if (entry.State == EntityState.Added)
                {
                    if (entry.Property("CreatedAt") != null)
                        entry.Property("CreatedAt").CurrentValue = DateTime.UtcNow;
                }
                
                if (entry.Property("UpdatedAt") != null)
                    entry.Property("UpdatedAt").CurrentValue = DateTime.UtcNow;
            }

            return await base.SaveChangesAsync(cancellationToken);
        }
    }
}
