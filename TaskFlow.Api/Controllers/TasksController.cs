
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    private readonly AppDbContext _context;

    public TasksController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/tasks
    // Get all tasks assigned to the current user.
    [HttpGet]
    public async Task<ActionResult<List<TaskDTO>>> GetTasks(
        [FromQuery] string? taskName,
        [FromQuery] string? projectName,
        [FromQuery] TaskPriority? priority,
        [FromQuery] TaskStatus? status)
    {
        // Get the current user's ID from the JWT.
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        var tasks = await _context.Tasks
            .AsNoTracking()
            .Where(t => t.AssigneeId == userId)
            .Where(t => taskName == null ||
                t.Title.ToLower().Contains(taskName.ToLower()))
            .Where(t => projectName == null ||
                t.Project.Name.Contains(projectName))
            .Where(t => priority == null ||
                t.Priority == priority
                )
            .Where(t => status == null ||
                t.Status == status
                )
            .Select(t => new TaskDTO
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                projectName = t.Project.Name,
                ProjectId = t.ProjectId,
                AssigneeId = t.AssigneeId,
                Status = t.Status,
                Priority = t.Priority,
                DueDate = t.DueDate
            })
            .ToListAsync();

        return Ok(tasks);
    }

    // GET: api/tasks/{id}
    // Get one task if the current user belongs to its project.
    [HttpGet("{id}")]
    public async Task<ActionResult<TaskDTO>> GetTaskById(int id)
    {
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        // Find the task and return its data as a DTO.
        var task = await _context.Tasks
            .AsNoTracking()
            .Select(t => new TaskDTO
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                projectName = t.Project.Name,
                ProjectId = t.ProjectId,
                AssigneeId = t.AssigneeId,
                Status = t.Status,
                Priority = t.Priority,
                DueDate = t.DueDate
            })
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null)
            return NotFound();

        // Check if the current user belongs to the task's project.
        var isProjectMember = await _context.ProjectMembers
            .AnyAsync(pm =>
                pm.UserId == userId &&
                pm.ProjectId == task.ProjectId);

        if (!isProjectMember)
            return Forbid();

        return Ok(task);
    }

    // POST: api/tasks
    // Create a new task inside a project.
    [HttpPost]
    public async Task<ActionResult<TaskDTO>> CreateTask(
        CreateTaskDto createTaskDto)
    {
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        // Check if the selected project exists.
        var projectExists = await _context.Projects
            .AnyAsync(p => p.Id == createTaskDto.ProjectId);

        if (!projectExists)
            return BadRequest("Project does not exist.");

        // Only project members can create tasks.
        var isProjectMember = await _context.ProjectMembers
            .AnyAsync(pm =>
                pm.UserId == userId &&
                pm.ProjectId == createTaskDto.ProjectId);

        if (!isProjectMember)
            return Forbid();

        // Check if the assigned user exists.
        var userExists = await _context.Users
            .AnyAsync(u => u.Id == createTaskDto.AssigneeId);

        if (!userExists)
            return BadRequest("User doesn't exist.");

        // The assignee must belong to the selected project.
        var memberExists = await _context.ProjectMembers
            .AnyAsync(pm =>
                pm.UserId == createTaskDto.AssigneeId &&
                pm.ProjectId == createTaskDto.ProjectId);

        if (!memberExists)
            return BadRequest("User is not a member of this project.");

        // Validate task status and priority.
        if (!Enum.IsDefined(typeof(TaskStatus), createTaskDto.Status.Value))
            return BadRequest("Invalid task status.");

        if (!Enum.IsDefined(typeof(TaskPriority), createTaskDto.Priority.Value))
            return BadRequest("Invalid task priority.");

        // Create the task using the validated data.
        var task = new TaskItem
        {
            Title = createTaskDto.Title,
            Description = createTaskDto.Description,
            ProjectId = createTaskDto.ProjectId,
            AssigneeId = createTaskDto.AssigneeId,
            Status = createTaskDto.Status.Value,
            Priority = createTaskDto.Priority.Value,
            DueDate = createTaskDto.DueDate.Value
        };

        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        // Prepare the response DTO.
        var taskDto = new TaskDTO
        {
            Id = task.Id,
            Title = task.Title,
            Description = task.Description,
            projectName = task.Project.Name,
            ProjectId = task.ProjectId,
            AssigneeId = task.AssigneeId,
            Status = task.Status,
            Priority = task.Priority,
            DueDate = task.DueDate
        };

        return CreatedAtAction(
            nameof(GetTaskById),
            new { id = task.Id },
            taskDto
        );
    }

    // PUT: api/tasks/{id}
    // Update an existing task if the current user belongs to its project.
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTaskById(
        int id,
        UpdateTaskDto updateTaskDto)
    {
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        // Find the task.
        var task = await _context.Tasks
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null)
            return NotFound();

        // Check if the current user belongs to this task's project.
        var isProjectMember = await _context.ProjectMembers
            .AnyAsync(pm =>
                pm.UserId == userId &&
                pm.ProjectId == task.ProjectId);

        if (!isProjectMember)
            return Forbid();

        // Check if the new assignee exists.
        var userExists = await _context.Users
            .AnyAsync(u => u.Id == updateTaskDto.AssigneeId);

        if (!userExists)
            return BadRequest("User does not exist.");

        // The new assignee must belong to the same project.
        var memberExists = await _context.ProjectMembers
            .AnyAsync(pm =>
                pm.UserId == updateTaskDto.AssigneeId &&
                pm.ProjectId == task.ProjectId);

        if (!memberExists)
            return BadRequest("User is not a member of this project.");

        // Validate task status and priority.
        if (!Enum.IsDefined(typeof(TaskStatus), updateTaskDto.Status.Value))
            return BadRequest("Invalid task status.");

        if (!Enum.IsDefined(typeof(TaskPriority), updateTaskDto.Priority.Value))
            return BadRequest("Invalid task priority.");

        // Update task properties.
        task.Description = updateTaskDto.Description;
        task.Title = updateTaskDto.Title;
        task.AssigneeId = updateTaskDto.AssigneeId;
        task.Status = updateTaskDto.Status.Value;
        task.Priority = updateTaskDto.Priority.Value;
        task.DueDate = updateTaskDto.DueDate.Value;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/tasks/{id}
    // Delete a task if the current user belongs to its project.
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTaskById(int id)
    {
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        // Find the task.
        var task = await _context.Tasks
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null)
            return NotFound();

        // Check if the current user belongs to this task's project.
        var isProjectMember = await _context.ProjectMembers
            .AnyAsync(pm =>
                pm.UserId == userId &&
                pm.ProjectId == task.ProjectId);

        if (!isProjectMember)
            return Forbid();

        // Delete the task.
        _context.Remove(task);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
