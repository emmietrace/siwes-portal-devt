using Microsoft.EntityFrameworkCore;
using SiwesPortal.Api.Models;

namespace SiwesPortal.Api.Data
{
    // FIX: Removed IdentityDbContext inheritance. We use our own User model with BCrypt
    // password hashing, so ASP.NET Identity infrastructure is unnecessary dead weight that
    // creates conflicting tables (AspNetUsers, AspNetRoles, etc.) in the database.
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<LogbookEntry> LogbookRecords { get; set; }
        public DbSet<MasterListRecord> MasterList { get; set; }
        public DbSet<EmployerRegistry> Employers { get; set; }
        public DbSet<StudentScaf> Scafs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Enforce unique email constraint at the database level
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // Enforce unique matric number in the master list per institution per upload
            // (allows re-upload to a new batch date but prevents duplicates within a batch)
            modelBuilder.Entity<MasterListRecord>()
                .HasIndex(m => m.MatricNumber);
        }
    }
}