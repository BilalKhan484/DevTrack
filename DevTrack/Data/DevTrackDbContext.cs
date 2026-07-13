using DevTrack.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DevTrack.Data
{
    // ✅ Inherits IdentityDbContext instead of DbContext
    // This gives us Users, Roles, Claims tables automatically!
    public class DevTrackDbContext : IdentityDbContext<IdentityUser>
    {
        public DevTrackDbContext(DbContextOptions<DevTrackDbContext> options)
            : base(options) { }

        public DbSet<Project> Projects { get; set; }
        public DbSet<ProjectTask> ProjectTasks { get; set; }
        public DbSet<LearningRoadmap> LearningRoadmaps { get; set; }
        public DbSet<RoadmapTopic> RoadmapTopics { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder); // ✅ Important — sets up Identity tables

            // ✅ Global Soft Delete Filters
            // These run automatically on EVERY query — deleted records never appear!
            modelBuilder.Entity<Project>()
                .HasQueryFilter(p => !p.IsDeleted);
            modelBuilder.Entity<ProjectTask>()
                .HasQueryFilter(t => !t.IsDeleted);
            modelBuilder.Entity<LearningRoadmap>()
                .HasQueryFilter(r => !r.IsDeleted);
            modelBuilder.Entity<RoadmapTopic>()
                .HasQueryFilter(t => !t.IsDeleted);

            // Project Configuration
            modelBuilder.Entity<Project>(entity =>
            {
                entity.Property(p => p.Title)
                    .IsRequired()
                    .HasMaxLength(200);
                entity.Property(p => p.UserId)
                    .IsRequired();
            });

            // ProjectTask Configuration
            modelBuilder.Entity<ProjectTask>(entity =>
            {
                entity.Property(t => t.Title)
                    .IsRequired()
                    .HasMaxLength(200);
                entity.HasOne(t => t.Project)
                    .WithMany(p => p.Tasks)
                    .HasForeignKey(t => t.ProjectId)
                    .OnDelete(DeleteBehavior.Cascade);
                // ✅ Cascade here because tasks should delete with their project
            });

            // LearningRoadmap Configuration
            modelBuilder.Entity<LearningRoadmap>(entity =>
            {
                entity.Property(r => r.Title)
                    .IsRequired()
                    .HasMaxLength(200);
                entity.Property(r => r.UserId)
                    .IsRequired();
            });

            // RoadmapTopic Configuration
            modelBuilder.Entity<RoadmapTopic>(entity =>
            {
                entity.Property(t => t.Title)
                    .IsRequired()
                    .HasMaxLength(200);
                entity.HasOne(t => t.Roadmap)
                    .WithMany(r => r.Topics)
                    .HasForeignKey(t => t.RoadmapId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

        // ✅ Audit Trail + Soft Delete Automation
        // This runs EVERY time SaveChangesAsync is called
        public override async Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            // Later this will come from the logged in user via HttpContext
            var currentUser = "System";

            foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        // ✅ New record — stamp creation details
                        entry.Entity.CreatedAt = DateTime.UtcNow;
                        entry.Entity.CreatedBy = currentUser;
                        entry.Entity.IsDeleted = false;
                        break;

                    case EntityState.Modified:
                        // ✅ Updated record — stamp modification details
                        entry.Entity.UpdatedAt = DateTime.UtcNow;
                        entry.Entity.UpdatedBy = currentUser;
                        break;

                    case EntityState.Deleted:
                        // ✅ Intercept DELETE — convert to soft delete!
                        entry.State = EntityState.Modified;
                        entry.Entity.IsDeleted = true;
                        entry.Entity.DeletedAt = DateTime.UtcNow;
                        entry.Entity.DeletedBy = currentUser;
                        break;
                }
            }

            return await base.SaveChangesAsync(cancellationToken);
        }
        public IQueryable<T> GetIncludingDeleted<T>() where T : BaseEntity
        {
            return Set<T>().IgnoreQueryFilters();
        }
    }
}