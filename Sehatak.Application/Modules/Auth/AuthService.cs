using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Sehatak.Application.Common;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Application.Constants;
using Sehatak.Core.Models;
using Sehatak.Core.Models.Auth;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.Auth;

using Doctor = Sehatak.Core.Entities.Doctor;
using Branch = Sehatak.Core.Entities.Branch;
using Assistant = Sehatak.Core.Entities.Assistant;

public class AuthService : IAuthService
{
    private readonly IGenericRepository<Doctor> _doctorRepo;
    private readonly IGenericRepository<Branch> _branchRepo;
    private readonly IGenericRepository<WorkingDay> _workingDayRepo;
    private readonly ISubscriptionService _subscriptionService;
    private readonly IGenericRepository<PageSection> _pageSectionRepo;
    private readonly IGenericRepository<PageText> _pageTextRepo;
    private readonly IGenericRepository<Assistant> _assistantRepo;
    private readonly IRefreshTokenRepository _refreshTokenRepo;
    private readonly IGenericRepository<Core.Entities.Lookup.Specialty> _specialtyRepo;
    private readonly IGenericRepository<Core.Entities.Lookup.City> _cityRepo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IConfiguration _configuration;
    private readonly SignInGuard _signInGuard;
    private readonly LimitOptions _limits;

    public AuthService(
        IGenericRepository<Doctor> doctorRepo,
        IGenericRepository<Branch> branchRepo,
        IGenericRepository<WorkingDay> workingDayRepo,
        ISubscriptionService subscriptionService,
        IGenericRepository<PageSection> pageSectionRepo,
        IGenericRepository<PageText> pageTextRepo,
        IGenericRepository<Assistant> assistantRepo,
        IRefreshTokenRepository refreshTokenRepo,
        IGenericRepository<Core.Entities.Lookup.Specialty> specialtyRepo,
        IGenericRepository<Core.Entities.Lookup.City> cityRepo,
        IUnitOfWork unitOfWork,
        IConfiguration configuration,
        SignInGuard signInGuard,
        LimitOptions limits)
    {
        _doctorRepo = doctorRepo;
        _branchRepo = branchRepo;
        _workingDayRepo = workingDayRepo;
        _subscriptionService = subscriptionService;
        _pageSectionRepo = pageSectionRepo;
        _pageTextRepo = pageTextRepo;
        _assistantRepo = assistantRepo;
        _refreshTokenRepo = refreshTokenRepo;
        _specialtyRepo = specialtyRepo;
        _cityRepo = cityRepo;
        _unitOfWork = unitOfWork;
        _configuration = configuration;
        _signInGuard = signInGuard;
        _limits = limits;
    }

    public async Task<ApiResponse<TokenModel>> RegisterAsync(RegisterModel model)
    {
        var workingDays = ValidateRegistration(model);
        if (!await _specialtyRepo.AnyAsync(s => s.Id == model.SpecialtyId && s.IsActive))
            throw new BusinessValidationException("Choose a specialty.", "SETTINGS.INVALID_SPECIALTY");
        if (model.CityId is { } cityId && !await _cityRepo.AnyAsync(c => c.Id == cityId && c.IsActive))
            throw new BusinessValidationException("Choose a city from the list.", "BRANCH.INVALID_CITY");

        // All or nothing: a failure halfway must not leave an account without a branch or a trial
        return await _unitOfWork.ExecuteInTransactionAsync(() => CreateAccountAsync(model, workingDays));
    }

    private async Task<ApiResponse<TokenModel>> CreateAccountAsync(RegisterModel model, List<WorkingDay> workingDays)
    {
        // Check email uniqueness
        if (await _doctorRepo.AnyAsync(d => d.Email.ToLower() == model.Email))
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
            PagePublishedAt = DateTime.UtcNow,
            YearsOfExperience = model.YearsOfExperience,
            IsActive = true,
            CreationDate = DateTime.UtcNow
        };

        await _doctorRepo.AddAsync(doctor);
        await _doctorRepo.SaveChangesAsync();

        // Create first branch from clinic step data
        var branch = new Branch
        {
            FkDoctorId = doctor.Id,
            Name = string.IsNullOrWhiteSpace(model.ClinicName) ? doctor.DisplayName : model.ClinicName.Trim(),
            Address = model.Address?.Trim(),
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
        foreach (var workingDay in workingDays)
            workingDay.FkBranchId = branch.Id;
        await _workingDayRepo.AddRangeAsync(workingDays);
        await _workingDayRepo.SaveChangesAsync();

        // The trial starts now, because publishing the page is the last step of the sign-up
        var trial = await _subscriptionService.CreateTrialAsync(doctor.Id);
        doctor.TrialEndDate = trial.ExpiresAt;

        // Create default page sections
        // A section without content doesn't show, so all of them start switched on
        for (var i = 0; i < PageSectionKeys.All.Length; i++)
        {
            await _pageSectionRepo.AddAsync(new PageSection
            {
                FkDoctorId = doctor.Id,
                SectionKey = PageSectionKeys.All[i],
                SortOrder = i,
                IsEnabled = true
            });
        }
        await _pageSectionRepo.SaveChangesAsync();

        // Create default page texts (ar + en)
        await _pageTextRepo.AddAsync(new PageText { FkDoctorId = doctor.Id, Language = "ar" });
        await _pageTextRepo.AddAsync(new PageText { FkDoctorId = doctor.Id, Language = "en" });
        await _pageTextRepo.SaveChangesAsync();

        // Generate token
        return ApiResponse<TokenModel>.Success(await SignInAsync(doctor));
    }

    /// <summary>Normalizes the request and returns its working days, or throws on a value the page can't use.</summary>
    private static List<WorkingDay> ValidateRegistration(RegisterModel model)
    {
        model.Email = model.Email.Trim().ToLowerInvariant();
        model.DisplayName = model.DisplayName.Trim();

        if (!MobileNumber.TryNormalize(model.Mobile, out var mobile))
            throw new BusinessValidationException("Enter a valid mobile number.", "BOOKING.INVALID_MOBILE");
        model.Mobile = mobile;

        if (!SlugRules.IsValid(model.Slug))
            throw new BusinessValidationException(
                "A link has 3 to 50 lowercase English letters, digits or hyphens.", "AUTH.INVALID_SLUG");
        if (!Enum.IsDefined(model.PageTemplate))
            throw new BusinessValidationException("Choose one of the templates.", "PROFILE_PAGE.INVALID_TEMPLATE");

        var days = new List<WorkingDay>();
        foreach (var day in model.WorkingDays ?? [])
        {
            if (day is null || !Enum.IsDefined(day.DayOfWeek) || days.Any(d => d.DayOfWeek == (int)day.DayOfWeek)
                || !TimeOnly.TryParse(day.FromTime, CultureInfo.InvariantCulture, out var from)
                || !TimeOnly.TryParse(day.ToTime, CultureInfo.InvariantCulture, out var to)
                || (day.IsActive && TimeSlotGenerator.StartMinute(from) >= TimeSlotGenerator.EndMinute(to)))
                throw new BusinessValidationException("The end of a day must come after its start.", "BRANCH.INVALID_HOURS");

            days.Add(new WorkingDay { DayOfWeek = (int)day.DayOfWeek, IsActive = day.IsActive, FromTime = from, ToTime = to });
        }

        return days;
    }


    public async Task<ApiResponse<TokenModel>> LoginAsync(LoginModel model)
    {
        _signInGuard.CountAttempt(UserRole.Doctor, model.Email);
        var email = model.Email.Trim().ToLowerInvariant();
        var doctor = await _doctorRepo.FirstOrDefaultAsync(d => d.Email.ToLower() == email);
        if (!IsPassword(model.Password, doctor?.PasswordHash) || doctor == null)
            return ApiResponse<TokenModel>.Fail("AUTH.INVALID_CREDENTIALS", "Invalid email or password.");

        if (!doctor.IsActive)
            return ApiResponse<TokenModel>.Fail("AUTH.ACCOUNT_INACTIVE", "Account is inactive.");

        return ApiResponse<TokenModel>.Success(await SignInAsync(doctor));
    }

    public async Task<ApiResponse<TokenModel>> LoginAssistantAsync(LoginModel model)
    {
        _signInGuard.CountAttempt(UserRole.Assistant, model.Email);
        var email = model.Email.Trim().ToLowerInvariant();
        var assistant = await _assistantRepo.FindByCondition(a => a.Email.ToLower() == email)
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync();

        if (!IsPassword(model.Password, assistant?.PasswordHash) || assistant == null)
            return ApiResponse<TokenModel>.Fail("AUTH.INVALID_CREDENTIALS", "Invalid email or password.");

        if (!assistant.IsActive || !assistant.Doctor!.IsActive)
            return ApiResponse<TokenModel>.Fail("AUTH.ACCOUNT_INACTIVE", "Account is inactive.");

        return ApiResponse<TokenModel>.Success(await SignInAsync(assistant.Doctor!, assistant));
    }

    /// <summary>
    /// The platform admin isn't stored in the database: the account comes from the "Admin" section of the
    /// configuration, and login stays off until it has an email and a password of 12 characters or more.
    /// </summary>
    public ApiResponse<TokenModel> LoginAdmin(LoginModel model)
    {
        _signInGuard.CountAttempt(UserRole.Admin, model.Email);
        var email = _configuration["Admin:Email"];
        var password = _configuration["Admin:Password"];

        var isConfigured = !string.IsNullOrWhiteSpace(email) && password?.Length >= 12;
        if (!isConfigured
            || !string.Equals(email!.Trim(), model.Email.Trim(), StringComparison.OrdinalIgnoreCase)
            || !SecretEquals(password!, model.Password))
            return ApiResponse<TokenModel>.Fail("AUTH.INVALID_CREDENTIALS", "Invalid email or password.");

        var displayName = _configuration["Admin:DisplayName"];
        return ApiResponse<TokenModel>.Success(GenerateToken(
            null, null, email.Trim(), string.IsNullOrWhiteSpace(displayName) ? "Admin" : displayName, string.Empty, UserRole.Admin));
    }

    public async Task<TokenModel> RefreshTokenAsync(string refreshToken)
    {
        var stored = await _refreshTokenRepo.GetByHashAsync(Hash(refreshToken))
            ?? throw InvalidRefreshToken();

        if (stored.RevokedAt != null)
        {
            // A used token came back, so a copy of it may have been stolen: end every sign-in of this account
            await _refreshTokenRepo.RevokeAllAsync(stored.FkDoctorId, stored.FkAssistantId);
            throw InvalidRefreshToken();
        }

        var isUsable = stored.ExpiresAt > DateTime.UtcNow
            && stored.Doctor!.IsActive
            && (stored.FkAssistantId == null || stored.Assistant!.IsActive);
        if (!isUsable || !await _refreshTokenRepo.ConsumeAsync(stored.Id))
            throw InvalidRefreshToken();

        return await SignInAsync(stored.Doctor!, stored.Assistant);
    }

    public async Task<TokenModel> ChangePasswordAsync(int doctorId, ChangePasswordModel model)
    {
        var doctor = await _doctorRepo.GetByIdAsync(doctorId)
            ?? throw new NotFoundException($"Doctor {doctorId} not found.");

        if (!BCrypt.Net.BCrypt.Verify(model.CurrentPassword, doctor.PasswordHash))
            throw new BusinessValidationException("The current password is wrong.", "AUTH.WRONG_PASSWORD");
        if (model.NewPassword == model.CurrentPassword)
            throw new BusinessValidationException("Choose a password you don't use now.", "AUTH.SAME_PASSWORD");

        return await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            doctor.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);
            doctor.PasswordChangedAt = PasswordStamp.Now;
            await _doctorRepo.SaveChangesAsync();
            await _refreshTokenRepo.RevokeAllAsync(doctorId, null);
            return await SignInAsync(doctor);
        });
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var stored = await _refreshTokenRepo.GetByHashAsync(Hash(refreshToken));
        if (stored != null) await _refreshTokenRepo.ConsumeAsync(stored.Id);
    }

    public async Task<bool> IsSlugAvailableAsync(string slug) =>
        SlugRules.IsValid(slug) && !await _doctorRepo.AnyAsync(d => d.Slug == slug);

    // ── Private helpers ──

    // Compared with when there is no account, so that answer takes as long as a wrong password
    private static readonly string NoAccountHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString());

    private static bool IsPassword(string password, string? hash) =>
        BCrypt.Net.BCrypt.Verify(password, hash ?? NoAccountHash) && hash != null;

    private static bool SecretEquals(string expected, string actual) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)),
            SHA256.HashData(Encoding.UTF8.GetBytes(actual)));

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static UnauthorizedException InvalidRefreshToken() =>
        new("The session has ended. Sign in again.", "AUTH.SESSION_ENDED");

    /// <summary>Issues an access token together with a stored, single-use refresh token.</summary>
    private async Task<TokenModel> SignInAsync(Doctor doctor, Assistant? assistant = null)
    {
        var token = assistant == null
            ? GenerateToken(doctor.Id, null, doctor.Email, doctor.DisplayName, doctor.Slug, UserRole.Doctor)
            : GenerateToken(doctor.Id, assistant.Id, assistant.Email, assistant.Name, doctor.Slug, UserRole.Assistant);

        var specialty = await _specialtyRepo.GetByIdAsync(doctor.FkSpecialtyId);
        token.SpecialtyName = specialty?.Name;
        token.SpecialtyNameAr = specialty?.NameAr;

        token.RefreshToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        await _refreshTokenRepo.AddAsync(new RefreshToken
        {
            FkDoctorId = doctor.Id,
            FkAssistantId = assistant?.Id,
            TokenHash = Hash(token.RefreshToken),
            ExpiresAt = DateTime.UtcNow.AddDays(_limits.StaySignedInDays)
        });
        await _refreshTokenRepo.SaveChangesAsync();

        return token;
    }

    private TokenModel GenerateToken(int? doctorId, int? assistantId, string email, string displayName, string slug, UserRole role)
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
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)
        };
        if (doctorId != null)
            claims.Add(new Claim("DoctorId", doctorId.Value.ToString()));
        if (assistantId != null)
            claims.Add(new Claim("AssistantId", assistantId.Value.ToString()));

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
            Expiration = expiration,
            DoctorId = doctorId ?? 0,
            Role = role,
            DisplayName = displayName,
            Slug = slug
        };
    }
}
