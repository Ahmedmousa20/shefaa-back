using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.Models;
using Sehatak.Core.Models.Auth;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Auth;

using Doctor = Sehatak.Core.Entities.Doctor;
using Branch = Sehatak.Core.Entities.Branch;
using Subscription = Sehatak.Core.Entities.Subscription;
using Assistant = Sehatak.Core.Entities.Assistant;

public class AuthService : IAuthService
{
    private readonly IGenericRepository<Doctor> _doctorRepo;
    private readonly IGenericRepository<Branch> _branchRepo;
    private readonly IGenericRepository<WorkingDay> _workingDayRepo;
    private readonly IGenericRepository<Subscription> _subscriptionRepo;
    private readonly IGenericRepository<PageSection> _pageSectionRepo;
    private readonly IGenericRepository<PageText> _pageTextRepo;
    private readonly IGenericRepository<Assistant> _assistantRepo;
    private readonly IMapper _mapper;
    private readonly IConfiguration _configuration;

    public AuthService(
        IGenericRepository<Doctor> doctorRepo,
        IGenericRepository<Branch> branchRepo,
        IGenericRepository<WorkingDay> workingDayRepo,
        IGenericRepository<Subscription> subscriptionRepo,
        IGenericRepository<PageSection> pageSectionRepo,
        IGenericRepository<PageText> pageTextRepo,
        IGenericRepository<Assistant> assistantRepo,
        IMapper mapper,
        IConfiguration configuration)
    {
        _doctorRepo = doctorRepo;
        _branchRepo = branchRepo;
        _workingDayRepo = workingDayRepo;
        _subscriptionRepo = subscriptionRepo;
        _pageSectionRepo = pageSectionRepo;
        _pageTextRepo = pageTextRepo;
        _assistantRepo = assistantRepo;
        _mapper = mapper;
        _configuration = configuration;
    }

    public async Task<ApiResponse<TokenModel>> RegisterAsync(RegisterModel model)
    {
        // Check email uniqueness
        var existingDoctor = await _doctorRepo.FindByCondition(d => d.Email == model.Email).FirstOrDefaultAsync();
        if (existingDoctor != null)
            return ApiResponse<TokenModel>.Fail("AUTH.EMAIL_ALREADY_EXISTS", "Email already registered.");

        // Check slug availability
        var slugTaken = await _doctorRepo.FindByCondition(d => d.Slug == model.Slug).AnyAsync();
        if (slugTaken)
            throw new SlugAlreadyTakenException(model.Slug);

        // Create doctor
        var doctor = new Doctor
        {
            DisplayName = model.DisplayName,
            FkSpecialtyId = model.SpecialtyId,
            Whatsapp = model.Mobile,
            Email = model.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
            WhatsappOptIn = model.WhatsappOptIn,
            Slug = model.Slug,
            PageTemplate = (int)model.PageTemplate,
            YearsOfExperience = model.YearsOfExperience,
            IsActive = true,
            TrialEndDate = DateTime.UtcNow.AddDays(7),
            CreationDate = DateTime.UtcNow
        };

        await _doctorRepo.AddAsync(doctor);
        await _doctorRepo.SaveChangesAsync();

        // Create first branch from clinic step data
        var branch = new Branch
        {
            FkDoctorId = doctor.Id,
            Name = model.ClinicName ?? doctor.DisplayName,
            Address = model.Address,
            FkCityId = model.CityId,
            IsActive = true,
            ConsultationFee = model.ConsultationFee,
            FollowupFee = model.FollowupFee,
            ConsultationDuration = 20,
            FollowupDuration = 20,
            CreationDate = DateTime.UtcNow
        };

        await _branchRepo.AddAsync(branch);
        await _branchRepo.SaveChangesAsync();

        // Create working days for the branch
        if (model.WorkingDays != null)
        {
            foreach (var wd in model.WorkingDays)
            {
                var workingDay = new WorkingDay
                {
                    FkBranchId = branch.Id,
                    DayOfWeek = (int)wd.DayOfWeek,
                    IsActive = wd.IsActive,
                    FromTime = TimeOnly.Parse(wd.FromTime, System.Globalization.CultureInfo.InvariantCulture),
                    ToTime = TimeOnly.Parse(wd.ToTime, System.Globalization.CultureInfo.InvariantCulture)
                };
                await _workingDayRepo.AddAsync(workingDay);
            }
            await _workingDayRepo.SaveChangesAsync();
        }

        // Create trial subscription
        var subscription = new Subscription
        {
            FkDoctorId = doctor.Id,
            Plan = (int)SubscriptionPlan.Trial,
            BillingCycle = (int)BillingCycle.Monthly,
            Status = (int)SubscriptionStatus.Trial,
            ActivatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreationDate = DateTime.UtcNow
        };

        await _subscriptionRepo.AddAsync(subscription);
        await _subscriptionRepo.SaveChangesAsync();

        // Create default page sections
        var defaultSections = new[] { "hero", "services", "video", "clinics", "about", "achievements", "gallery", "reviews", "faq", "booking" };
        for (var i = 0; i < defaultSections.Length; i++)
        {
            await _pageSectionRepo.AddAsync(new PageSection
            {
                FkDoctorId = doctor.Id,
                SectionKey = defaultSections[i],
                SortOrder = i,
                IsEnabled = defaultSections[i] is "hero" or "clinics" or "about" or "booking"
            });
        }
        await _pageSectionRepo.SaveChangesAsync();

        // Create default page texts (ar + en)
        await _pageTextRepo.AddAsync(new PageText { FkDoctorId = doctor.Id, Language = "ar" });
        await _pageTextRepo.AddAsync(new PageText { FkDoctorId = doctor.Id, Language = "en" });
        await _pageTextRepo.SaveChangesAsync();

        // Generate token
        var token = GenerateToken(doctor.Id, doctor.Email, doctor.DisplayName, doctor.Slug, UserRole.Doctor);

        return ApiResponse<TokenModel>.Success(token);
    }

    public async Task<ApiResponse<TokenModel>> LoginAsync(LoginModel model)
    {
        var doctor = await _doctorRepo.FindByCondition(d => d.Email == model.Email).FirstOrDefaultAsync();
        if (doctor == null || !BCrypt.Net.BCrypt.Verify(model.Password, doctor.PasswordHash))
            return ApiResponse<TokenModel>.Fail("AUTH.INVALID_CREDENTIALS", "Invalid email or password.");

        if (!doctor.IsActive)
            return ApiResponse<TokenModel>.Fail("AUTH.ACCOUNT_INACTIVE", "Account is inactive.");

        var token = GenerateToken(doctor.Id, doctor.Email, doctor.DisplayName, doctor.Slug, UserRole.Doctor);
        return ApiResponse<TokenModel>.Success(token);
    }

    public async Task<ApiResponse<TokenModel>> LoginAssistantAsync(LoginModel model)
    {
        var assistant = await _assistantRepo.FindByCondition(a => a.Email == model.Email)
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync();

        if (assistant == null || !BCrypt.Net.BCrypt.Verify(model.Password, assistant.PasswordHash))
            return ApiResponse<TokenModel>.Fail("AUTH.INVALID_CREDENTIALS", "Invalid email or password.");

        if (!assistant.IsActive || !assistant.Doctor!.IsActive)
            return ApiResponse<TokenModel>.Fail("AUTH.ACCOUNT_INACTIVE", "Account is inactive.");

        var token = GenerateToken(assistant.Doctor!.Id, assistant.Email, assistant.Name,
            assistant.Doctor.Slug, UserRole.Assistant);

        return ApiResponse<TokenModel>.Success(token);
    }

    /// <summary>
    /// The platform admin isn't stored in the database: the account comes from the "Admin" section of the
    /// configuration, and login stays off until it has an email and a password of 12 characters or more.
    /// </summary>
    public ApiResponse<TokenModel> LoginAdmin(LoginModel model)
    {
        var email = _configuration["Admin:Email"];
        var password = _configuration["Admin:Password"];

        var isConfigured = !string.IsNullOrWhiteSpace(email) && password?.Length >= 12;
        if (!isConfigured
            || !string.Equals(email!.Trim(), model.Email.Trim(), StringComparison.OrdinalIgnoreCase)
            || !SecretEquals(password!, model.Password))
            return ApiResponse<TokenModel>.Fail("AUTH.INVALID_CREDENTIALS", "Invalid email or password.");

        var displayName = _configuration["Admin:DisplayName"];
        return ApiResponse<TokenModel>.Success(GenerateToken(
            null, email.Trim(), string.IsNullOrWhiteSpace(displayName) ? "Admin" : displayName, string.Empty, UserRole.Admin));
    }

    public async Task<ApiResponse<TokenModel>> RefreshTokenAsync(string token, string refreshToken)
    {
        // Simplified refresh — validate the expired token's claims and issue a new one
        var principal = GetPrincipalFromExpiredToken(token);
        if (principal == null)
            return ApiResponse<TokenModel>.Fail("AUTH.INVALID_TOKEN", "Invalid token.");

        var doctorIdClaim = principal.FindFirst("DoctorId")?.Value;
        if (doctorIdClaim == null || !int.TryParse(doctorIdClaim, out var doctorId))
            return ApiResponse<TokenModel>.Fail("AUTH.INVALID_TOKEN", "Invalid token claims.");

        var doctor = await _doctorRepo.GetByIdAsync(doctorId);
        if (doctor == null)
            return ApiResponse<TokenModel>.Fail("AUTH.DOCTOR_NOT_FOUND", "Doctor not found.");

        if (!doctor.IsActive)
            return ApiResponse<TokenModel>.Fail("AUTH.ACCOUNT_INACTIVE", "Account is inactive.");

        var roleClaim = principal.FindFirst(ClaimTypes.Role)?.Value;
        var role = roleClaim == "Assistant" ? UserRole.Assistant : UserRole.Doctor;

        var newToken = GenerateToken(doctor.Id, doctor.Email, doctor.DisplayName, doctor.Slug, role);
        return ApiResponse<TokenModel>.Success(newToken);
    }

    public async Task<bool> IsSlugAvailableAsync(string slug)
    {
        return !await _doctorRepo.FindByCondition(d => d.Slug == slug).AnyAsync();
    }

    // ── Private helpers ──

    private static bool SecretEquals(string expected, string actual) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)),
            SHA256.HashData(Encoding.UTF8.GetBytes(actual)));

    private TokenModel GenerateToken(int? doctorId, string email, string displayName, string slug, UserRole role)
    {
        var jwtKey = _configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key not configured.");
        var jwtIssuer = _configuration["Jwt:Issuer"] ?? "Sehatak";
        var jwtAudience = _configuration["Jwt:Audience"] ?? "Sehatak";
        var expirationHours = int.Parse(_configuration["Jwt:ExpirationHours"] ?? "24");

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Name, displayName),
            new Claim("Slug", slug),
            new Claim(ClaimTypes.Role, role.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        if (doctorId != null)
            claims.Add(new Claim("DoctorId", doctorId.Value.ToString()));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiration = DateTime.UtcNow.AddHours(expirationHours);

        var jwtToken = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtAudience,
            claims: claims,
            expires: expiration,
            signingCredentials: creds);

        return new TokenModel
        {
            Token = new JwtSecurityTokenHandler().WriteToken(jwtToken),
            RefreshToken = Guid.NewGuid().ToString("N"),
            Expiration = expiration,
            DoctorId = doctorId ?? 0,
            Role = role,
            DisplayName = displayName,
            Slug = slug
        };
    }

    private ClaimsPrincipal? GetPrincipalFromExpiredToken(string token)
    {
        var jwtKey = _configuration["Jwt:Key"]!;
        var tokenValidationParams = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = false
        };

        try
        {
            var principal = new JwtSecurityTokenHandler().ValidateToken(token, tokenValidationParams, out var securityToken);
            if (securityToken is not JwtSecurityToken jwtSecurityToken ||
                !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
                return null;
            return principal;
        }
        catch
        {
            return null;
        }
    }
}
