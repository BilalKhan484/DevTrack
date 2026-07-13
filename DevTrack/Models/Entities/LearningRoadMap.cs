namespace DevTrack.Models.Entities
{
    public class LearningRoadmap : BaseEntity
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;

        // Navigation
        public ICollection<RoadmapTopic> Topics { get; set; } = new List<RoadmapTopic>();
    }
}