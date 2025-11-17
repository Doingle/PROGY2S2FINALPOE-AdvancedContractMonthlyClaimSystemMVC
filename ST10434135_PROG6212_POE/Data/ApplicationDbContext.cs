using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Models;

namespace ST10434135_PROG6212_POE.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        //setting up the database sets for User, Claim and Invoice entities
        public DbSet<User> Users { get; set; }
        public DbSet<Claim> Claims { get; set; }
        public DbSet<Invoice> Invoices { get; set; } 

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            //this block ensures that the Username and Email fields in the User entity are unique
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            //this block sets up a one to many relationship between User and Claim entities
            modelBuilder.Entity<Claim>()
                .HasOne<User>(c => c.Lecturer)
                .WithMany(u => u.Claims)
                .HasForeignKey(c => c.LecturerId)
                .OnDelete(DeleteBehavior.Cascade);

            //this block configures Invoice relationships
            modelBuilder.Entity<Invoice>()
                .HasOne<User>(i => i.Lecturer)
                .WithMany()
                .HasForeignKey(i => i.LecturerId)
                .OnDelete(DeleteBehavior.Restrict);

            //this block configures Invoice/Claims relationship
            modelBuilder.Entity<Claim>()
                .HasOne<Invoice>()
                .WithMany(i => i.Claims)
                .HasForeignKey(c => c.InvoiceNumber)
                .HasPrincipalKey(i => i.InvoiceNumber)
                .OnDelete(DeleteBehavior.SetNull);

            base.OnModelCreating(modelBuilder);
        }
    }
}
