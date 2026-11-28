using FluentAssertions;
using Zameel.Application.DTOs;
using Zameel.Application.Services;
using Zameel.Domain.Constants;
using Zameel.UnitTests.Common;

namespace Zameel.UnitTests.Services;

public class AuthServiceTests
{
    [Fact]
    public async Task SendOtpAsync_ForAdmin_ReturnsConfiguredAdminMasterPin()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new AuthService(context);

        // Act
        var result = await service.SendOtpAsync("admin@zameel.app");

        // Assert
        result.isSuccess.Should().BeTrue();
        result.data.Should().Be(SystemConstants.AdminMasterPin); // "2026"
    }

    [Theory]
    [InlineData("aden.bookstore@zameel.app")]
    [InlineData("ahmed.student@zameel.app")]
    [InlineData("sara.student@zameel.app")]
    public async Task SendOtpAsync_ForOfficialDemoAccounts_ReturnsConfiguredDemoMasterPin(string email)
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new AuthService(context);

        // Act
        var result = await service.SendOtpAsync(email);

        // Assert
        result.isSuccess.Should().BeTrue();
        result.data.Should().Be(SystemConstants.DemoAccountsMasterPin); // "1234"
    }

    [Fact]
    public async Task SendOtpAsync_ForRegularStudent_ReturnsValidFourDigitOtp()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new AuthService(context);

        // Act
        var result = await service.SendOtpAsync("new.student@university.edu");

        // Assert
        result.isSuccess.Should().BeTrue();
        result.data.Should().NotBeNullOrEmpty();
        result.data!.Length.Should().Be(4);
        int.TryParse(result.data, out _).Should().BeTrue();
    }

    [Fact]
    public async Task VerifyOtpAsync_WithIncorrectPin_ReturnsFailure()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new AuthService(context);
        await service.SendOtpAsync("user@test.com");

        // Act
        var result = await service.VerifyOtpAsync("user@test.com", "0000");

        // Assert
        result.isSuccess.Should().BeFalse();
        result.message.Should().Contain("غير صحيح");
    }

    [Fact]
    public async Task VerifyOtpAsync_AdminMasterPin_AutoProvisionsAdminIfMissing()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);
        var service = new AuthService(context);

        // Act
        var result = await service.VerifyOtpAsync("admin@zameel.app", SystemConstants.AdminMasterPin);

        // Assert
        result.isSuccess.Should().BeTrue();
        result.data.Should().NotBeNull();
        result.data!.email.Should().Be("admin@zameel.app");
        result.data!.roleNormalized.Should().Be(SystemRoles.Admin);
    }

    [Fact]
    public async Task RegisterStudentAsync_WithValidDto_CreatesUnverifiedUser()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);
        var service = new AuthService(context);

        var dto = new RegisterStudentDto(
            fullName: "علي اليافعي",
            email: "ali@university.edu",
            phone: "770123456"
        );

        // Act
        var result = await service.RegisterStudentAsync(dto);

        // Assert
        result.isSuccess.Should().BeTrue();
        result.data.Should().NotBeNull();
        result.data!.fullName.Should().Be("علي اليافعي");
        result.data!.email.Should().Be("ali@university.edu");
        result.data!.roleNormalized.Should().Be(SystemRoles.StudentUnverified);
        result.data!.isVerified.Should().BeFalse();
    }

    [Fact]
    public async Task RegisterStudentAsync_DuplicateEmail_ReturnsFailure()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);
        var service = new AuthService(context);

        var dto = new RegisterStudentDto(
            fullName: "طالب أول",
            email: "duplicate@university.edu",
            phone: "770111222"
        );

        await service.RegisterStudentAsync(dto);

        // Act - register same email again
        var secondAttempt = await service.RegisterStudentAsync(dto);

        // Assert
        secondAttempt.isSuccess.Should().BeFalse();
        secondAttempt.message.Should().Contain("مسجل مسبقاً");
    }
}
