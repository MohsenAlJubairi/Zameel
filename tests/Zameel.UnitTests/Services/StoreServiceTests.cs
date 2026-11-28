using FluentAssertions;
using Moq;
using Zameel.Application.DTOs;
using Zameel.Application.Interfaces;
using Zameel.Application.Services;
using Zameel.Domain.Constants;
using Zameel.Domain.Entities;
using Zameel.Domain.Enums;
using Zameel.UnitTests.Common;

namespace Zameel.UnitTests.Services;

public class StoreServiceTests
{
    // ─────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────
    private static async Task<(User storeUser, StoreProfile profile, User student, Listing listing)>
        BuildHandoverScenarioAsync(
            Zameel.Infrastructure.Persistence.ApplicationDbContext context,
            ListingStatus initialStatus = ListingStatus.Active)
    {
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);

        var storeRole = context.roles.First(r => r.normalizedName == SystemRoles.Store);
        var studentRole = context.roles.First(r => r.normalizedName == SystemRoles.StudentUnverified);

        var storeUser = new User
        {
            id = Guid.NewGuid(),
            fullName = "مكتبة الجامعة المركزية",
            email = "bookstore@test.com",
            roleId = storeRole.id
        };

        var student = new User
        {
            id = Guid.NewGuid(),
            fullName = "أحمد الطالب",
            email = "student@test.com",
            roleId = studentRole.id,
            activeListingsCount = 1
        };

        await context.users.AddRangeAsync(storeUser, student);
        await context.SaveChangesAsync();

        var profile = new StoreProfile
        {
            id = Guid.NewGuid(),
            userId = storeUser.id,
            storeName = "مكتبة الجامعة المركزية",
            subscriptionExpiresAt = DateTime.UtcNow.AddMonths(3),
            isApproved = true
        };
        await context.storeProfiles.AddAsync(profile);
        await context.SaveChangesAsync();

        var listing = new Listing
        {
            id = Guid.NewGuid(),
            title = "كتاب الخوارزميات",
            price = 50,
            type = ListingType.ForSale,
            condition = ItemCondition.Used,
            status = initialStatus,
            userId = student.id,
            universityId = Guid.NewGuid(),
            pickupStoreId = profile.id,
            createdAt = DateTime.UtcNow
        };
        await context.listings.AddAsync(listing);
        await context.SaveChangesAsync();

        return (storeUser, profile, student, listing);
    }

    // ─────────────────────────────────────────────────────────────────
    // ConfirmHandoverSoldAsync – Happy Path
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task ConfirmHandoverSoldAsync_ActiveListing_MarksListingAsSoldAndDecrementsQuota()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (storeUser, _, student, listing) = await BuildHandoverScenarioAsync(context);
        var service = new StoreService(context);

        var initialCount = student.activeListingsCount; // 1

        // Act
        var result = await service.ConfirmHandoverSoldAsync(listing.id, storeUser.id);

        // Assert
        result.isSuccess.Should().BeTrue();

        var updatedListing = await context.listings.FindAsync(listing.id);
        updatedListing!.status.Should().Be(ListingStatus.Sold);
        updatedListing.updatedAt.Should().NotBeNull();

        var updatedSeller = await context.users.FindAsync(student.id);
        updatedSeller!.activeListingsCount.Should().Be(initialCount - 1);
    }

    // ─────────────────────────────────────────────────────────────────
    // ConfirmHandoverSoldAsync – Wrong Bookstore
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task ConfirmHandoverSoldAsync_WrongBookstore_ReturnsFailure()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);

        var (_, _, _, listing) = await BuildHandoverScenarioAsync(context);

        // A completely different store user (no profile)
        var anotherStoreRole = context.roles.First(r => r.normalizedName == SystemRoles.Store);
        var otherUser = new User
        {
            id = Guid.NewGuid(),
            fullName = "مكتبة أخرى",
            email = "other@test.com",
            roleId = anotherStoreRole.id
        };
        await context.users.AddAsync(otherUser);
        await context.SaveChangesAsync();

        var service = new StoreService(context);

        // Act
        var result = await service.ConfirmHandoverSoldAsync(listing.id, otherUser.id);

        // Assert – should fail because otherUser has no store profile
        result.isSuccess.Should().BeFalse();
        result.message.Should().NotBeNullOrEmpty();
    }

    // ─────────────────────────────────────────────────────────────────
    // ConfirmHandoverSoldAsync – Non-Active Listing
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task ConfirmHandoverSoldAsync_AlreadySoldListing_ReturnsFailure()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (storeUser, _, _, listing) = await BuildHandoverScenarioAsync(context, ListingStatus.Sold);
        var service = new StoreService(context);

        // Act
        var result = await service.ConfirmHandoverSoldAsync(listing.id, storeUser.id);

        // Assert
        result.isSuccess.Should().BeFalse();
        result.message.Should().Contain("ليست في حالة نشطة");
    }

    // ─────────────────────────────────────────────────────────────────
    // ConfirmHandoverSoldAsync – Listing Not Found
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task ConfirmHandoverSoldAsync_NonExistentListing_ReturnsFailure()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);

        var storeRole = context.roles.First(r => r.normalizedName == SystemRoles.Store);
        var storeUser = new User { id = Guid.NewGuid(), fullName = "مكتبة", email = "store2@test.com", roleId = storeRole.id };
        await context.users.AddAsync(storeUser);
        await context.SaveChangesAsync();

        var profile = new StoreProfile
        {
            id = Guid.NewGuid(),
            userId = storeUser.id,
            storeName = "مكتبة",
            subscriptionExpiresAt = DateTime.UtcNow.AddMonths(3),
            isApproved = true
        };
        await context.storeProfiles.AddAsync(profile);
        await context.SaveChangesAsync();

        var service = new StoreService(context);

        // Act
        var result = await service.ConfirmHandoverSoldAsync(Guid.NewGuid(), storeUser.id);

        // Assert
        result.isSuccess.Should().BeFalse();
    }

    // ─────────────────────────────────────────────────────────────────
    // ApproveDropoffListingAsync – Happy Path
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task ApproveDropoffListingAsync_PendingListing_MarksListingAsActive()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (storeUser, _, _, listing) = await BuildHandoverScenarioAsync(context, ListingStatus.PendingConfirmation);
        var service = new StoreService(context);

        // Act
        var result = await service.ApproveDropoffListingAsync(listing.id, storeUser.id);

        // Assert
        result.isSuccess.Should().BeTrue();

        var updatedListing = await context.listings.FindAsync(listing.id);
        updatedListing!.status.Should().Be(ListingStatus.Active);
    }

    // ─────────────────────────────────────────────────────────────────
    // RejectDropoffListingAsync – Happy Path
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task RejectDropoffListingAsync_PendingListing_ArchivesListingAndRestoresQuota()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (storeUser, _, student, listing) = await BuildHandoverScenarioAsync(context, ListingStatus.PendingConfirmation);
        var service = new StoreService(context);

        var initialCount = student.activeListingsCount; // 1

        // Act
        var result = await service.RejectDropoffListingAsync(listing.id, storeUser.id, "السلعة لم تُودَع فعلياً");

        // Assert
        result.isSuccess.Should().BeTrue();

        var updatedListing = await context.listings.FindAsync(listing.id);
        updatedListing!.status.Should().Be(ListingStatus.Archived);
        updatedListing.isDeleted.Should().BeTrue();

        var updatedSeller = await context.users.FindAsync(student.id);
        updatedSeller!.activeListingsCount.Should().Be(initialCount - 1);
    }

    // ─────────────────────────────────────────────────────────────────
    // Real-time SignalR & Chat Notification Tests
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task ApproveDropoffListingAsync_WithNotifier_DispatchesChatMessageAndNotification()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (storeUser, _, student, listing) = await BuildHandoverScenarioAsync(context, ListingStatus.PendingConfirmation);

        var mockChat = new Mock<IChatService>();
        var mockNotifier = new Mock<IChatNotifier>();

        var service = new StoreService(context, mockChat.Object, mockNotifier.Object);

        // Act
        var result = await service.ApproveDropoffListingAsync(listing.id, storeUser.id);

        // Assert
        result.isSuccess.Should().BeTrue();
        mockChat.Verify(c => c.SendMessageAsync(
            storeUser.id,
            It.Is<SendMessageDto>(dto => dto.receiverId == student.id && dto.listingId == listing.id),
            It.IsAny<CancellationToken>()), Times.Once);

        mockNotifier.Verify(n => n.NotifyUserAsync(
            student.id,
            "StoreDropoffApproved",
            It.IsAny<object>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConfirmHandoverSoldAsync_WithNotifier_DispatchesChatMessageAndNotification()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (storeUser, _, student, listing) = await BuildHandoverScenarioAsync(context, ListingStatus.Active);

        var mockChat = new Mock<IChatService>();
        var mockNotifier = new Mock<IChatNotifier>();

        var service = new StoreService(context, mockChat.Object, mockNotifier.Object);

        // Act
        var result = await service.ConfirmHandoverSoldAsync(listing.id, storeUser.id);

        // Assert
        result.isSuccess.Should().BeTrue();
        mockChat.Verify(c => c.SendMessageAsync(
            storeUser.id,
            It.Is<SendMessageDto>(dto => dto.receiverId == student.id && dto.listingId == listing.id),
            It.IsAny<CancellationToken>()), Times.Once);

        mockNotifier.Verify(n => n.NotifyUserAsync(
            student.id,
            "StoreHandoverCompleted",
            It.IsAny<object>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RejectDropoffListingAsync_WithNotifier_DispatchesChatMessageAndNotification()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (storeUser, _, student, listing) = await BuildHandoverScenarioAsync(context, ListingStatus.PendingConfirmation);

        var mockChat = new Mock<IChatService>();
        var mockNotifier = new Mock<IChatNotifier>();

        var service = new StoreService(context, mockChat.Object, mockNotifier.Object);

        // Act
        var result = await service.RejectDropoffListingAsync(listing.id, storeUser.id, "الملزمة غير كاملة");

        // Assert
        result.isSuccess.Should().BeTrue();
        mockChat.Verify(c => c.SendMessageAsync(
            storeUser.id,
            It.Is<SendMessageDto>(dto => dto.receiverId == student.id && dto.content.Contains("الملزمة غير كاملة")),
            It.IsAny<CancellationToken>()), Times.Once);

        mockNotifier.Verify(n => n.NotifyUserAsync(
            student.id,
            "StoreDropoffRejected",
            It.IsAny<object>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
