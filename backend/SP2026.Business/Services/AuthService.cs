using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.DataProtection;
using SP2026.Business.Exceptions;
using SP2026.Business.Exceptions.TokenExceptions;
using SP2026.Business.Interfaces;
using SP2026.Business.Models;
using SP2026.Infrastructure.Entities;
using SP2026.Infrastructure.Interfaces;
using SP2026.Infrastructure.Repositories.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SP2026.Business.Services;

public class AuthService : IAuthService
{
    private readonly IRepository<User> _userRepository;
    private readonly IConfiguration _configuration;
    private readonly IEncryptService _encryptPassword;
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IEmailService _emailService;
    private static readonly string FakeHash = BCrypt.Net.BCrypt.HashPassword("fake_password_for_timing");
    public AuthService(IRepository<User> userRepository, IConfiguration configuration, IEncryptService encryptPassword, IDataProtectionProvider dataProtectionProvider, IEmailService emailService)
    {
        _userRepository = userRepository;
        _configuration = configuration;
        _encryptPassword = encryptPassword;
        _dataProtectionProvider = dataProtectionProvider;
        _emailService = emailService;
    }

    public async Task RegisterAsync(RegisterModel model)
    {
        if (await EmailExistsAsync(model.Email))
            throw new BusinessException("Email already in use");

        var user = new User
        {
            Name = model.Name,
            Email = model.Email,
            HashPassword = _encryptPassword.EncryptPassword(model.Password),
            IsAdmin = false
        };

            await _userRepository.AddAsync(user);
            await _userRepository.SaveChangesAsync();
    }

    public async Task<AuthResponseModel> LoginAsync(LoginModel model)
    {
        var user = (await _userRepository.FindAsync(u => u.Email == model.Email)).FirstOrDefault();
        var hashToCheck = user?.HashPassword ?? FakeHash;
        var passwordValid = _encryptPassword.VerifyPassword(model.Password, hashToCheck);

        if (user == null || !passwordValid)
            throw new BusinessException("Invalid email or password");

        return GenerateTokens(user);
    }

    private string GenerateToken(User user, DateTime expires, string tokenType)
    {
        var adminEmails = _configuration.GetSection("AdminEmails").Get<string[]>() ?? Array.Empty<string>();
        bool isAdmin = user.IsAdmin || adminEmails.Contains(user.Email, StringComparer.OrdinalIgnoreCase);

        var claims = new[]
        {
        new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
        new Claim(JwtRegisteredClaimNames.Name, user.Name),
        new Claim(JwtRegisteredClaimNames.Email, user.Email),
        new Claim(ClaimTypes.Role, isAdmin ? "Admin" : "User"),
        new Claim("token_type", tokenType)
    };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: expires,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private AuthResponseModel GenerateTokens(User user)
    {
        var accessToken = GenerateToken(user, DateTime.UtcNow.AddMinutes(int.Parse(_configuration["Jwt:ExpireMinutes"]!)), "access");
        var refreshToken = GenerateToken(user, DateTime.UtcNow.AddDays(int.Parse(_configuration["Jwt:RefreshExpireDays"]!)), "refresh");

        return new AuthResponseModel
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            UserName = user.Name,
            UserId = user.Id.ToString(),
        };
    }

    public async Task<AuthResponseModel> RefreshAsync(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new InvalidTokenException("Refresh token is required.");

        var handler = new JwtSecurityTokenHandler();
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));

        ClaimsPrincipal principal;
        try
        {
            principal = handler.ValidateToken(refreshToken, new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = _configuration["Jwt:Issuer"],
                    ValidAudience = _configuration["Jwt:Audience"],
                    IssuerSigningKey = key
                    }, out _);
        }
        catch (SecurityTokenException ex)
        {
            throw new InvalidTokenException($"JWT validation failed: {ex.Message}");
        }

        if (principal.FindFirst("token_type")?.Value != "refresh")
            throw new InvalidRefreshTokenTypeException();

        var userId = Guid.Parse(principal.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var user = (await _userRepository.FindAsync(u => u.Id == userId)).FirstOrDefault();
        if (user is null)
            throw new BusinessException("User not found");

        return GenerateTokens(user);
    }
    public async Task<bool> EmailExistsAsync(string email)
    {
        return (await _userRepository.FindAsync(u =>u.Email == email)).Any();
    }
    public async Task<bool> NameExistsAsync(string name)
    {
        return (await _userRepository.FindAsync(u => u.Name == name)).Any();
    }

    public async Task ForgotPasswordAsync(string email)
    {
        var users = await _userRepository.GetAllAsync();
        var user = users.FirstOrDefault(u => u.Email == email);

        if (user == null) return;

        var protector = _dataProtectionProvider
            .CreateProtector("PasswordReset")
            .ToTimeLimitedDataProtector();
        var token = protector.Protect(user.Email, lifetime: TimeSpan.FromHours(1));

        var encodedToken = Uri.EscapeDataString(token);
        var resetLink = $"http://localhost:4200/reset-password?email={user.Email}&token={encodedToken}";

        var emailBody = $@"
    <div style='font-family: ""Segoe UI"", Roboto, Helvetica, Arial, sans-serif; background-color: #f3f4f6; padding: 40px 20px; text-align: center;'>
        <div style='background-color: #ffffff; max-width: 500px; margin: 0 auto; padding: 30px; border-radius: 12px; box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.1); text-align: left;'>
            
            <h2 style='color: #1f2937; margin-top: 0; font-size: 24px; text-align: center;'>Hello, {user.Name}!</h2>
            
            <p style='color: #4b5563; font-size: 16px; line-height: 1.6; margin-bottom: 25px; text-align: center;'>
                We received a request to reset the password for your <strong>CityFix</strong> account.
            </p>
            
            <div style='text-align: center;'>
                <a href='{resetLink}' style='display: inline-block; background-color: #2563eb; color: #ffffff; text-decoration: none; padding: 14px 28px; border-radius: 6px; font-weight: 600; font-size: 16px;'>
                    Reset Password
                </a>
            </div>
            
            <p style='color: #6b7280; font-size: 14px; margin-top: 30px; line-height: 1.5; text-align: center;'>
                This link is valid for 1 hour.<br>
                If you didn't request this, you can safely ignore this email.
            </p>
            
        </div>
    </div>";

        await _emailService.SendEmailAsync(user.Email, "Password Reset Request", emailBody);
    }

    public async Task ResetPasswordAsync(ResetPasswordModel model)
    {
        var protector = _dataProtectionProvider
            .CreateProtector("PasswordReset")
            .ToTimeLimitedDataProtector();

        string tokenEmail;
        try
        {
            // Unprotect throws if the token was tampered with, signed with a
            // different key, or has passed its embedded expiry.
            tokenEmail = protector.Unprotect(Uri.UnescapeDataString(model.Token));
        }
        catch (Exception)
        {
            throw new BusinessException("Invalid or expired password reset request.");
        }

        if (!string.Equals(tokenEmail, model.Email, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("Invalid or expired password reset request.");

        var users = await _userRepository.GetAllAsync();
        var user = users.FirstOrDefault(u => u.Email == model.Email)
                   ?? throw new BusinessException("Invalid or expired password reset request.");

        user.HashPassword = _encryptPassword.EncryptPassword(model.NewPassword);

        _userRepository.Update(user);
        await _userRepository.SaveChangesAsync();
    }

}
