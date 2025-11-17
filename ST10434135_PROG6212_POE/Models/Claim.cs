using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ST10434135_PROG6212_POE.Models
{
    public class Claim
    {
        [Key]
        public int ClaimId { get; set; }

        [Required]
        public int LecturerId { get; set; }

        [ForeignKey("LecturerId")]
        public User? Lecturer { get; set; }

        [Required]
        [Range(1, 200)]
        public int HoursWorked { get; set; }

        [Required]
        public string Subject { get; set; } = string.Empty;

        [Required]
        public decimal Total { get; set; }

        [Required]
        public string Status { get; set; } = "Submitted";

        public string Comments { get; set; } = string.Empty;

        public string SupportingDocPath { get; set; } = string.Empty;

        public DateTime DateSubmitted { get; set; } = DateTime.Now;

        public DateTime? DatePaid { get; set; }

        public string? InvoiceNumber { get; set; }
    }
}
