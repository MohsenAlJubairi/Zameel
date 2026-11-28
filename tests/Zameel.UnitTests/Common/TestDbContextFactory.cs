using Microsoft.EntityFrameworkCore;
using Zameel.Domain.Constants;
using Zameel.Domain.Entities;
using Zameel.Infrastructure.Persistence;

namespace Zameel.UnitTests.Common;

public static class TestDbContextFactory
{
    public static ApplicationDbContext Create(string? dbName = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: dbName ?? Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;

        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();

        return context;
    }

    public static async Task SeedStandardRolesAndPlansAsync(ApplicationDbContext context)
    {
        if (!await context.roles.AnyAsync())
        {
            var adminRole = new Role
            {
                id = new Guid("11111111-1111-1111-1111-111111111111"),
                name = "مدير النظام",
                normalizedName = SystemRoles.Admin,
                description = "كامل صلاحيات الإدارة",
                isSystemRole = true
            };

            var studentVerified = new Role
            {
                id = new Guid("44444444-4444-4444-4444-444444444444"),
                name = "طالب موثق",
                normalizedName = SystemRoles.StudentVerified,
                description = "طالب جامعي موثق",
                isSystemRole = true
            };

            var studentUnverified = new Role
            {
                id = new Guid("55555555-5555-5555-5555-555555555555"),
                name = "طالب عادي",
                normalizedName = SystemRoles.StudentUnverified,
                description = "طالب جديد غير موثق",
                isSystemRole = true
            };

            var storeRole = new Role
            {
                id = new Guid("33333333-3333-3333-3333-333333333333"),
                name = "شريك متجر",
                normalizedName = SystemRoles.Store,
                description = "حساب تجاري للمكتبة",
                isSystemRole = true
            };

            await context.roles.AddRangeAsync(adminRole, studentVerified, studentUnverified, storeRole);
        }

        if (!await context.plans.AnyAsync())
        {
            var defaultPlan = new Plan
            {
                id = Guid.NewGuid(),
                name = "الباقة الأساسية",
                maxActiveListings = 3,
                isDefault = true,
                isActive = true
            };

            var verifiedPlan = new Plan
            {
                id = Guid.NewGuid(),
                name = "باقة الطالب الموثق",
                maxActiveListings = 5,
                isDefault = false,
                isActive = true
            };

            await context.plans.AddRangeAsync(defaultPlan, verifiedPlan);
        }

        await context.SaveChangesAsync();
    }
}
