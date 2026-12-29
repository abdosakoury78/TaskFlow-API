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

        bool result = int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int ownerId);
        var project = new Project
        {
            Name = projectDto.Name,
            Description = projectDto.Description,
            Status = projectDto.Status.Value,
            StartDate = projectDto.StartDate.Value,
            OwnerId = result? ownerId : 1
        };

        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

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
}