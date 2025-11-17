using System.ComponentModel.DataAnnotations;

namespace ST10434135_PROG6212_POE.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required]
        [StringLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public UserRole Role { get; set; }

        [Range(0, double.MaxValue)]
        public decimal HourlyRate { get; set; } = 350m;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        //this collection holds the claims associated with the user who is logged in as a lecturer
        public ICollection<Claim> Claims { get; set; } = new List<Claim>();
    }

    //this enum defines the different roles a user can have in the system
    public enum UserRole
    {
        Lecturer,
        Coordinator,
        Manager,
        HR
    }
}