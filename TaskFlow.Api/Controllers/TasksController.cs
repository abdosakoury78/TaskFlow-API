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

    [HttpGet]
    public async Task<ActionResult<List<TaskDTO>>> GetTasks()
    {
        var tasks = await _context.Tasks.AsNoTracking()
                    .Select(t => new TaskDTO
                    {
                        Id = t.Id,
                        Title = t.Title,
                        Description = t.Description,
                        ProjectId = t.ProjectId,
                        AssigneeId = t.AssigneeId,
                        Status = t.Status,
                        Priority = t.Priority,
                        DueDate = t.DueDate
                    })
                    .ToListAsync();

        return Ok(tasks);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<TaskDTO>> GetTaskById(int id)
    {
        var task = await _context.Tasks.AsNoTracking()
                    .Select(t => new TaskDTO
                    {
                        Id = t.Id,
                        Title = t.Title,
                        Description = t.Description,
                        ProjectId = t.ProjectId,
                        AssigneeId = t.AssigneeId,
                        Status = t.Status,
                        Priority = t.Priority,
                        DueDate = t.DueDate
                    }).FirstOrDefaultAsync(t => t.Id == id);

        if (task == null) return NotFound();

        return Ok(task);
    }

    [HttpPost]
    public async Task<ActionResult<TaskDTO>> CreateTask(CreateTaskDto createTaskDto)
    {
        var projectExists = await _context.Projects
            .AnyAsync(p => p.Id == createTaskDto.ProjectId);

        if (!projectExists)
            return BadRequest("Project does not exist.");

        var userExists = await _context.Users
            .AnyAsync(u => u.Id == createTaskDto.AssigneeId);

        if (!userExists) return BadRequest("User doesn't exist.");

        if (!Enum.IsDefined(typeof(TaskStatus), createTaskDto.Status.Value))
            return BadRequest("Invalid task status.");

        if (!Enum.IsDefined(typeof(TaskPriority), createTaskDto.Priority.Value))
            return BadRequest("Invalid task priority.");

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

        var taskDto = new TaskDTO
        {
            Id = task.Id,
            Title = task.Title,
            Description = task.Description,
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

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTaskById(int id, UpdateTaskDto updateTaskDto)
    {
        var task = await _context.Tasks
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null)
            return NotFound();

        var userExists = await _context.Users
            .AnyAsync(u => u.Id == updateTaskDto.AssigneeId);

        if (!userExists)
            return BadRequest("User does not exist.");

        if (!Enum.IsDefined(typeof(TaskStatus), updateTaskDto.Status.Value))
            return BadRequest("Invalid task status.");

        if (!Enum.IsDefined(typeof(TaskPriority), updateTaskDto.Priority.Value))
            return BadRequest("Invalid task priority.");

        task.Description = updateTaskDto.Description;
        task.Title = updateTaskDto.Title;
        task.AssigneeId = updateTaskDto.AssigneeId;
        task.Status = updateTaskDto.Status.Value;
        task.Priority = updateTaskDto.Priority.Value;
        task.DueDate = updateTaskDto.DueDate.Value;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTaskById(int id)
    {
        var task = await _context.Tasks.FirstOrDefaultAsync(t => t.Id == id);

        if (task == null) return NotFound();

        _context.Remove(task);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}