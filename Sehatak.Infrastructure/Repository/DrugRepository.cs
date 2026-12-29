using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class DrugRepository(ApplicationDbContext context) : GenericRepository<Drug>(context), IDrugRepository
{
    // From 0 to 1. Lower ones suggest drugs that have little to do with what was typed.
    private const double MinSimilarity = 0.45;

    public async Task<List<Drug>> SearchAsync(string text, int maxResults)
    {
        var typed = DrugText.Normalize(text);
        var startOfName = $"| {typed}";
        var found = GetAll().AsNoTracking().Where(d => d.IsActive);

        foreach (var word in typed.Split(' '))
        {
            // One or two letters match only the start of a word, longer ones match anywhere
            var part = word.Length < 3 ? $" {word}" : word;
            found = found.Where(d => d.SearchText.Contains(part));
        }

        var drugs = await found
            .OrderByDescending(d => d.FkDoctorId != null)
            .ThenByDescending(d => d.SearchText.Contains(startOfName))
            .ThenBy(d => d.SearchText)
            .Take(maxResults)
            .ToListAsync();

        // Nothing has these letters, so look for the closest spelling: "augmantin" finds Augmentin
        return drugs.Count > 0 ? drugs : await FindSimilarAsync(typed, maxResults);
    }

    private Task<List<Drug>> FindSimilarAsync(string typed, int maxResults) =>
        GetAll().AsNoTracking()
            .Where(d => d.IsActive && EF.Functions.TrigramsWordSimilarity(typed, d.SearchText) >= MinSimilarity)
            .OrderByDescending(d => EF.Functions.TrigramsWordSimilarity(typed, d.SearchText))
            .ThenBy(d => d.SearchText)
            .Take(maxResults)
            .ToListAsync();

    public Task<List<Drug>> GetSharedForUpdateAsync() =>
        GetAll().Where(d => d.FkDoctorId == null).ToListAsync();
}
