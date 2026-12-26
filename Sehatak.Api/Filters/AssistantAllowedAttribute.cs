namespace Sehatak.Api.Filters;

/// <summary>
/// Opens an endpoint to assistants. TenantResolutionMiddleware refuses them everywhere else,
/// so a new endpoint is for the doctor only until someone decides otherwise.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AssistantAllowedAttribute : Attribute;
