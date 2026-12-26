namespace Sehatak.Core.FilterParams;

/// <summary>
/// Base class for all filter params. The Schema property tells GenericService
/// which DB schema the entity table lives in (used for auto-filter reflection).
/// </summary>
public class BaseFilterParams
{
    public virtual string Schema => "public";
}
