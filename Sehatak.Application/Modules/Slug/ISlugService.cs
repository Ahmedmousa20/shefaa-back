namespace Sehatak.Application.Modules.Slug;

public interface ISlugService
{
    Task<string> GenerateSlugAsync(string displayName);
    Task<bool> IsAvailableAsync(string slug);
}
