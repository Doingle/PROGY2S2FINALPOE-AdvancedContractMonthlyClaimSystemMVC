using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace ST10434135_PROG6212_POE.Models
{
    public class Lecturer
    {
        [Key]
        public int LecturerId { get; set; }
            
        [Required]
        public string Name { get; set; }

        [Range(0, double.MaxValue)]
        public decimal HourlyRate { get; set; } = 350m;

        // Navigation property
        public ICollection<Claim> Claims { get; set; }
    }
}
