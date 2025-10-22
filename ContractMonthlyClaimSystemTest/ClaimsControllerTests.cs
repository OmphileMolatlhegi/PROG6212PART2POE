using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using ContractMonthlyClaimSystem.Controllers;
using ContractMonthlyClaimSystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ContractMonthlyClaimSystem.Tests.Controllers
{
    public class ClaimsControllerTests
    {
        private ClaimsController _controller;
        private ITempDataDictionary _tempData;

        public ClaimsControllerTests()
        {
            _controller = new ClaimsController();
            _tempData = new TempDataDictionary(new DefaultHttpContext(), new TempDataProvider());
            _controller.TempData = _tempData;
        }

        [Fact]
        public void Index_ReturnsViewResult_WithAllNonDraftClaims()
        {
            // Act
            var result = _controller.Index();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<List<Claim>>(viewResult.Model);
            Assert.All(model, claim => Assert.NotEqual(ClaimStatus.Draft, claim.Status));
        }

        [Fact]
        public void MyClaims_ReturnsViewResult_WithFilteredClaims()
        {
            // Act
            var result = _controller.MyClaims();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<List<Claim>>(viewResult.Model);
            Assert.All(model, claim => Assert.Equal("Dr. Sarah Johnson", claim.LecturerName));
        }

        [Fact]
        public void MyClaims_WithStatusFilter_ReturnsFilteredClaims()
        {
            // Arrange
            var status = "Submitted";

            // Act
            var result = _controller.MyClaims(status);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<List<Claim>>(viewResult.Model);
            Assert.All(model, claim =>
            {
                Assert.Equal("Dr. Sarah Johnson", claim.LecturerName);
                Assert.Equal(ClaimStatus.Submitted, claim.Status);
            });
        }

        [Fact]
        public void Create_Get_ReturnsViewResult_WithDefaultClaimMonth()
        {
            // Act
            var result = _controller.Create();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<Claim>(viewResult.Model);
            Assert.Equal(DateTime.Now.ToString("yyyy-MM"), model.ClaimMonth);
            Assert.Null(model.Id);
        }

        [Fact]
        public async Task Create_Post_WithValidModel_AddsClaimAndRedirects()
        {
            // Arrange
            var claim = new Claim
            {
                ClaimMonth = "2023-11",
                HoursWorked = 80,
                HourlyRate = 95.50m,
                Description = "Test claim creation"
            };
            var files = new List<IFormFile>();

            // Act
            var result = await _controller.Create(claim, files);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirectResult.ActionName);
            Assert.True(_controller.TempData.ContainsKey("Success"));
            Assert.Equal("Claim submitted successfully!", _controller.TempData["Success"]);

            // Verify claim was added
            var myClaimsResult = _controller.MyClaims() as ViewResult;
            var myClaims = myClaimsResult.Model as List<Claim>;
            Assert.Contains(myClaims, c => c.Description == "Test claim creation");
        }

        [Fact]
        public async Task Create_Post_WithInvalidModel_ReturnsView()
        {
            // Arrange
            var claim = new Claim(); // Invalid - missing required fields
            var files = new List<IFormFile>();
            _controller.ModelState.AddModelError("HoursWorked", "Required");

            // Act
            var result = await _controller.Create(claim, files);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal(claim, viewResult.Model);
        }

        [Fact]
        public async Task Create_Post_WithFiles_AddsDocumentsToClaim()
        {
            // Arrange
            var claim = new Claim
            {
                ClaimMonth = "2023-11",
                HoursWorked = 80,
                HourlyRate = 95.50m,
                Description = "Test claim with files"
            };

            var mockFile = new TestFormFile("test.pdf", "application/pdf", 1024);
            var files = new List<IFormFile> { mockFile };

            // Act
            var result = await _controller.Create(claim, files);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);

            // Verify claim was created with documents
            var myClaimsResult = _controller.MyClaims() as ViewResult;
            var myClaims = myClaimsResult.Model as List<Claim>;
            var createdClaim = myClaims.First(c => c.Description == "Test claim with files");

            Assert.NotNull(createdClaim.SupportingDocuments);
            Assert.Single(createdClaim.SupportingDocuments);
            Assert.Equal("test.pdf", createdClaim.SupportingDocuments.First().OriginalFileName);
        }

        [Fact]
        public void SaveDraft_WithNewClaim_CreatesDraftClaim()
        {
            // Arrange
            var claim = new Claim
            {
                ClaimMonth = "2023-11",
                HoursWorked = 40,
                HourlyRate = 85.00m,
                Description = "Test draft claim"
            };

            // Act
            var result = _controller.SaveDraft(claim);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("MyClaims", redirectResult.ActionName);
            Assert.True(_controller.TempData.ContainsKey("Success"));

            // Verify draft was created
            var myClaimsResult = _controller.MyClaims() as ViewResult;
            var myClaims = myClaimsResult.Model as List<Claim>;
            var draftClaim = myClaims.First(c => c.Description == "Test draft claim" && c.Status == ClaimStatus.Draft);
            Assert.NotNull(draftClaim);
            Assert.NotNull(draftClaim.Id);
        }

        [Fact]
        public void SaveDraft_WithExistingClaim_UpdatesClaim()
        {
            // Arrange
            // First create a draft
            var originalClaim = new Claim
            {
                ClaimMonth = "2023-11",
                HoursWorked = 40,
                HourlyRate = 85.00m,
                Description = "Original description"
            };
            _controller.SaveDraft(originalClaim);

            // Get the created claim ID
            var myClaimsResult = _controller.MyClaims() as ViewResult;
            var myClaims = myClaimsResult.Model as List<Claim>;
            var createdClaim = myClaims.First(c => c.Description == "Original description");

            // Create updated claim with same ID
            var updatedClaim = new Claim
            {
                Id = createdClaim.Id,
                ClaimMonth = "2023-12",
                HoursWorked = 50,
                HourlyRate = 90.00m,
                Description = "Updated description"
            };

            // Act
            var result = _controller.SaveDraft(updatedClaim);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);

            // Verify claim was updated
            var updatedClaimsResult = _controller.MyClaims() as ViewResult;
            var updatedClaims = updatedClaimsResult.Model as List<Claim>;
            var finalClaim = updatedClaims.First(c => c.Id == createdClaim.Id);

            Assert.Equal("Updated description", finalClaim.Description);
            Assert.Equal(50, finalClaim.HoursWorked);
            Assert.Equal(90.00m, finalClaim.HourlyRate);
            Assert.Equal("2023-12", finalClaim.ClaimMonth);
        }

        [Fact]
        public void Details_WithValidId_ReturnsViewWithClaim()
        {
            // Arrange
            var claimId = "CL-2023-0087"; // From sample data

            // Act
            var result = _controller.Details(claimId);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<Claim>(viewResult.Model);
            Assert.Equal(claimId, model.Id);
        }

        [Fact]
        public void Details_WithInvalidId_ReturnsNotFound()
        {
            // Arrange
            var invalidId = "INVALID-ID";

            // Act
            var result = _controller.Details(invalidId);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public void Edit_Get_WithDraftClaim_ReturnsView()
        {
            // Arrange
            // First create a draft claim
            var draftClaim = new Claim
            {
                ClaimMonth = "2023-11",
                HoursWorked = 40,
                HourlyRate = 85.00m,
                Description = "Draft claim for edit test"
            };
            _controller.SaveDraft(draftClaim);

            var myClaimsResult = _controller.MyClaims() as ViewResult;
            var myClaims = myClaimsResult.Model as List<Claim>;
            var createdDraft = myClaims.First(c => c.Description == "Draft claim for edit test");

            // Act
            var result = _controller.Edit(createdDraft.Id);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<Claim>(viewResult.Model);
            Assert.Equal(createdDraft.Id, model.Id);
        }

        [Fact]
        public void Edit_Get_WithNonDraftClaim_RedirectsWithError()
        {
            // Arrange
            var submittedClaimId = "CL-2023-0088"; // From sample data - status is Submitted

            // Act
            var result = _controller.Edit(submittedClaimId);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("MyClaims", redirectResult.ActionName);
            Assert.True(_controller.TempData.ContainsKey("Error"));
        }

        [Fact]
        public void Edit_Post_WithValidModel_UpdatesClaim()
        {
            // Arrange
            // Create a draft first
            var originalClaim = new Claim
            {
                ClaimMonth = "2023-11",
                HoursWorked = 40,
                HourlyRate = 85.00m,
                Description = "Original for edit test"
            };
            _controller.SaveDraft(originalClaim);

            var myClaimsResult = _controller.MyClaims() as ViewResult;
            var myClaims = myClaimsResult.Model as List<Claim>;
            var createdClaim = myClaims.First(c => c.Description == "Original for edit test");

            var updatedClaim = new Claim
            {
                Id = createdClaim.Id,
                ClaimMonth = "2023-12",
                HoursWorked = 45,
                HourlyRate = 88.00m,
                Description = "Updated via edit"
            };

            // Act
            var result = _controller.Edit(createdClaim.Id, updatedClaim);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("MyClaims", redirectResult.ActionName);
            Assert.True(_controller.TempData.ContainsKey("Success"));

            // Verify the update
            var updatedClaimsResult = _controller.MyClaims() as ViewResult;
            var updatedClaims = updatedClaimsResult.Model as List<Claim>;
            var finalClaim = updatedClaims.First(c => c.Id == createdClaim.Id);

            Assert.Equal("Updated via edit", finalClaim.Description);
            Assert.Equal(45, finalClaim.HoursWorked);
            Assert.Equal(88.00m, finalClaim.HourlyRate);
        }

        [Fact]
        public void SubmitDraft_WithValidId_ChangesStatusToSubmitted()
        {
            // Arrange
            // Create a draft
            var draftClaim = new Claim
            {
                ClaimMonth = "2023-11",
                HoursWorked = 40,
                HourlyRate = 85.00m,
                Description = "Draft to submit"
            };
            _controller.SaveDraft(draftClaim);

            var myClaimsResult = _controller.MyClaims() as ViewResult;
            var myClaims = myClaimsResult.Model as List<Claim>;
            var createdDraft = myClaims.First(c => c.Description == "Draft to submit");

            // Act
            var result = _controller.SubmitDraft(createdDraft.Id);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("MyClaims", redirectResult.ActionName);
            Assert.True(_controller.TempData.ContainsKey("Success"));

            // Verify status changed
            var submittedClaimsResult = _controller.MyClaims() as ViewResult;
            var submittedClaims = submittedClaimsResult.Model as List<Claim>;
            var submittedClaim = submittedClaims.First(c => c.Id == createdDraft.Id);

            Assert.Equal(ClaimStatus.Submitted, submittedClaim.Status);
            Assert.NotNull(submittedClaim.SubmittedDate);
        }

        [Fact]
        public void SubmitDraft_WithInvalidId_ReturnsNotFound()
        {
            // Arrange
            var invalidId = "INVALID-ID";

            // Act
            var result = _controller.SubmitDraft(invalidId);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public void Error_ReturnsErrorView()
        {
            // Act
            var result = _controller.Error();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.IsType<ErrorViewModel>(viewResult.Model);
        }
    }

    // Helper class for testing file uploads
    public class TestFormFile : IFormFile
    {
        private readonly string _fileName;
        private readonly string _contentType;
        private readonly long _length;
        private readonly Stream _stream;

        public TestFormFile(string fileName, string contentType, long length)
        {
            _fileName = fileName;
            _contentType = contentType;
            _length = length;
            _stream = new MemoryStream(new byte[length]);
        }

        public string ContentType => _contentType;
        public string ContentDisposition => null;
        public IHeaderDictionary Headers => new HeaderDictionary();
        public long Length => _length;
        public string Name => "supportingDocuments";
        public string FileName => _fileName;

        public void CopyTo(Stream target)
        {
            _stream.CopyTo(target);
        }

        public Task CopyToAsync(Stream target, CancellationToken cancellationToken = default)
        {
            return _stream.CopyToAsync(target, 81920, cancellationToken);
        }

        public Stream OpenReadStream()
        {
            return _stream;
        }
    }

    // Mock TempDataProvider for testing
    public class TempDataProvider : ITempDataProvider
    {
        private readonly Dictionary<string, object> _tempData = new Dictionary<string, object>();

        public IDictionary<string, object> LoadTempData(HttpContext context)
        {
            return _tempData;
        }

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
            _tempData.Clear();
            if (values != null)
            {
                foreach (var item in values)
                {
                    _tempData[item.Key] = item.Value;
                }
            }
        }
    }
}