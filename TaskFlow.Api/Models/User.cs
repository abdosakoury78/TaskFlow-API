using System.ComponentModel.DataAnnotations;

public class User
{
    public int Id {get; set;}
    [Required, MaxLength(100)]
    public string Name {get; set;}
    [Required, EmailAddress, MaxLength(100)]
    public string Email {get; set;}
    [Required, MinLength(6)]
    public string PasswordHash {get; set;}
    [Required, MaxLength(50)]
    public string Role {get; set;}
    public string Initials {get; set;}
    public ICollection<ProjectMember> ProjectMembers { get; set; }
    public ICollection<TaskItem> AssignedTasks {get; set;}
    public ICollection<Project> OwnedProjects {get; set;}
    public ICollection<Notification> ReceivedNotifications {get; set;}
    public ICollection<Notification> SentNotifications {get; set;}
}