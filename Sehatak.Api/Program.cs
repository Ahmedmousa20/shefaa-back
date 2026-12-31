using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Sehatak.Api.Filters;
using Sehatak.Api.Middlewares;
using Sehatak.Application.Constants;
using Sehatak.Application.DependencyInjection;
using Sehatak.Application.Modules.Files;
using Sehatak.Core.Models.SharedModels.Response;

var builder = WebApplication.CreateBuilder(args);

// The largest file a clinic uploads is 10 MB. The import of the drugs allows more on its own endpoint.
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 12 * 1024 * 1024);

// appsettings.json is shared and has no secrets. The secrets are in appsettings.Development.json and
// appsettings.Production.json, which git ignores.

// ── JSON Serialization ──
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(new Sehatak.Api.Json.SafeStringConverter());
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

// ── Custom model validation response ──
builder.Services.Configure<Sehatak.Application.Modules.Subscription.PaymentAccountOptions>(
    builder.Configuration.GetSection(Sehatak.Application.Modules.Subscription.PaymentAccountOptions.Section));
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(e => e.Value?.Errors.Count > 0)
            .ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

        var response = ApiResponse<object>.Fail("COMMON.VALIDATION_ERROR", "Validation failed.", errors);
        return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(response);
    };
});

// ── Swagger ──
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Sehatak API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// ── JWT Authentication ──
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException("Set Jwt:Key to 32 characters or more. It goes in the appsettings file of this environment.");
// Whoever knows the key can sign in as any doctor or as the admin, so one copied from an example isn't enough
if (builder.Environment.IsProduction()
    && new[] { "secret", "your", "change", "example" }.Any(word => jwtKey.Contains(word, StringComparison.OrdinalIgnoreCase)))
    throw new InvalidOperationException("Jwt:Key looks like an example. Set it to a long random value.");
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ClockSkew = TimeSpan.Zero
    };
    // The same error shape as every other response, instead of an empty body
    options.Events = new JwtBearerEvents
    {
        OnChallenge = context =>
        {
            context.HandleResponse();
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail("AUTH.UNAUTHORIZED", "Sign in first."));
        },
        OnForbidden = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail("AUTH.FORBIDDEN", "You can't do this."));
        }
    };
});

builder.Services.AddAuthorization();

// ── Rate limiting ──
builder.Services.AddRateLimiter(options => RateLimitPolicies.AddPolicies(options, LimitOptions.From(builder.Configuration)));

// Lists and pages come back much smaller. No secret is sent next to text from a visitor, so it is safe over HTTPS.
builder.Services.AddResponseCompression(options => options.EnableForHttps = true);

// ── CORS ──
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:4200"];
        policy.WithOrigins(origins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// ── HttpContextAccessor (for audit tracking in DbContext) ──
builder.Services.AddHttpContextAccessor();

// ── Uploaded files, while the CloudStorage section is empty ──
builder.Services.AddSingleton(new LocalFolders(
    Path.Combine(builder.Environment.ContentRootPath, "wwwroot", "uploads"),
    Path.Combine(builder.Environment.ContentRootPath, "private-uploads")));

// ── Register all Sehatak services (DB, repos, services, AutoMapper) ──
builder.Services.AddSehatakServices(builder.Configuration);

var app = builder.Build();

// dotnet run -- copy-files-to-cloud
if (args.Contains(LocalFilesCopier.Command))
{
    var copier = app.Services.GetService<LocalFilesCopier>()
        ?? throw new InvalidOperationException("Fill in the CloudStorage section first.");
    var (copied, skipped) = await copier.CopyAsync();
    Console.WriteLine($"Copied {copied} files. {skipped} were already there.");
    return;
}

if (app.Environment.IsProduction() && app.Services.GetRequiredService<IFileStore>() is LocalFileStore)
    app.Logger.LogWarning("The uploaded files are kept on this server only. Fill in the CloudStorage section to keep them in the cloud.");

if (string.IsNullOrWhiteSpace(app.Configuration["Admin:Email"]) || !(app.Configuration["Admin:Password"]?.Length >= 12))
    app.Logger.LogWarning("The admin login is off. Set Admin:Email and an Admin:Password of 12 characters or more to turn it on.");

// ── Middleware Pipeline ──
app.UseTrustedProxies();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
}

app.Use((context, next) =>
{
    // The browser must not guess another type for a file, or show an answer inside another site
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    return next();
});

app.UseResponseCompression();
app.UseCors("AllowFrontend");
app.UseMiddleware<GlobalExceptionHandlingMiddleware>();
app.UseHttpsRedirection();
app.UseAuthentication();
// After the token is read, so that each user is counted alone even when a clinic shares one address
app.UseRateLimiter();
app.UseAuthorization();

app.UseMiddleware<TenantResolutionMiddleware>();

app.MapControllers();

app.Run();
