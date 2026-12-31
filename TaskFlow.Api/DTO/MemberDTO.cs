public class MemberDTO
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Initials { get; set; }
    public string Email { get; set; }
    public string Role { get; set; }

    public int TasksCount { get; set; }
    public int DoneTasksCount { get; set; }
    public int ActiveTasksCount { get; set; }

    public List<string> Projects { get; set; }
}