
using Microsoft.EntityFrameworkCore;

public class AppDbContext : DbContext
{
    // Define the database tables.
    public DbSet<User> Users { get; set; }
    public DbSet<Project> Projects { get; set; }
    public DbSet<ProjectMember> ProjectMembers { get; set; }
    public DbSet<TaskItem> Tasks { get; set; }
    public DbSet<Notification> Notifications { get; set; }

    // Receive the database configuration from Program.cs.
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options) { }

    // Configure relationships, indexes, and database rules.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Each user must have a unique email address.
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // A project can have many tasks.
        // Deleting a project also deletes its tasks.
        modelBuilder.Entity<TaskItem>()
            .HasOne(t => t.Project)
            .WithMany(p => p.Tasks)
            .HasForeignKey(t => t.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        // A user can be assigned many tasks.
        // Prevent deleting a user while they still have assigned tasks.
        modelBuilder.Entity<TaskItem>()
            .HasOne(t => t.Assignee)
            .WithMany(u => u.AssignedTasks)
            .HasForeignKey(t => t.AssigneeId)
            .OnDelete(DeleteBehavior.Restrict);

        // A project can have many members.
        // Deleting a project also deletes its membership records.
        modelBuilder.Entity<ProjectMember>()
            .HasOne(pm => pm.Project)
            .WithMany(p => p.ProjectMembers)
            .HasForeignKey(pm => pm.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        // A user can belong to many projects.
        // Deleting a user also deletes their membership records.
        modelBuilder.Entity<ProjectMember>()
            .HasOne(pm => pm.User)
            .WithMany(u => u.ProjectMembers)
            .HasForeignKey(pm => pm.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Each project has one owner.
        // Prevent deleting a user who still owns projects.
        modelBuilder.Entity<Project>()
            .HasOne(p => p.Owner)
            .WithMany(u => u.OwnedProjects)
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        // A notification has an actor (the user who triggered it).
        // Prevent deleting a user who has sent notifications.
        modelBuilder.Entity<Notification>()
            .HasOne(n => n.Actor)
            .WithMany(u => u.SentNotifications)
            .HasForeignKey(n => n.ActorId)
            .OnDelete(DeleteBehavior.Restrict);

        // A notification has a recipient (the user who receives it).
        // Prevent deleting a user who has received notifications.
        modelBuilder.Entity<Notification>()
            .HasOne(n => n.Recipient)
            .WithMany(u => u.ReceivedNotifications)
            .HasForeignKey(n => n.RecipientId)
            .OnDelete(DeleteBehavior.Restrict);

        // A task can have many notifications.
        // Deleting a task also deletes its notifications.
        modelBuilder.Entity<Notification>()
            .HasOne(n => n.Task)
            .WithMany(t => t.Notifications)
            .HasForeignKey(n => n.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        // Prevent the same user from being added
        // to the same project more than once.
        modelBuilder.Entity<ProjectMember>()
            .HasIndex(pm => new { pm.UserId, pm.ProjectId })
            .IsUnique();

        // Store ProjectStatus enum values as strings in the database.
        modelBuilder.Entity<Project>()
            .Property(p => p.Status)
            .HasConversion<string>();

        // Store TaskStatus enum values as strings in the database.
        modelBuilder.Entity<TaskItem>()
            .Property(t => t.Status)
            .HasConversion<string>();

        // Store TaskPriority enum values as strings in the database.
        modelBuilder.Entity<TaskItem>()
            .Property(t => t.Priority)
            .HasConversion<string>();
    }
}
