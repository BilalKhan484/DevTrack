namespace DevTrack.Models.Entities
{
    public enum TaskPriority
    {
        Low,
        Medium,
        High,
        Critical
    }

    public enum TaskStatusEnum
    {
        Todo,
        InProgress,
        Done
    }

    public class ProjectTask : BaseEntity
    {
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public TaskPriority Priority { get; set; } = TaskPriority.Medium;
        public TaskStatusEnum Status { get; set; } = TaskStatusEnum.Todo;
        public DateTime? DueDate { get; set; }

        // Foreign Key
        public int ProjectId { get; set; }

        // Navigation
        public Project Project { get; set; } = null!;
    }
}