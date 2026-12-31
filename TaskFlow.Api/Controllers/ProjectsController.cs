
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ProjectsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ProjectsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/projects
    // Get all projects that belong to the current user.
    [HttpGet]
    public async Task<ActionResult<List<ProjectDTO>>> GetProjects(
        [FromQuery] string? projectName)
    {
        // Get the current user's ID from the JWT.
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        var projects = await _context.ProjectMembers
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .Where(p => projectName == null ||
                p.Project.Name.ToLower().Contains(projectName.ToLower()))
            .Select(p => new ProjectDTO
            {
                Id = p.ProjectId,
                Name = p.Project.Name,
                Description = p.Project.Description,
                Status = p.Project.Status,
                StartDate = p.Project.StartDate,
                OwnerId = p.Project.OwnerId,

                // Calculate project progress from completed tasks.
                Progress = p.Project.Tasks.Count() == 0
                    ? 0
                    : (int)((double)p.Project.Tasks.Count(
                        t => t.Status == TaskStatus.Done)
                        / p.Project.Tasks.Count() * 100)
            })
            .ToListAsync();

        return Ok(projects);
    }

    // GET: api/projects/{id}
    // Get one project if the current user is a member.
    [HttpGet("{id}")]
    public async Task<ActionResult<ProjectDTO>> GetProjectById(int id)
    {
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        // Find the project and return its data as a DTO.
        var project = await _context.Projects
            .AsNoTracking()
            .Select(p => new ProjectDTO
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Status = p.Status,
                StartDate = p.StartDate,
                OwnerId = p.OwnerId,

                Progress = p.Tasks.Count() == 0
                    ? 0
                    : (int)((double)p.Tasks.Count(
                        t => t.Status == TaskStatus.Done)
                        / p.Tasks.Count() * 100)
            })
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null)
            return NotFound();

        // Check if the current user belongs to this project.
        var isProjectMember = await _context.ProjectMembers
            .AnyAsync(pm =>
                pm.UserId == userId &&
                pm.ProjectId == project.Id);

        if (!isProjectMember)
            return Forbid();

        return Ok(project);
    }

    // POST: api/projects
    // Create a new project and add its owner as a member.
    [HttpPost]
    public async Task<ActionResult<ProjectDTO>> CreateProject(
        CreateProjectDto projectDto)
    {
        // Validate the project status.
        if (!Enum.IsDefined(typeof(ProjectStatus), projectDto.Status.Value))
            return BadRequest("Invalid project status.");

        // The current user becomes the project owner.
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int ownerId))
        {
            return Unauthorized();
        }

        var project = new Project
        {
            Name = projectDto.Name,
            Description = projectDto.Description,
            Status = projectDto.Status.Value,
            StartDate = projectDto.StartDate.Value,
            OwnerId = ownerId
        };

        // Save the project and its owner membership together.
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            _context.Projects.Add(project);
            await _context.SaveChangesAsync();

            var newMember = new ProjectMember
            {
                ProjectId = project.Id,
                UserId = project.OwnerId
            };

            _context.ProjectMembers.Add(newMember);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        // Prepare the response DTO.
        var projectDTO = new ProjectDTO
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            Status = project.Status,
            Progress = 0,
            StartDate = project.StartDate,
            OwnerId = project.OwnerId
        };

        return CreatedAtAction(
            nameof(GetProjectById),
            new { id = project.Id },
            projectDTO
        );
    }

    // PUT: api/projects/{id}
    // Only the project owner can update it.
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProjectById(
        int id,
        UpdateProjectDto updateProjectDto)
    {
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        var project = await _context.Projects
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null)
            return NotFound();

        // Check if the current user owns the project.
        if (project.OwnerId != userId)
            return Forbid();

        if (!Enum.IsDefined(typeof(ProjectStatus), updateProjectDto.Status.Value))
            return BadRequest("Invalid project status.");

        // Update project properties.
        project.Name = updateProjectDto.Name;
        project.Description = updateProjectDto.Description;
        project.StartDate = updateProjectDto.StartDate.Value;
        project.Status = updateProjectDto.Status.Value;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/projects/{id}
    // Only the project owner can delete it.
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProjectById(int id)
    {
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        var project = await _context.Projects
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null)
            return NotFound();

        // Check project ownership.
        if (project.OwnerId != userId)
            return Forbid();

        _context.Remove(project);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    // GET: api/projects/{id}/members
    // Get all members if the current user belongs to the project.
    [HttpGet("{id}/members")]
    public async Task<ActionResult<List<UserDto>>> GetMembersByProjectId(int id)
    {
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        // Check if the project exists.
        var projectExists = await _context.Projects
            .AnyAsync(p => p.Id == id);

        if (!projectExists)
            return NotFound();

        // Check if the current user is a project member.
        var isProjectMember = await _context.ProjectMembers
            .AnyAsync(pm => pm.ProjectId == id && pm.UserId == userId);

        if (!isProjectMember)
            return Forbid();

        // Retrieve all project members.
        var members = await _context.ProjectMembers
            .AsNoTracking()
            .Where(pm => pm.ProjectId == id)
            .Select(pm => new UserDto
            {
                Id = pm.User.Id,
                Name = pm.User.Name,
                Email = pm.User.Email,
                Role = pm.User.Role,
                Initials = pm.User.Initials
            })
            .ToListAsync();

        return Ok(members);
    }

    // POST: api/projects/{id}/members
    // Only the project owner can add new members.
    [HttpPost("{id}/members")]
    public async Task<ActionResult<ProjectMembersDto>> AddMember(
        int id,
        CreateProjectMembersDto createProjectMembersDto)
    {
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        // Check if the project exists.
        var project = await _context.Projects
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null)
            return NotFound();

        // Check if the current user owns the project.
        if (project.OwnerId != userId)
            return Forbid();

        // Check if the user we want to add exists.
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == createProjectMembersDto.UserId);

        if (user == null)
            return NotFound();

        // Prevent adding the same user twice.
        var memberExisted = await _context.ProjectMembers
            .AnyAsync(pm =>
                pm.UserId == createProjectMembersDto.UserId &&
                pm.ProjectId == id);

        if (memberExisted)
            return Conflict("Member already exists.");

        // Create the membership record.
        var newMember = new ProjectMember
        {
            ProjectId = id,
            UserId = createProjectMembersDto.UserId
        };

        _context.ProjectMembers.Add(newMember);
        await _context.SaveChangesAsync();

        var newMemberDto = new ProjectMembersDto
        {
            ProjectId = newMember.ProjectId,
            UserId = newMember.UserId
        };

        return CreatedAtAction(
            nameof(GetMembersByProjectId),
            new { id = newMember.ProjectId },
            newMemberDto
        );
    }

    // DELETE: api/projects/{projectId}/members/{userId}
    // Only the project owner can remove other members.
    [HttpDelete("{projectId}/members/{userId}")]
    public async Task<IActionResult> RemoveMember(int projectId, int userId)
    {
        // Get the ID of the user making the request.
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int userAuthId))
        {
            return Unauthorized();
        }

        // Check if the project exists.
        var project = await _context.Projects
            .FirstOrDefaultAsync(p => p.Id == projectId);

        if (project == null)
            return NotFound();

        // Only the owner can remove members.
        if (project.OwnerId != userAuthId)
            return Forbid();

        // Prevent the owner from removing themselves.
        if (userId == project.OwnerId)
            return BadRequest("Project owner cannot remove themselves.");

        // Find the membership record.
        var member = await _context.ProjectMembers
            .FirstOrDefaultAsync(pm =>
                pm.ProjectId == projectId &&
                pm.UserId == userId);

        if (member == null)
            return NotFound();

        // Remove the membership, not the actual user.
        _context.ProjectMembers.Remove(member);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
