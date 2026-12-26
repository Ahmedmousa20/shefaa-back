using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Slug;

public partial class SlugService : ISlugService
{
    private readonly IGenericRepository<Core.Entities.Doctor> _doctorRepo;

    public SlugService(IGenericRepository<Core.Entities.Doctor> doctorRepo)
    {
        _doctorRepo = doctorRepo;
    }

    public async Task<string> GenerateSlugAsync(string displayName)
    {
        // Remove Arabic characters, lowercase, replace spaces with empty, remove special chars
        var slug = displayName.ToLowerInvariant()
            .Replace(" ", "")
            .Replace("د.", "")
            .Replace(".", "");

        // Keep only letters, numbers, hyphens
        slug = SlugCleanRegex().Replace(slug, "");

        if (string.IsNullOrEmpty(slug))
            slug = "doctor";

        // Check availability, append number if taken
        var baseSlug = slug;
        var counter = 1;

        while (!await IsAvailableAsync(slug))
        {
            slug = $"{baseSlug}{counter}";
            counter++;
        }

        return slug;
    }

    public async Task<bool> IsAvailableAsync(string slug)
    {
        return !await _doctorRepo
            .FindByCondition(d => d.Slug == slug)
            .IgnoreQueryFilters()
            .AnyAsync();
    }

    [GeneratedRegex("[^a-z0-9-]")]
    private static partial Regex SlugCleanRegex();
}
