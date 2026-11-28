using FluentAssertions;
using Zameel.Application.Services;
using Zameel.Domain.Constants;
using Zameel.Domain.Entities;
using Zameel.UnitTests.Common;

namespace Zameel.UnitTests.Services;

public class PermissionServiceTests
{
    [Fact]
    public async Task HasPermissionAsync_AdminUser_AlwaysReturnsTrue()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);
        var adminRole = context.roles.First(r => r.normalizedName == SystemRoles.Admin);

        var adminUser = new User
        {
            id = Guid.NewGuid(),
            fullName = "مدير المنصة",
            email = "admin@zameel.app",
            roleId = adminRole.id
        };
        await context.users.AddAsync(adminUser);
        await context.SaveChangesAsync();

        var service = new PermissionService(context);

        // Act
        var result = await service.HasPermissionAsync(adminUser.id, SystemPermissions.ListingsApprove);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task HasPermissionAsync_UnverifiedStudent_ReturnsFalseForAdminPermission()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);
        var studentRole = context.roles.First(r => r.normalizedName == SystemRoles.StudentUnverified);

        var student = new User
        {
            id = Guid.NewGuid(),
            fullName = "طالب جديد",
            email = "student@test.com",
            roleId = studentRole.id
        };
        await context.users.AddAsync(student);
        await context.SaveChangesAsync();

        var service = new PermissionService(context);

        // Act
        var result = await service.HasPermissionAsync(student.id, SystemPermissions.RolesManage);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetUserPermissionsAsync_AdminUser_ReturnsAllSystemPermissions()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        await TestDbContextFactory.SeedStandardRolesAndPlansAsync(context);
        var adminRole = context.roles.First(r => r.normalizedName == SystemRoles.Admin);

        var perm1 = new Permission { id = Guid.NewGuid(), systemName = "Test.Perm1", displayName = "صلاحية 1", module = "عام" };
        var perm2 = new Permission { id = Guid.NewGuid(), systemName = "Test.Perm2", displayName = "صلاحية 2", module = "عام" };
        await context.permissions.AddRangeAsync(perm1, perm2);

        var adminUser = new User
        {
            id = Guid.NewGuid(),
            fullName = "مدير",
            email = "admin2@zameel.app",
            roleId = adminRole.id
        };
        await context.users.AddAsync(adminUser);
        await context.SaveChangesAsync();

        var service = new PermissionService(context);

        // Act
        var permissions = await service.GetUserPermissionsAsync(adminUser.id);

        // Assert
        permissions.Should().Contain("Test.Perm1");
        permissions.Should().Contain("Test.Perm2");
    }
}
