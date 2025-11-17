using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Models;

namespace ST10434135_PROG6212_POE.Services
{
    //-------------------------------------------------------------------------------------------------------
    //invoice service for automatic invoice generation from approved claims
    public class InvoiceService
    {
        private readonly ApplicationDbContext _context;

        //-------------------------------------------------------------------------------------------------------
        //constructor initializes invoice service with database context
        public InvoiceService(ApplicationDbContext context)
        {
            _context = context;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method generates invoices for all approved claims by lecturer
        public async Task<List<Invoice>> GenerateInvoicesAsync(DateTime periodStart, DateTime periodEnd)
        {
            var invoices = new List<Invoice>();

            // Get all approved claims within the period grouped by lecturer
            var approvedClaims = await _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.Status == "Approved" && 
                           c.DateSubmitted >= periodStart && 
                           c.DateSubmitted <= periodEnd)
                .GroupBy(c => c.LecturerId)
                .ToListAsync();

            foreach (var lecturerClaims in approvedClaims)
            {
                var claims = lecturerClaims.ToList();
                var lecturer = claims.First().Lecturer;

                var invoice = new Invoice
                {
                    InvoiceNumber = GenerateInvoiceNumber(),
                    LecturerId = lecturer.UserId,
                    Lecturer = lecturer,
                    InvoiceDate = DateTime.Now,
                    PeriodStart = periodStart,
                    PeriodEnd = periodEnd,
                    TotalAmount = claims.Sum(c => c.Total),
                    TotalHours = claims.Sum(c => c.HoursWorked),
                    Claims = claims
                };

                // Update claims with invoice number
                foreach (var claim in claims)
                {
                    claim.InvoiceNumber = invoice.InvoiceNumber;
                }

                _context.Invoices.Add(invoice);
                invoices.Add(invoice);
            }

            await _context.SaveChangesAsync();
            return invoices;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method generates a unique invoice number
        private string GenerateInvoiceNumber()
        {
            return $"INV-{DateTime.Now:yyyyMM}-{Guid.NewGuid().ToString()[..8].ToUpper()}";
        }

        //-------------------------------------------------------------------------------------------------------
        //this method gets all invoices with pagination
        public async Task<List<Invoice>> GetInvoicesAsync()
        {
            return await _context.Invoices
                .Include(i => i.Lecturer)
                .Include(i => i.Claims)
                .OrderByDescending(i => i.InvoiceDate)
                .ToListAsync();
        }

        //-------------------------------------------------------------------------------------------------------
        //this method gets invoice details by ID
        public async Task<Invoice?> GetInvoiceByIdAsync(int invoiceId)
        {
            return await _context.Invoices
                .Include(i => i.Lecturer)
                .Include(i => i.Claims)
                .FirstOrDefaultAsync(i => i.InvoiceId == invoiceId);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method marks claims as paid and updates payment date
        public async Task<bool> ProcessPaymentAsync(List<int> claimIds)
        {
            var claims = await _context.Claims
                .Where(c => claimIds.Contains(c.ClaimId) && c.Status == "Approved")
                .ToListAsync();

            if (!claims.Any())
                return false;

            foreach (var claim in claims)
            {
                claim.Status = "Paid";
                claim.DatePaid = DateTime.Now;
            }

            await _context.SaveChangesAsync();
            return true;
        }
    }
}

//----------------------------------------------------------------------EOF----------------------------------------------------------------------