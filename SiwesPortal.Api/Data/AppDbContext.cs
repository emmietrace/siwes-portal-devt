using Microsoft.EntityFrameworkCore;
using SiwesPortal.Api.Models;

namespace SiwesPortal.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // ── Core tables ───────────────────────────────────────────────────────
        public DbSet<User> Users { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<MasterListRecord> MasterList { get; set; }
        public DbSet<EmployerRegistry> Employers { get; set; }
        public DbSet<StudentScaf> Scafs { get; set; }
        public DbSet<LogbookEntry> LogbookRecords { get; set; }

        // ── New tables ────────────────────────────────────────────────────────
        public DbSet<Form8> Form8Records { get; set; }
        public DbSet<PaymentBatch> PaymentBatches { get; set; }
        public DbSet<PaymentBatchItem> PaymentBatchItems { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Unique email — enforced at DB level
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // One student can only have one Form 8 per SCAF
            modelBuilder.Entity<Form8>()
                .HasIndex(f => f.ScafId)
                .IsUnique();

            // PaymentBatch → PaymentBatchItems (one-to-many)
            modelBuilder.Entity<PaymentBatch>()
                .HasMany(b => b.Items)
                .WithOne(i => i.Batch)
                .HasForeignKey(i => i.PaymentBatchId)
                .OnDelete(DeleteBehavior.Cascade);

            // BatchReference must be unique across batches
            modelBuilder.Entity<PaymentBatch>()
                .HasIndex(b => b.BatchReference)
                .IsUnique();

            // Decimal precision for financial columns
            modelBuilder.Entity<PaymentBatch>()
                .Property(b => b.TotalAmount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<PaymentBatchItem>()
                .Property(i => i.Amount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Form8>()
                .Property(f => f.OverallScore)
                .HasPrecision(4, 2);
        }
    }
}