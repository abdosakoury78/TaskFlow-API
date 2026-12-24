using System.ComponentModel.DataAnnotations;

public class UpdateTaskDto
{
    [Required]
    [MaxLength(100)]
    public string Title { get; set; }

    [Required]
    [MaxLength(500)]
    public string Description { get; set; }

    [Range(1, int.MaxValue)]
    public int AssigneeId { get; set; }
    [Required]

    public TaskStatus? Status { get; set; }
    [Required]

    public TaskPriority? Priority { get; set; }
    [Required]

    public DateOnly? DueDate { get; set; }
}