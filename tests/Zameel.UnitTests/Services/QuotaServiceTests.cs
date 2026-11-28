using FluentAssertions;
using Zameel.Application.Services;
using Zameel.Domain.Constants;
using Zameel.Domain.Entities;
using Zameel.Domain.Enums;
using Zameel.UnitTests.Common;

namespace Zameel.UnitTests.Services;

public class QuotaServiceTests
{
    [Fact]
    public async Task CanCreateListingAsync_UnverifiedStudentUnderLimit_ReturnsTrue()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);
        var unverifiedRole = context.roles.First(r => r.normalizedName == SystemRoles.StudentUnverified);

        var user = new User
        {
            id = Guid.NewGuid(),
            fullName = "طالب عادي",
            email = "student1@test.com",
            roleId = unverifiedRole.id,
            isVerified = false,
            activeListingsCount = 2 // Max is 3
        };
        await context.users.AddAsync(user);
        await context.SaveChangesAsync();

        var service = new QuotaService(context);

        // Act
        var result = await service.CanCreateListingAsync(user.id);

        // Assert
        result.isSuccess.Should().BeTrue();
        result.data.Should().BeTrue();
    }

    [Fact]
    public async Task CanCreateListingAsync_UnverifiedStudentAtLimit_ReturnsFailure()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);
        var unverifiedRole = context.roles.First(r => r.normalizedName == SystemRoles.StudentUnverified);

        var user = new User
        {
            id = Guid.NewGuid(),
            fullName = "طالب وصل للحد",
            email = "maxed@test.com",
            roleId = unverifiedRole.id,
            isVerified = false,
            activeListingsCount = 3 // Max is 3
        };
        await context.users.AddAsync(user);
        await context.SaveChangesAsync();

        var service = new QuotaService(context);

        // Act
        var result = await service.CanCreateListingAsync(user.id);

        // Assert
        result.isSuccess.Should().BeFalse();
        result.message.Should().Contain("للحد الأقصى");
    }

    [Fact]
    public async Task CanCreateListingAsync_VerifiedStudent_AllowsUpToFiveListings()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);
        var verifiedRole = context.roles.First(r => r.normalizedName == SystemRoles.StudentVerified);

        var user = new User
        {
            id = Guid.NewGuid(),
            fullName = "طالب موثق",
            email = "verified@test.com",
            roleId = verifiedRole.id,
            isVerified = true,
            activeListingsCount = 4 // Max is 5
        };
        await context.users.AddAsync(user);
        await context.SaveChangesAsync();

        var service = new QuotaService(context);

        // Act
        var result = await service.CanCreateListingAsync(user.id);

        // Assert
        result.isSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task GetRemainingQuotaAsync_CalculatesCorrectRemainingSlots()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);
        var unverifiedRole = context.roles.First(r => r.normalizedName == SystemRoles.StudentUnverified);

        var user = new User
        {
            id = Guid.NewGuid(),
            fullName = "طالب رصيد",
            email = "remaining@test.com",
            roleId = unverifiedRole.id,
            isVerified = false,
            activeListingsCount = 1 // 3 - 1 = 2 remaining
        };
        await context.users.AddAsync(user);
        await context.SaveChangesAsync();

        var service = new QuotaService(context);

        // Act
        var result = await service.GetRemainingQuotaAsync(user.id);

        // Assert
        result.isSuccess.Should().BeTrue();
        result.data.Should().Be(2);
    }

    [Fact]
    public async Task CanCreateListingAsync_StoreAndAdmin_AlwaysAllowed()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);
        var adminRole = context.roles.First(r => r.normalizedName == SystemRoles.Admin);

        var admin = new User
        {
            id = Guid.NewGuid(),
            fullName = "مدير النظام",
            email = "admin@test.com",
            roleId = adminRole.id,
            activeListingsCount = 50 // Way above normal limits
        };
        await context.users.AddAsync(admin);
        await context.SaveChangesAsync();

        var service = new QuotaService(context);

        // Act
        var result = await service.CanCreateListingAsync(admin.id);

        // Assert
        result.isSuccess.Should().BeTrue();
        result.data.Should().BeTrue();
    }
}
