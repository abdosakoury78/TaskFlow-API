public class TaskDTO
{
    public int Id {get; set;}
    public string Title {get; set;}
    public string Description {get; set;}
    public int ProjectId {get; set;}
    public int AssigneeId {get; set;}
    public string projectName {get; set;}
    public TaskStatus Status {get; set;}
    public TaskPriority Priority {get; set;}
    public DateOnly DueDate {get; set;}
}