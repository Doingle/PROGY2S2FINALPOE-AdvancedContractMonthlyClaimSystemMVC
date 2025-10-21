using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using ST10434135_PROG6212_POE.Controllers;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Models;
using System.Text.Json;
using Xunit;

namespace ST10434135_PROG6212_POE.Tests.Controllers
{
    public class ManagerControllerTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly ManagerController _controller;

        public ManagerControllerTests()
        {
            //setup test database
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            
            //setup tempdata for controller
            var tempData = new TempDataDictionary(
                new DefaultHttpContext(), 
                Mock.Of<ITempDataProvider>()
            );

            _controller = new ManagerController(_context)
            {
                TempData = tempData
            };
        }

        //-------------------------------------------------------------------------------------------------------
        //this test validates manager claim approval process and status update
        [Fact]
        public async Task ApproveClaim_ValidId_UpdatesStatusAndReturnsSuccess()
        {
            //create test claim with pending status
            var claim = new Claim
            {
                ClaimId = 1,
                Status = "Pending",
                LecturerId = 1,
                Subject = "Test Subject",
                HoursWorked = 10,
                Comments = "Test Comments",
                SupportingDocPath = "/uploads/test.pdf",
                Total = 3500M,
                DateSubmitted = DateTime.Now
            };
            _context.Claims.Add(claim);
            await _context.SaveChangesAsync();

            //perform approval action
            var result = await _controller.ApproveClaim(1);

            //verify json response and approved status
            var jsonResult = Assert.IsType<JsonResult>(result);
            var jsonElement = JsonSerializer.Deserialize<JsonElement>(
                JsonSerializer.Serialize(jsonResult.Value)
            );
            Assert.True(jsonElement.GetProperty("success").GetBoolean());

            var updatedClaim = await _context.Claims.FindAsync(1);
            Assert.Equal("Approved", updatedClaim.Status);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test checks rejection workflow with valid input data
        [Fact]
        public async Task ManagerRejectClaim_ValidInput_UpdatesClaimAndRedirects()
        {
            //setup pending claim for rejection
            var claim = new Claim
            {
                ClaimId = 1,
                Status = "Pending",
                LecturerId = 1,
                Subject = "Test Subject",
                HoursWorked = 10,
                Comments = "Initial Comments", // Add required field
                SupportingDocPath = "/uploads/test.pdf", // Add required field
                Total = 3500M,
                DateSubmitted = DateTime.Now
            };
            _context.Claims.Add(claim);
            await _context.SaveChangesAsync();

            //execute rejection with reason
            var result = await _controller.ManagerRejectClaim(1, "Invalid Hours", "Please review");

            //verify rejection outcome
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ClaimReview", redirectResult.ActionName);

            var updatedClaim = await _context.Claims.FindAsync(1);
            Assert.Equal("Rejected", updatedClaim.Status);
            Assert.Contains("Invalid Hours", updatedClaim.Comments);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test ensures proper validation when rejection reason is missing
        [Fact]
        public async Task ManagerRejectClaim_MissingReason_ShowsValidationError()
        {
            //setup claim for rejection test
            var claim = new Claim
            {
                ClaimId = 1,
                Status = "Pending",
                LecturerId = 1,
                Subject = "Test Subject",
                HoursWorked = 10,
                Comments = "Test Comments",
                SupportingDocPath = "/uploads/test.pdf",
                Total = 3500M,
                DateSubmitted = DateTime.Now
            };
            _context.Claims.Add(claim);
            await _context.SaveChangesAsync();

            //attempt rejection without reason
            var result = await _controller.ManagerRejectClaim(1, "", "Some comments");

            //verify error handling
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ClaimReview", redirectResult.ActionName);
            // Update the assertion to match the actual error message format
            Assert.Equal("A reason must be selected to reject the claim.", _controller.TempData["Error"]);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test verifies handling of invalid claim ids during rejection
        [Fact]
        public async Task ManagerRejectClaim_InvalidClaimId_ShowsErrorMessage()
        {
            //attempt rejection with invalid id
            var result = await _controller.ManagerRejectClaim(999, "Invalid Hours", "Test comments");

            //verify not found response
            Assert.IsType<NotFoundResult>(result);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test validates dashboard statistics calculation
        [Fact]
        public async Task Dashboard_DisplaysCorrectStatistics()
        {
            //setup test claims with various statuses
            var currentDate = DateTime.Now;
            var claims = new List<Claim>
            {
                new Claim 
                { 
                    Status = "Approved", 
                    DateSubmitted = currentDate,
                    Subject = "Test Subject 1",
                    HoursWorked = 10,
                    Comments = "Test Comments 1",
                    SupportingDocPath = "/uploads/test1.pdf",
                    LecturerId = 1,
                    Total = 3500M
                },
                new Claim 
                { 
                    Status = "Rejected", 
                    DateSubmitted = currentDate,
                    Subject = "Test Subject 2",
                    HoursWorked = 8,
                    Comments = "Test Comments 2",
                    SupportingDocPath = "/uploads/test2.pdf",
                    LecturerId = 1,
                    Total = 2800M
                },
                new Claim 
                { 
                    Status = "Pending", 
                    DateSubmitted = currentDate,
                    Subject = "Test Subject 3",
                    HoursWorked = 5,
                    Comments = "Test Comments 3",
                    SupportingDocPath = "/uploads/test3.pdf",
                    LecturerId = 1,
                    Total = 1750M
                }
            };
            await _context.Claims.AddRangeAsync(claims);
            await _context.SaveChangesAsync();

            //retrieve dashboard data
            var result = await _controller.Dashboard();

            //verify statistics calculations
            Assert.Equal(2, _controller.ViewBag.ProcessedClaims); // Approved + Rejected
            Assert.Equal(1, _controller.ViewBag.PendingClaims);
            Assert.Equal(3, _controller.ViewBag.TotalClaims);
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }
    }
}
//----------------------------------------------------------------------EOF----------------------------------------------------------------------