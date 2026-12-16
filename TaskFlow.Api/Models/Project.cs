using System.ComponentModel.DataAnnotations;

public class Project
{
    public int Id {get; set;}
    [Required]
    public string Name {get; set;}
    [Required, MaxLength(500)]
    public string Description {get; set;}
    public ProjectStatus Status {get; set;}
    public int Progress {get; set;}
    public DateTime StartDate {get; set;}
    public int OwnerId {get; set;}
    public User Owner {get; set;}
    public ICollection<ProjectMember> ProjectMembers {get; set;}
    public ICollection<TaskItem> Tasks {get; set;}
}

