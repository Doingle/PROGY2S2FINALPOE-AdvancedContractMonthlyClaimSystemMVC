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
    public class LecturerControllerTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly LecturerController _controller;

        public LecturerControllerTests()
        {
            //setup test database
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);

            //setup mock session for authentication
            var session = new Mock<ISession>();
            var httpContext = new Mock<HttpContext>();
            httpContext.Setup(x => x.Session).Returns(session.Object);
            session.Setup(x => x.GetInt32("UserId")).Returns(1);
            session.Setup(x => x.GetString("UserName")).Returns("Test Lecturer");

            //setup tempdata for controller
            var tempData = new TempDataDictionary(
                new DefaultHttpContext(), 
                Mock.Of<ITempDataProvider>()
            );

            //initialize controller with test context
            _controller = new LecturerController(_context)
            {
                TempData = tempData,
                ControllerContext = new ControllerContext()
                {
                    HttpContext = httpContext.Object
                }
            };

            SetupTestData();
        }

        private void SetupTestData()
        {
            _context.Database.EnsureDeleted();
            _context.Database.EnsureCreated();

            // Create a test user (lecturer) since we now use the User model
            var testUser = new User
            {
                UserId = 1,
                Username = "testlecturer",
                FullName = "Test Lecturer",
                Email = "test@university.com",
                Role = UserRole.Lecturer,
                HourlyRate = 350M,
                PasswordHash = "hashedpassword",
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            _context.Users.Add(testUser);
            _context.SaveChanges();
        }

        //-------------------------------------------------------------------------------------------------------
        //this test confirms dashboard view returns successfully with user authentication
        [Fact]
        public async Task Dashboard_ReturnsViewResult()
        {
            //retrieve dashboard view
            var result = await _controller.Dashboard();

            //verify view response
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.NotNull(viewResult);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test verifies dashboard redirects when user not found
        [Fact]
        public async Task Dashboard_UserNotFound_RedirectsToLogin()
        {
            //setup mock session with invalid user ID
            var session = new Mock<ISession>();
            var httpContext = new Mock<HttpContext>();
            httpContext.Setup(x => x.Session).Returns(session.Object);
            session.Setup(x => x.GetInt32("UserId")).Returns(999); // Non-existent user

            _controller.ControllerContext = new ControllerContext()
            {
                HttpContext = httpContext.Object
            };

            //retrieve dashboard view
            var result = await _controller.Dashboard();

            //verify redirect to login
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Login", redirectResult.ActionName);
            Assert.Equal("UserAccount", redirectResult.ControllerName);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test verifies successful claim creation with valid inputs
        [Fact]
        public async Task CreateClaim_ValidInput_CreatesNewClaim()
        {
            //setup valid claim data
            int hours = 10;
            string subject = "Test Subject";
            var mockFile = new Mock<IFormFile>();
            string comments = "Test comments";

            //create the claim
            var result = await _controller.CreateClaim(hours, subject, mockFile.Object, comments);

            //verify claim creation
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ClaimHistory", redirectResult.ActionName);

            var claim = await _context.Claims.FirstOrDefaultAsync();
            Assert.NotNull(claim);
            Assert.Equal(hours, claim.HoursWorked);
            Assert.Equal(subject, claim.Subject);
            Assert.Equal(3500M, claim.Total); // 10 hours * R350 hourly rate
            Assert.Equal(1, claim.LecturerId); // Should match test user ID
        }

        //-------------------------------------------------------------------------------------------------------
        //this test checks error handling when user session is invalid
        [Fact]
        public async Task CreateClaim_InvalidSession_ReturnsRedirectToLogin()
        {
            //setup invalid session
            var session = new Mock<ISession>();
            var httpContext = new Mock<HttpContext>();
            httpContext.Setup(x => x.Session).Returns(session.Object);
            session.Setup(x => x.GetInt32("UserId")).Returns((int?)null);

            _controller.ControllerContext = new ControllerContext()
            {
                HttpContext = httpContext.Object
            };

            //attempt claim creation
            var result = await _controller.CreateClaim(10, "Test Subject", null, "Test comments");

            //verify error handling
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Login", redirectResult.ActionName);
            Assert.Equal("UserAccount", redirectResult.ControllerName);
            Assert.Equal("User not found. Please log in again.", _controller.TempData["Error"]);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test checks error handling when user is not found in database
        [Fact]
        public async Task CreateClaim_UserNotFound_ReturnsRedirectToLogin()
        {
            //setup session with non-existent user
            var session = new Mock<ISession>();
            var httpContext = new Mock<HttpContext>();
            httpContext.Setup(x => x.Session).Returns(session.Object);
            session.Setup(x => x.GetInt32("UserId")).Returns(999);

            _controller.ControllerContext = new ControllerContext()
            {
                HttpContext = httpContext.Object
            };

            //attempt claim creation
            var result = await _controller.CreateClaim(10, "Test Subject", null, "Test comments");

            //verify error handling
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Login", redirectResult.ActionName);
            Assert.Equal("UserAccount", redirectResult.ControllerName);
            Assert.Equal("User not found. Please log in again.", _controller.TempData["Error"]);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test validates error handling for invalid file types during claim submission
        [Fact]
        public async Task CreateClaim_InvalidFileType_ShowsErrorMessage()
        {
            //setup invalid file type
            var mockFile = new Mock<IFormFile>();
            mockFile.Setup(f => f.FileName).Returns("test.txt");
            mockFile.Setup(f => f.Length).Returns(1024);

            //attempt claim creation with invalid file
            var result = await _controller.CreateClaim(10, "Test Subject", mockFile.Object, "Test comments");

            //verify error response
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ClaimHistory", redirectResult.ActionName);
            Assert.Equal("Invalid file type. Please upload a valid document.", _controller.TempData["Error"]);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test ensures proper handling of files exceeding size limit
        [Fact]
        public async Task CreateClaim_FileTooLarge_ShowsErrorMessage()
        {
            //setup oversized file mock
            var mockFile = new Mock<IFormFile>();
            mockFile.Setup(f => f.FileName).Returns("test.pdf");
            mockFile.Setup(f => f.Length).Returns(6 * 1024 * 1024); // 6MB exceeds limit

            //attempt claim creation with large file
            var result = await _controller.CreateClaim(10, "Test Subject", mockFile.Object, "Test comments");

            //verify size limit enforcement
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ClaimHistory", redirectResult.ActionName);
            Assert.Equal("File size must be less than 5MB.", _controller.TempData["Error"]);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test checks validation of empty subject field
        [Fact]
        public async Task CreateClaim_MissingSubject_ShowsValidationError()
        {
            //attempt claim creation without subject
            var result = await _controller.CreateClaim(10, "", null, "Test comments");

            //verify subject validation
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ClaimHistory", redirectResult.ActionName);
            Assert.Equal("Subject is required.", _controller.TempData["Error"]);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test verifies claim history returns user's claims only
        [Fact]
        public async Task ClaimHistory_ReturnsUserClaimsOnly()
        {
            //create additional test user
            var testUser2 = new User
            {
                UserId = 2,
                Username = "testlecturer2",
                FullName = "Test Lecturer 2",
                Email = "test2@university.com",
                Role = UserRole.Lecturer,
                HourlyRate = 400M,
                PasswordHash = "hashedpassword",
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            _context.Users.Add(testUser2);

            //create claims for both users
            var claim1 = new Claim
            {
                LecturerId = 1,
                Subject = "User 1 Claim",
                HoursWorked = 5,
                Total = 1750M,
                Status = "Submitted",
                Comments = "Test",
                SupportingDocPath = "/uploads/test.pdf",
                DateSubmitted = DateTime.Now
            };

            var claim2 = new Claim
            {
                LecturerId = 2,
                Subject = "User 2 Claim",
                HoursWorked = 8,
                Total = 3200M,
                Status = "Submitted",
                Comments = "Test",
                SupportingDocPath = "/uploads/test.pdf",
                DateSubmitted = DateTime.Now
            };

            _context.Claims.AddRange(claim1, claim2);
            await _context.SaveChangesAsync();

            //get claim history
            var result = await _controller.ClaimHistory();

            //verify only user 1's claims are returned
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<IEnumerable<Claim>>(viewResult.Model);
            var claims = model.ToList();

            Assert.Single(claims);
            Assert.Equal("User 1 Claim", claims.First().Subject);
            Assert.Equal(1, claims.First().LecturerId);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test verifies rejection review shows only user's rejected claims
        [Fact]
        public async Task LecturerReviewRejection_ValidRejectedClaim_ReturnsView()
        {
            //create rejected claim for test user
            var rejectedClaim = new Claim
            {
                ClaimId = 1,
                LecturerId = 1,
                Subject = "Rejected Claim",
                HoursWorked = 10,
                Total = 3500M,
                Status = "Rejected",
                Comments = "Insufficient documentation provided",
                SupportingDocPath = "/uploads/test.pdf",
                DateSubmitted = DateTime.Now
            };

            _context.Claims.Add(rejectedClaim);
            await _context.SaveChangesAsync();

            //review the rejection
            var result = await _controller.LecturerReviewRejection(1);

            //verify view is returned with correct claim
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<Claim>(viewResult.Model);
            Assert.Equal("Rejected Claim", model.Subject);
            Assert.Equal("Rejected", model.Status);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test verifies rejection review returns not found for other users' claims
        [Fact]
        public async Task LecturerReviewRejection_OtherUsersClaim_ReturnsNotFound()
        {
            //create claim for different user
            var otherUserClaim = new Claim
            {
                ClaimId = 1,
                LecturerId = 999, // Different user
                Subject = "Other User Claim",
                HoursWorked = 10,
                Total = 3500M,
                Status = "Rejected",
                Comments = "Test",
                SupportingDocPath = "/uploads/test.pdf",
                DateSubmitted = DateTime.Now
            };

            _context.Claims.Add(otherUserClaim);
            await _context.SaveChangesAsync();

            //attempt to review other user's rejection
            var result = await _controller.LecturerReviewRejection(1);

            //verify not found response
            Assert.IsType<NotFoundResult>(result);
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }
    }
}
//----------------------------------------------------------------------EOF----------------------------------------------------------------------