using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Models;
using System.Collections.Generic;

namespace ST10434135_PROG6212_POE.Data
{
    //provides the database context for the application, managing entity sets for Lecturers and Claims

    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Lecturer> Lecturers { get; set; }
        public DbSet<Claim> Claims { get; set; }
    }
}
