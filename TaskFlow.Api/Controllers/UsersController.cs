using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _context;

    public UsersController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<List<UserDto>>> GetUsers()
    {
        var users = await _context.Users.AsNoTracking()
                    .Select(u => new UserDto
                    {
                        Id = u.Id,
                        Name = u.Name,
                        Initials = u.Initials,
                        Email = u.Email,
                        Role = u.Role
                    })
                    .ToListAsync();
        return Ok(users);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<UserDto>> GetUserById(int id)
    {
        var user = await _context.Users.AsNoTracking()
                    .Select(u => new UserDto
                    {
                        Id = u.Id,
                        Email = u.Email,
                        Name = u.Name,
                        Initials = u.Initials,
                        Role = u.Role
                    }).FirstOrDefaultAsync(u => u.Id == id);

        if(user == null) return NotFound();

        return Ok(user);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateUserById(
        int id, UpdateUserDto updateUserDto)
    {
        var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(currentUserId, out int authenticatedUserId))
            return Unauthorized();

        if (authenticatedUserId != id)
            return Forbid();

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
            return NotFound();

        var emailExists = await _context.Users
            .AnyAsync(u => u.Email == updateUserDto.Email && u.Id != id);

        if (emailExists)
            return Conflict("This email is already used.");

        user.Name = updateUserDto.Name;
        user.Email = updateUserDto.Email;
        user.Initials = updateUserDto.Initials;

        await _context.SaveChangesAsync();

        return NoContent();
    }
}