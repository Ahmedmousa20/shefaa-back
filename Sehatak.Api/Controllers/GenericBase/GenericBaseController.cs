using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.GenericBase;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class GenericBaseController<TEntity, TDto, TService, TFilter> : ControllerBase
    where TEntity : class
    where TDto : class
    where TFilter : BaseFilterParams
    where TService : IGenericService<TEntity, TDto, TFilter>
{
    protected readonly TService _service;

    public GenericBaseController(TService service)
    {
        _service = service;
    }

    /// <summary>
    /// Gets the authenticated doctor's ID from the JWT claims (set by TenantResolutionMiddleware).
    /// </summary>
    protected int GetDoctorId()
    {
        if (HttpContext.Items.TryGetValue("DoctorId", out var doctorIdObj) && doctorIdObj is int doctorId)
            return doctorId;

        throw new UnauthorizedAccessException("Doctor ID not found in token.");
    }

    /// <summary>
    /// Gets the authenticated user's role.
    /// </summary>
    protected string GetUserRole()
    {
        return HttpContext.Items.TryGetValue("UserRole", out var roleObj) && roleObj is string role
            ? role : "Doctor";
    }

    [HttpGet]
    public virtual async Task<IActionResult> GetAll()
    {
        var result = await _service.GetAllAsync();
        return Ok(ApiResponse<IEnumerable<TDto>>.Success(result));
    }

    [HttpGet("{id}")]
    public virtual async Task<IActionResult> GetById(int id)
    {
        var result = await _service.GetByIdAsync(id);
        return Ok(ApiResponse<TDto>.Success(result));
    }

    [HttpPost]
    public virtual async Task<IActionResult> Post([FromBody] TDto dto)
    {
        var result = await _service.AddAsync(dto);
        return Ok(result);
    }

    [HttpPut]
    public virtual async Task<IActionResult> Put([FromBody] TDto dto)
    {
        var result = await _service.UpdateAsync(dto);
        return Ok(result);
    }

    [HttpDelete("{id}")]
    public virtual async Task<IActionResult> Delete(int id)
    {
        var result = await _service.DeleteAsync(id);
        return Ok(result);
    }

    [HttpPost("GetWithPaging")]
    public virtual async Task<IActionResult> GetWithPaging(
        [FromBody] PagingAndSortingParams pagingParams,
        [FromQuery] TFilter? filter = null)
    {
        var result = await _service.GetAllWithPagingAsync(pagingParams, filter);
        return Ok(ApiResponse<PaginatedResult<TDto>>.Success(result));
    }
}
