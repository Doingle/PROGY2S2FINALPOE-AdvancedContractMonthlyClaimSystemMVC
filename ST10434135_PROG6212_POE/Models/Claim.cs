using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ST10434135_PROG6212_POE.Models
{
    //claim model representing a lecturer's claim for hours worked - tracks claim details and status accross the application
    public class Claim
    {
        [Key]
        public int ClaimId { get; set; }

        [Required]
        public int LecturerId { get; set; }

        [ForeignKey("LecturerId")]
        public Lecturer Lecturer { get; set; }

        [Required]
        [Range(1, 200)]
        public int HoursWorked { get; set; }

        [Required]
        public string Subject { get; set; }

        [Required]
        public decimal Total { get; set; }

        [Required]
        public string Status { get; set; } = "Submitted"; 

        public string Comments { get; set; }

        public string SupportingDocPath { get; set; }

        public DateTime DateSubmitted { get; set; } = DateTime.Now;
    }
}
