using Microsoft.AspNetCore.Mvc;
using ContractMonthlyClaimSystem.Controllers;
using ContractMonthlyClaimSystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace ContractMonthlyClaimSystem.Tests.Controllers
{
    public class HomeControllerTests
    {
        private HomeController _controller;

        public HomeControllerTests()
        {
            _controller = new HomeController(null); // Logger is not used in current implementation
        }

        [Fact]
        public void Index_ReturnsViewResult_WithDashboardViewModel()
        {
            // Act
            var result = _controller.Index();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

            // Verify dashboard data
            Assert.Equal(5, model.PendingClaimsCount);
            Assert.Equal(12, model.ApprovedClaimsCount);
            Assert.Equal(3, model.AttentionRequiredCount);
            Assert.Equal(42560, model.TotalValue);

            // Verify recent claims
            Assert.NotNull(model.RecentClaims);
            Assert.Equal(3, model.RecentClaims.Count);

            // Verify notifications
            Assert.NotNull(model.Notifications);
            Assert.Equal(3, model.Notifications.Count);
        }

        [Fact]
        public void Index_RecentClaims_HasCorrectData()
        {
            // Act
            var result = _controller.Index();
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

            // Assert recent claims data
            var recentClaims = model.RecentClaims;

            var firstClaim = recentClaims[0];
            Assert.Equal("CL-2023-0087", firstClaim.Id);
            Assert.Equal("Dr. Sarah Johnson", firstClaim.LecturerName);
            Assert.Equal(75, firstClaim.HoursWorked);
            Assert.Equal(89.75m, firstClaim.HourlyRate);
            Assert.Equal(ClaimStatus.Approved, firstClaim.Status);

            var secondClaim = recentClaims[1];
            Assert.Equal("CL-2023-0088", secondClaim.Id);
            Assert.Equal("Prof. Michael Brown", secondClaim.LecturerName);
            Assert.Equal(ClaimStatus.Submitted, secondClaim.Status);

            var thirdClaim = recentClaims[2];
            Assert.Equal("CL-2023-0089", thirdClaim.Id);
            Assert.Equal(ClaimStatus.Rejected, thirdClaim.Status);
        }

        [Fact]
        public void Index_Notifications_HasCorrectData()
        {
            // Act
            var result = _controller.Index();
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

            // Assert notifications data
            var notifications = model.Notifications;

            var warningNotification = notifications[0];
            Assert.Equal(NotificationType.Warning, warningNotification.Type);
            Assert.Equal("Attention Required", warningNotification.Title);
            Assert.Equal("3 claims require your approval", warningNotification.Message);

            var infoNotification = notifications[1];
            Assert.Equal(NotificationType.Info, infoNotification.Type);
            Assert.Equal("System Maintenance", infoNotification.Title);

            var successNotification = notifications[2];
            Assert.Equal(NotificationType.Success, successNotification.Type);
            Assert.Equal("Claim Approved", successNotification.Title);
        }

        [Fact]
        public void Privacy_ReturnsViewResult()
        {
            // Act
            var result = _controller.Privacy();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Null(viewResult.Model); // Privacy view typically has no model
        }

        [Fact]
        public void Error_ReturnsViewResult_WithErrorViewModel()
        {
            // Act
            var result = _controller.Error();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<ErrorViewModel>(viewResult.Model);
            Assert.NotNull(model.RequestId);
        }

        [Fact]
        public void GetRecentClaims_ReturnsCorrectList()
        {
            // This tests the private method indirectly through Index action
            // Act
            var result = _controller.Index();
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

            // Assert
            Assert.NotNull(model.RecentClaims);
            Assert.Equal(3, model.RecentClaims.Count);
            Assert.Contains(model.RecentClaims, c => c.LecturerName == "Dr. Sarah Johnson");
            Assert.Contains(model.RecentClaims, c => c.LecturerName == "Prof. Michael Brown");
            Assert.Contains(model.RecentClaims, c => c.LecturerName == "Dr. Emily Chen");
        }

        [Fact]
        public void GetNotifications_ReturnsCorrectList()
        {
            // This tests the private method indirectly through Index action
            // Act
            var result = _controller.Index();
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

            // Assert
            Assert.NotNull(model.Notifications);
            Assert.Equal(3, model.Notifications.Count);
            Assert.Contains(model.Notifications, n => n.Type == NotificationType.Warning);
            Assert.Contains(model.Notifications, n => n.Type == NotificationType.Info);
            Assert.Contains(model.Notifications, n => n.Type == NotificationType.Success);
        }

        [Fact]
        public void DashboardViewModel_Properties_WorkCorrectly()
        {
            // Arrange
            var viewModel = new DashboardViewModel
            {
                PendingClaimsCount = 10,
                ApprovedClaimsCount = 20,
                AttentionRequiredCount = 5,
                TotalValue = 100000,
                RecentClaims = new List<Claim>
                {
                    new Claim { Id = "TEST-001", LecturerName = "Test Lecturer" }
                },
                Notifications = new List<Notification>
                {
                    new Notification { Title = "Test Notification", Type = NotificationType.Info }
                }
            };

            // Assert
            Assert.Equal(10, viewModel.PendingClaimsCount);
            Assert.Equal(20, viewModel.ApprovedClaimsCount);
            Assert.Equal(5, viewModel.AttentionRequiredCount);
            Assert.Equal(100000, viewModel.TotalValue);
            Assert.Single(viewModel.RecentClaims);
            Assert.Single(viewModel.Notifications);
        }
    }
}