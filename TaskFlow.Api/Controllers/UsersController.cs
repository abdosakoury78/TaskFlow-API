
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

    // Get all members who share projects with the current user.
    [HttpGet]
    public async Task<ActionResult<List<MemberDTO>>> GetUsers()
    {
        // Get the current user's ID from the JWT.
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        // Get the IDs of projects the current user belongs to.
        var projectIds = _context.ProjectMembers
            .Where(pm => pm.UserId == userId)
            .Select(pm => pm.ProjectId);

        // Get users who belong to at least one of those projects.
        var members = await _context.Users
            .AsNoTracking()
            .Where(u => _context.ProjectMembers.Any(pm =>
                pm.UserId == u.Id &&
                projectIds.Contains(pm.ProjectId)))
            .Select(u => new MemberDTO
            {
                Id = u.Id,
                Name = u.Name,
                Initials = u.Initials,
                Email = u.Email,
                Role = u.Role,

                // Count tasks assigned to this member
                // within the accessible projects.
                TasksCount = _context.Tasks.Count(t =>
                    t.AssigneeId == u.Id &&
                    projectIds.Contains(t.ProjectId)),

                // Count completed tasks.
                DoneTasksCount = _context.Tasks.Count(t =>
                    t.AssigneeId == u.Id &&
                    projectIds.Contains(t.ProjectId) &&
                    t.Status == TaskStatus.Done),

                // Count tasks currently in progress.
                ActiveTasksCount = _context.Tasks.Count(t =>
                    t.AssigneeId == u.Id &&
                    projectIds.Contains(t.ProjectId) &&
                    t.Status == TaskStatus.InProgress),

                // Get the projects this member shares
                // with the current user.
                Projects = _context.ProjectMembers
                    .Where(pm =>
                        pm.UserId == u.Id &&
                        projectIds.Contains(pm.ProjectId))
                    .Select(pm => pm.Project.Name)
                    .ToList()
            })
            .ToListAsync();

        return Ok(members);
    }

    // Get the authenticated user's own profile.
    [HttpGet("{id}")]
    public async Task<ActionResult<UserDto>> GetUserById(int id)
    {
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        if (userId != id)
            return Forbid();

        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UserDto
            {
                Id = u.Id,
                Email = u.Email,
                Name = u.Name,
                Initials = u.Initials,
                Role = u.Role
            })
            .FirstOrDefaultAsync();

        if (user == null)
            return NotFound();

        return Ok(user);
    }

    // Update the authenticated user's own profile.
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateUserById(
        int id,
        UpdateUserDto updateUserDto)
    {
        var currentUserId =
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(currentUserId, out int authenticatedUserId))
            return Unauthorized();

        if (authenticatedUserId != id)
            return Forbid();

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
            return NotFound();

        // Check whether another user already uses this email.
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
