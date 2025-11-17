using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ST10434135_PROG6212_POE.Models
{
    public class Invoice
    {
        [Key]
        public int InvoiceId { get; set; }

        [Required]
        public string InvoiceNumber { get; set; } = string.Empty;

        [Required]
        public int LecturerId { get; set; }

        [ForeignKey("LecturerId")]
        public User? Lecturer { get; set; }

        [Required]
        public DateTime InvoiceDate { get; set; } = DateTime.Now;

        [Required]
        public DateTime PeriodStart { get; set; }

        [Required]
        public DateTime PeriodEnd { get; set; }

        [Required]
        public decimal TotalAmount { get; set; }

        [Required]
        public int TotalHours { get; set; }

        public string Status { get; set; } = "Generated"; 

        public string? Notes { get; set; }

        //navigation for claims included in invoices
        public List<Claim> Claims { get; set; } = new List<Claim>();
    }
}