using FluentAssertions;
using Zameel.Application.Common;
using Zameel.Application.DTOs;
using Zameel.Application.Interfaces;
using Zameel.Application.Services;
using Zameel.Domain.Constants;
using Zameel.Domain.Entities;
using Zameel.Domain.Enums;
using Zameel.UnitTests.Common;

namespace Zameel.UnitTests.Services;

public class ListingServiceTests
{
    [Fact]
    public async Task CreateListingAsync_StudentWithoutStore_ReturnsFailureStoreRequired()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);
        var studentRole = context.roles.First(r => r.normalizedName == SystemRoles.StudentUnverified);

        var student = new User
        {
            id = Guid.NewGuid(),
            fullName = "طالب بائع",
            email = "seller@test.com",
            roleId = studentRole.id,
            activeListingsCount = 0
        };
        await context.users.AddAsync(student);
        await context.SaveChangesAsync();

        var quotaService = new QuotaService(context);
        var mockCommentService = new Mock<ICommentService>();
        var service = new ListingService(context, quotaService, mockCommentService.Object);

        var dto = new CreateListingDto(
            title: "كتاب خوارزميات نظيف",
            description: "كتاب رسمي لجامعة عدن",
            price: 4000m,
            type: ListingType.ForSale,
            condition: ItemCondition.LikeNew,
            scope: ListingScope.CampusWide,
            universityId: Guid.NewGuid(),
            primaryFacultyId: null,
            primaryMajorId: null,
            targetFacultyIds: null,
            targetMajorIds: null,
            pickupStoreId: null // Missing bookstore!
        );

        // Act
        var result = await service.CreateListingAsync(dto, new List<string> { "/images/test.jpg" }, student.id);

        // Assert
        result.isSuccess.Should().BeFalse();
        result.message.Should().Be(AppMessages.StoreRequiredForListing);
    }

    [Fact]
    public async Task CreateListingAsync_ExceedsMaxImages_ReturnsFailure()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);
        var studentRole = context.roles.First(r => r.normalizedName == SystemRoles.StudentUnverified);

        var student = new User
        {
            id = Guid.NewGuid(),
            fullName = "طالب صور كثيرة",
            email = "images@test.com",
            roleId = studentRole.id,
            activeListingsCount = 0
        };
        await context.users.AddAsync(student);
        await context.SaveChangesAsync();

        var quotaService = new QuotaService(context);
        var mockCommentService = new Mock<ICommentService>();
        var service = new ListingService(context, quotaService, mockCommentService.Object);

        var dto = new CreateListingDto(
            title: "كتاب تجربة",
            description: "وصف",
            price: 1000m,
            type: ListingType.ForSale,
            condition: ItemCondition.Used,
            scope: ListingScope.CampusWide,
            universityId: Guid.NewGuid(),
            primaryFacultyId: null,
            primaryMajorId: null,
            targetFacultyIds: null,
            targetMajorIds: null,
            pickupStoreId: Guid.NewGuid()
        );

        var sixImages = new List<string> { "1.jpg", "2.jpg", "3.jpg", "4.jpg", "5.jpg", "6.jpg" };

        // Act
        var result = await service.CreateListingAsync(dto, sixImages, student.id);

        // Assert
        result.isSuccess.Should().BeFalse();
        result.message.Should().Be(AppMessages.ImageCountExceeded);
    }

    [Fact]
    public async Task CreateListingAsync_ValidStudentWithStore_SetsPendingConfirmationStatus()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);
        var studentRole = context.roles.First(r => r.normalizedName == SystemRoles.StudentUnverified);

        var uni = new University { id = Guid.NewGuid(), name = "جامعة عدن", city = "عدن", isActive = true };
        await context.universities.AddAsync(uni);

        var storeUser = new User
        {
            id = Guid.NewGuid(),
            fullName = "صاحب مكتبة",
            email = "store@test.com",
            roleId = context.roles.First(r => r.normalizedName == SystemRoles.Store).id
        };
        var storeProfile = new StoreProfile
        {
            id = Guid.NewGuid(),
            userId = storeUser.id,
            storeName = "مكتبة الطالب",
            locationDescription = "بجانب كلية الحاسوب",
            isApproved = true,
            subscriptionExpiresAt = DateTime.UtcNow.AddMonths(6)
        };
        await context.users.AddAsync(storeUser);
        await context.storeProfiles.AddAsync(storeProfile);

        var student = new User
        {
            id = Guid.NewGuid(),
            fullName = "طالب معتمد",
            email = "student.valid@test.com",
            roleId = studentRole.id,
            activeListingsCount = 0
        };
        await context.users.AddAsync(student);
        await context.SaveChangesAsync();

        var quotaService = new QuotaService(context);
        var mockCommentService = new Mock<ICommentService>();
        var service = new ListingService(context, quotaService, mockCommentService.Object);

        var dto = new CreateListingDto(
            title: "كتاب شبكات حاسوب",
            description: "كتاب مقرر لطلاب السنة الرابعة",
            price: 5000m,
            type: ListingType.ForSale,
            condition: ItemCondition.LikeNew,
            scope: ListingScope.CampusWide,
            universityId: uni.id,
            primaryFacultyId: null,
            primaryMajorId: null,
            targetFacultyIds: null,
            targetMajorIds: null,
            pickupStoreId: storeProfile.id
        );

        // Act
        var result = await service.CreateListingAsync(dto, new List<string> { "/images/net.jpg" }, student.id);

        // Assert
        result.isSuccess.Should().BeTrue();
        result.data.Should().NotBeEmpty();

        var createdListing = await context.listings.FindAsync(result.data);
        createdListing.Should().NotBeNull();
        createdListing!.status.Should().Be(ListingStatus.PendingConfirmation);
        createdListing.pickupStoreId.Should().Be(storeProfile.id);
    }
}
