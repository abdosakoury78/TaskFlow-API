using System.Reflection;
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

    [HttpGet]
    public async Task<ActionResult<List<ProjectDTO>>> GetProjects()
    {
        var projects = await _context.Projects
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
                    : (int)((double)p.Tasks.Count(t => t.Status == TaskStatus.Done)
                        / p.Tasks.Count() * 100)
            })
            .ToListAsync();

        return Ok(projects);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProjectDTO>> GetProjectById(int id)
    {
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
                    : (int)((double)p.Tasks.Count(t => t.Status == TaskStatus.Done)
                        / p.Tasks.Count() * 100)
            })
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null)
            return NotFound();

        return Ok(project);
    }

    [HttpPost]
    public async Task<ActionResult<ProjectDTO>> CreateProject(CreateProjectDto projectDto)
    {
        if (!Enum.IsDefined(typeof(ProjectStatus), projectDto.Status.Value))
            return BadRequest("Invalid project status.");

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

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProjectById(int id, UpdateProjectDto updateProjectDto)
    {
        var project = await _context.Projects.FirstOrDefaultAsync(p => p.Id == id);

        if(project == null) return NotFound();

        if (!Enum.IsDefined(typeof(ProjectStatus), updateProjectDto.Status.Value))
            return BadRequest("Invalid project status.");

        project.Name = updateProjectDto.Name;
        project.Description = updateProjectDto.Description;
        project.StartDate = updateProjectDto.StartDate.Value;
        project.Status = updateProjectDto.Status.Value;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProjectById(int id)
    {
        var project = await _context.Projects.FirstOrDefaultAsync(p => p.Id == id);

        if(project == null) return NotFound();

        _context.Remove(project);
        await _context.SaveChangesAsync();

        return NoContent();
    }


    [HttpGet("{id}/members")]
    public async Task<ActionResult<List<UserDto>>> GetMembersByProjectId(int id)
    {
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

        if(members == null || members.Count == 0)
            return NotFound();

        return Ok(members);
    }


    [HttpPost("{id}/members")]
    public async Task<ActionResult<ProjectMembersDto>> AddMember(int id, CreateProjectMembersDto createProjectMembersDto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == createProjectMembersDto.UserId);

        if(user == null) return NotFound();

        var projectExists = await _context.Projects
            .AnyAsync(p => p.Id == id);

        if (!projectExists) return NotFound();


        var memberExisted = await _context.ProjectMembers
                            .AnyAsync(pm => pm.UserId == createProjectMembersDto.UserId &&
                            pm.ProjectId == id);

        if(memberExisted) return Conflict("Member is Existed");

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
            new {id = newMember.ProjectId},
            newMemberDto
        );
    }


    [HttpDelete("{projectId}/members/{userId}")]
    public async Task<IActionResult> RemoveMember(int projectId, int userId)
    {
        var member = await _context.ProjectMembers
                    .FirstOrDefaultAsync(pm => pm.ProjectId == projectId && pm.UserId == userId);

        if(member == null) return NotFound();

        _context.ProjectMembers.Remove(member);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}