
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IConfiguration _configuration;

    public AuthController(
        AppDbContext context,
        IPasswordHasher<User> hasher,
        IConfiguration configuration)
    {
        _context = context;
        _hasher = hasher;
        _configuration = configuration;
    }

    // POST: api/auth/login
    // Verify user credentials and generate a JWT.
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto loginDto)
    {
        // Find the user by email.
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == loginDto.Email);

        if (user == null)
            return Unauthorized();

        // Compare the entered password with the stored password hash.
        var result = _hasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            loginDto.Password
        );

        if (result == PasswordVerificationResult.Failed)
            return Unauthorized();

        // Add user information to the token as claims.
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Name)
        };

        // Read the secret key from configuration.
        var jwtKey = _configuration["Jwt:Key"];
        var keyBytes = Convert.FromBase64String(jwtKey!);
        var securityKey = new SymmetricSecurityKey(keyBytes);

        // Define how the token will be signed.
        var credentials = new SigningCredentials(
            securityKey,
            SecurityAlgorithms.HmacSha256
        );

        // Set the token expiration time.
        var expires = DateTime.UtcNow.AddMinutes(30);

        // Create the JWT with the claims and signing credentials.
        var token = new JwtSecurityToken(
            claims: claims,
            expires: expires,
            signingCredentials: credentials
        );

        // Convert the JWT object into a string.
        var tokenString = new JwtSecurityTokenHandler()
            .WriteToken(token);

        // Return the token and its expiration time.
        return Ok(new
        {
            token = tokenString,
            expiresAt = expires
        });
    }

    // GET: api/auth/me
    // Get the identity of the currently authenticated user.
    [Authorize]
    [HttpGet("me")]
    public IActionResult GetUserIdenrity()
    {
        // Read user information from the JWT claims.
        return Ok(new
        {
            Id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            Email = User.FindFirst(ClaimTypes.Email)?.Value,
            Name = User.FindFirst(ClaimTypes.Name)?.Value
        });
    }

    // PUT: api/auth/change-password
    // Allow the authenticated user to change their password.
    [Authorize]
    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordDto changePasswordDto)
    {
        // Get the current user's ID from the JWT.
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userId, out int authenticatedUserId))
            return Unauthorized();

        // Find the authenticated user in the database.
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == authenticatedUserId);

        if (user == null)
            return NotFound();

        // Verify the current password before allowing a change.
        var result = _hasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            changePasswordDto.CurrentPassword
        );

        if (result == PasswordVerificationResult.Failed)
            return BadRequest("Incorrect current password.");

        // Hash the new password before storing it.
        user.PasswordHash = _hasher.HashPassword(
            user,
            changePasswordDto.NewPassword
        );

        await _context.SaveChangesAsync();

        return NoContent();
    }
}
