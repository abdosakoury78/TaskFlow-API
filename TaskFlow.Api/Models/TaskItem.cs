using System.ComponentModel.DataAnnotations;

public class TaskItem
{
    public int Id {get; set;}
    [Required]
    public string Title {get; set;}
    [Required, MaxLength(500)]
    public string Description {get; set;}
    public int ProjectId {get; set;}
    public int AssigneeId {get; set;}
    public TaskStatus Status {get; set;}
    public TaskPriority Priority {get; set;}
    public DateOnly DueDate {get; set;}
    public Project Project {get; set;}
    public User Assignee {get; set;}
    public ICollection<Notification> Notifications {get; set;}
}