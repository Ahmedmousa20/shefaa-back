using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sehatak.Application.Modules.HumanCheck;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Filters;

/// <summary>Refuses a public form that a program sent. Does nothing while the Turnstile section is empty.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class HumanCheckAttribute : Attribute, IAsyncActionFilter
{
    private const string TokenHeader = "X-Human-Check";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        var check = http.RequestServices.GetRequiredService<HumanCheckService>();
        if (await check.IsHumanAsync(http.Request.Headers[TokenHeader], http.RequestAborted)) await next();
        else context.Result = new BadRequestObjectResult(
            ApiResponse<object>.Fail("COMMON.HUMAN_CHECK_FAILED", "We couldn't tell that you are a person. Try again."));
    }
}
