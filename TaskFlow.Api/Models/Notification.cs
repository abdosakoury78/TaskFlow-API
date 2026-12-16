using System.ComponentModel.DataAnnotations;

public class Notification
{
    public int Id {get; set;}
    [Required]
    public string Type {get; set;}
    public int RecipientId {get; set;}
    public int ActorId {get; set;}
    public int TaskId {get; set;}
    public bool Read {get; set;}
    public DateTime CreatedAt {get; set;}
    public User Recipient {get; set;}
    public User Actor {get; set;}
    public TaskItem Task {get; set;}
}