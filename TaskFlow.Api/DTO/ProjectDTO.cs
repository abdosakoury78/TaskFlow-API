public class ProjectDTO
{
    public int Id {get; set;}
    public string Name {get; set;}
    public string Description {get; set;}
    public ProjectStatus Status {get; set;}
    public int Progress {get; set;}
    public DateOnly StartDate {get; set;}
    public int OwnerId {get; set;}
}