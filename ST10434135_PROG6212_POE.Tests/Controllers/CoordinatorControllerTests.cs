using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using ST10434135_PROG6212_POE.Controllers;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Models;
using Xunit;

namespace ST10434135_PROG6212_POE.Tests.Controllers
{
    public class CoordinatorControllerTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly CoordinatorController _controller;

        public CoordinatorControllerTests()
        {
            //setup test database
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            
            // setup tempdata for controller
            var tempData = new TempDataDictionary(
                new DefaultHttpContext(), 
                Mock.Of<ITempDataProvider>()
            );

            _controller = new CoordinatorController(_context)
            {
                TempData = tempData
            };
        }

        //-------------------------------------------------------------------------------------------------------
        //this test verifies coordinator claim approval workflow by checking status change
        [Fact]
        public async Task ApproveClaim_ValidId_UpdatesStatusToPending()
        {
            // create test claim
            var claim = new Claim
            {
                ClaimId = 1,
                Status = "Submitted",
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

            //verify json response and status update
            var jsonResult = Assert.IsType<JsonResult>(result);
            var jsonElement = JsonSerializer.Deserialize<JsonElement>(
                JsonSerializer.Serialize(jsonResult.Value)
            );
            Assert.True(jsonElement.GetProperty("success").GetBoolean());

            var updatedClaim = await _context.Claims.FindAsync(1);
            Assert.Equal("Pending", updatedClaim.Status);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test validates claim rejection process and comment storage
        [Fact]
        public async Task CoordinatorRejectClaim_ValidInput_UpdatesClaimAndRedirects()
        {
            //setup test claim
            var claim = new Claim
            {
                ClaimId = 1,
                Status = "Submitted",
                LecturerId = 1,
                Subject = "Test Subject",
                HoursWorked = 10,
                Comments = "Initial Comments",
                SupportingDocPath = "/uploads/test.pdf",
                Total = 3500M,
                DateSubmitted = DateTime.Now
            };
            _context.Claims.Add(claim);
            await _context.SaveChangesAsync();

            //perform rejection with reason
            var result = await _controller.CoordinatorRejectClaim(1, "Missing Documentation", "Please attach required documents");

            //verify redirect and status update
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ClaimReview", redirectResult.ActionName);

            var updatedClaim = await _context.Claims.FindAsync(1);
            Assert.Equal("Rejected", updatedClaim.Status);
            Assert.Contains("Missing Documentation", updatedClaim.Comments);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test ensures claims are displayed in correct date order
        [Fact]
        public async Task ClaimReview_ReturnsAllClaimsInOrder()
        {
            //create test lecturer
            var lecturer = new Lecturer
            {
                Name = "Test Lecturer",
                HourlyRate = 350M
            };
            _context.Lecturers.Add(lecturer);
            await _context.SaveChangesAsync();

            //create test claims with different dates
            var claims = new List<Claim>
            {
                new Claim 
                { 
                    DateSubmitted = DateTime.Now.AddDays(-1),
                    Subject = "Test Subject 1",
                    HoursWorked = 10,
                    Comments = "Test Comments 1",
                    SupportingDocPath = "/uploads/test1.pdf",
                    LecturerId = lecturer.LecturerId,
                    Status = "Submitted",
                    Total = 3500M
                },
                new Claim 
                { 
                    DateSubmitted = DateTime.Now,
                    Subject = "Test Subject 2",
                    HoursWorked = 8,
                    Comments = "Test Comments 2",
                    SupportingDocPath = "/uploads/test2.pdf",
                    LecturerId = lecturer.LecturerId,
                    Status = "Submitted",
                    Total = 2800M
                }
            };

            await _context.Claims.AddRangeAsync(claims);
            await _context.SaveChangesAsync();

            //retrieve claims through controller
            var result = await _controller.ClaimReview();

            //verify ordering and count
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<IEnumerable<Claim>>(viewResult.Model);
            var modelList = model.ToList();
            Assert.Equal(2, modelList.Count);
            Assert.Equal(claims[1].DateSubmitted.Date, modelList.First().DateSubmitted.Date);
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }
    }
}

//----------------------------------------------------------------------EOF----------------------------------------------------------------------