namespace DevTrack.Models.Entities
{
    public enum TopicStatus
    {
        NotStarted,
        InProgress,
        Completed
    }

    public class RoadmapTopic : BaseEntity
    {
        public string Title { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public TopicStatus Status { get; set; } = TopicStatus.NotStarted;
        public int Order { get; set; } // Controls display order of topics

        // Foreign Key
        public int RoadmapId { get; set; }

        // Navigation
        public LearningRoadmap Roadmap { get; set; } = null!;
    }
}