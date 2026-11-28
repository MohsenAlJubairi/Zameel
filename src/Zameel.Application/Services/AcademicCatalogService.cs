using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Zameel.Application.Common;
using Zameel.Application.DTOs;
using Zameel.Application.Interfaces;

namespace Zameel.Application.Services;

public class AcademicCatalogService : IAcademicCatalogService
{
    private readonly IApplicationDbContext _context;
    private readonly IMemoryCache? _cache;

    private static readonly TimeSpan DefaultSlidingExpiration = TimeSpan.FromHours(1);
    private static readonly TimeSpan DefaultAbsoluteExpiration = TimeSpan.FromHours(6);

    public AcademicCatalogService(IApplicationDbContext context, IMemoryCache? cache = null)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<ServiceResult<List<UniversityDto>>> GetActiveUniversitiesAsync(CancellationToken cancellationToken = default)
    {
        const string cacheKey = "Catalog_ActiveUniversities";

        if (_cache != null && _cache.TryGetValue(cacheKey, out List<UniversityDto>? cachedUniversities) && cachedUniversities != null)
        {
            return ServiceResult<List<UniversityDto>>.Success(cachedUniversities);
        }

        var universities = await _context.universities
            .AsNoTracking()
            .Where(u => u.isActive)
            .OrderBy(u => u.name)
            .Select(u => new UniversityDto(
                u.id,
                u.name,
                u.city,
                u.logoUrl
            ))
            .ToListAsync(cancellationToken);

        if (_cache != null)
        {
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(DefaultSlidingExpiration)
                .SetAbsoluteExpiration(DefaultAbsoluteExpiration);

            _cache.Set(cacheKey, universities, cacheOptions);
        }

        return ServiceResult<List<UniversityDto>>.Success(universities);
    }

    public async Task<ServiceResult<List<FacultyDto>>> GetFacultiesByUniversityAsync(Guid universityId, CancellationToken cancellationToken = default)
    {
        if (universityId == Guid.Empty)
        {
            return ServiceResult<List<FacultyDto>>.Fail(AppMessages.ItemNotFound);
        }

        var cacheKey = $"Catalog_Faculties_{universityId}";

        if (_cache != null && _cache.TryGetValue(cacheKey, out List<FacultyDto>? cachedFaculties) && cachedFaculties != null)
        {
            return ServiceResult<List<FacultyDto>>.Success(cachedFaculties);
        }

        var faculties = await _context.universityFaculties
            .AsNoTracking()
            .Where(uf => uf.universityId == universityId && uf.isActive && uf.faculty.isActive)
            .OrderBy(uf => uf.customName ?? uf.faculty.name)
            .Select(uf => new FacultyDto(
                uf.faculty.id,
                uf.faculty.name,
                uf.faculty.slug,
                uf.customName ?? uf.faculty.name
            ))
            .ToListAsync(cancellationToken);

        if (_cache != null)
        {
            _cache.Set(cacheKey, faculties, DefaultSlidingExpiration);
        }

        return ServiceResult<List<FacultyDto>>.Success(faculties);
    }

    public async Task<ServiceResult<List<MajorDto>>> GetMajorsByFacultyAsync(Guid facultyId, CancellationToken cancellationToken = default)
    {
        if (facultyId == Guid.Empty)
        {
            return ServiceResult<List<MajorDto>>.Fail(AppMessages.ItemNotFound);
        }

        var cacheKey = $"Catalog_Majors_{facultyId}";

        if (_cache != null && _cache.TryGetValue(cacheKey, out List<MajorDto>? cachedMajors) && cachedMajors != null)
        {
            return ServiceResult<List<MajorDto>>.Success(cachedMajors);
        }

        var majors = await _context.facultyMajors
            .AsNoTracking()
            .Where(fm => fm.facultyId == facultyId && fm.isActive && fm.major.isActive)
            .OrderBy(fm => fm.major.name)
            .Select(fm => new MajorDto(
                fm.major.id,
                fm.major.name,
                fm.major.slug
            ))
            .ToListAsync(cancellationToken);

        if (_cache != null)
        {
            _cache.Set(cacheKey, majors, DefaultSlidingExpiration);
        }

        return ServiceResult<List<MajorDto>>.Success(majors);
    }
}
