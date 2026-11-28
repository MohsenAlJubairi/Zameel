using FluentAssertions;
using Zameel.Application.Services;
using Zameel.Domain.Entities;
using Zameel.UnitTests.Common;

namespace Zameel.UnitTests.Services;

public class AcademicCatalogServiceTests
{
    [Fact]
    public async Task GetActiveUniversitiesAsync_ReturnsOnlyActiveUniversitiesOrderedByName()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var uniActive1 = new University { id = Guid.NewGuid(), name = "جامعة عدن", city = "عدن", isActive = true };
        var uniActive2 = new University { id = Guid.NewGuid(), name = "جامعة صنعاء", city = "صنعاء", isActive = true };
        var uniInactive = new University { id = Guid.NewGuid(), name = "جامعة مغلقة", city = "تعز", isActive = false };

        await context.universities.AddRangeAsync(uniActive1, uniActive2, uniInactive);
        await context.SaveChangesAsync();

        var service = new AcademicCatalogService(context);

        // Act
        var result = await service.GetActiveUniversitiesAsync();

        // Assert
        result.isSuccess.Should().BeTrue();
        result.data.Should().HaveCount(2);
        result.data!.Select(u => u.name).Should().NotContain("جامعة مغلقة");
        result.data!.First().name.Should().Be("جامعة صنعاء"); // Alphabetical in Arabic: ص before ع
    }

    [Fact]
    public async Task GetFacultiesByUniversityAsync_ReturnsOnlyLinkedAndActiveFaculties()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var uni = new University { id = Guid.NewGuid(), name = "جامعة العلوم", city = "عدن", isActive = true };
        var facultyEngineering = new Faculty { id = Guid.NewGuid(), name = "كلية الهندسة", slug = "engineering", isActive = true };
        var facultyMedicine = new Faculty { id = Guid.NewGuid(), name = "كلية الطب", slug = "medicine", isActive = true };

        var link = new UniversityFaculty
        {
            universityId = uni.id,
            facultyId = facultyEngineering.id,
            isActive = true
        };

        await context.universities.AddAsync(uni);
        await context.faculties.AddRangeAsync(facultyEngineering, facultyMedicine);
        await context.universityFaculties.AddAsync(link);
        await context.SaveChangesAsync();

        var service = new AcademicCatalogService(context);

        // Act
        var result = await service.GetFacultiesByUniversityAsync(uni.id);

        // Assert
        result.isSuccess.Should().BeTrue();
        result.data.Should().HaveCount(1);
        result.data!.First().name.Should().Be("كلية الهندسة");
    }
}
