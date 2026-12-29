using Sehatak.Core.Models.Dashboard;

namespace Sehatak.Application.Modules.Dashboard;

public interface IDashboardService
{
    Task<DashboardOverviewModel> GetOverviewAsync(int doctorId);
}
