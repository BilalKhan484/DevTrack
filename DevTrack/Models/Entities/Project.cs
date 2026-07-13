namespace DevTrack.Models.Entities
{
    public enum ProjectStatus
    {
        Planning,
        InProgress,
        Completed,
        OnHold
    }

    public class Project : BaseEntity
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public ProjectStatus Status { get; set; } = ProjectStatus.Planning;
        public DateTime? Deadline { get; set; }
        public string UserId { get; set; } = string.Empty; // Links to logged in user

        // Navigation
        public ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();
    }
}