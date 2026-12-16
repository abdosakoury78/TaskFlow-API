using Microsoft.AspNetCore.Mvc;
[ApiController]
[Route("api/[controller]")]
public class ProjectsController : ControllerBase
{
    List<Project> projects = new List<Project>
    {
        new Project
        {
            Id = 1,
            Name = "E-commerce Platform",
            Description = "Build a complete e-commerce application with product management, shopping cart, authentication, and checkout.",
            Status = ProjectStatus.Active,
            Progress = 75,
            StartDate = DateTime.Now.AddDays(-10),
            OwnerId = 1
        },
        new Project
        {
            Id = 2,
            Name = "TaskFlow Dashboard",
            Description = "Create a task management dashboard for tracking projects, tasks, team members, and deadlines.",
            Status = ProjectStatus.Active,
            Progress = 50,
            StartDate = DateTime.Now.AddDays(-20),
            OwnerId = 1
        },
		new Project 
		{
			Id = 3,
			Name = "Portfolio Website",
            Description = "Build a responsive portfolio website to showcase projects and professional experience.",
            Status = ProjectStatus.Active,
            Progress = 20,
            StartDate = DateTime.Now.AddDays(-15),
            OwnerId = 1			
		}
    };

    [HttpGet]
    public IActionResult GetProjects()
    {
        return Ok(projects);
    }

    [HttpGet("{id}")]
    public ActionResult<ProjectDTO> GetProjectById(int id)
    {
        var project = projects.FirstOrDefault(p => p.Id == id);

        if(project == null)
        {
            return NotFound();
        }

        return Ok(project);
    }
}