using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Assistant;

public interface IAssistantService : IGenericService<Core.Entities.Assistant, AssistantModel, BaseFilterParams>
{
    Task<AssistantModel> CreateAssistantAsync(AssistantModel model, int doctorId);
    Task<AssistantModel?> ValidateCredentialsAsync(string email, string password);
    Task<IEnumerable<AssistantModel>> GetByDoctorIdAsync(int doctorId);
}
