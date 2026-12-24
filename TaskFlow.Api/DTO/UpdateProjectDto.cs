using System.ComponentModel.DataAnnotations;

public class UpdateProjectDto
{
    [Required, MaxLength(100)]
    public string Name {get; set;}
    [Required, MaxLength(500)]
    public string Description {get; set;}
    [Required]
    public ProjectStatus? Status {get; set;}
    [Required]
    public DateOnly? StartDate {get; set;}
}