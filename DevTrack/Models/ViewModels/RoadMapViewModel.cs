using System.ComponentModel.DataAnnotations;
using DevTrack.Models.Entities;

namespace DevTrack.Models.ViewModels
{
    public class RoadmapListViewModel
    {
        public List<RoadmapItemViewModel> Roadmaps { get; set; } = new();
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int TotalCount { get; set; }
        public int PageSize { get; set; }
        public string? SearchTerm { get; set; }
        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;
    }

    public class RoadmapItemViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int TotalTopics { get; set; }
        public int CompletedTopics { get; set; }
        public int ProgressPercentage { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class RoadmapDetailsViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int ProgressPercentage { get; set; }
        public List<RoadmapTopicViewModel> Topics { get; set; } = new();
    }

    public class RoadmapTopicViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string Status { get; set; } = string.Empty;
        public string StatusBadgeColor { get; set; } = string.Empty;
        public int Order { get; set; }
    }

    public class CreateRoadmapViewModel
    {
        [Required(ErrorMessage = "Title is required")]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;
    }

    public class EditRoadmapViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;
    }

    public class CreateTopicViewModel
    {
        [Required(ErrorMessage = "Title is required")]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Notes { get; set; }

        public TopicStatus Status { get; set; } = TopicStatus.NotStarted;

        public int Order { get; set; } = 1;

        [Required]
        public int RoadmapId { get; set; }
        public string RoadmapTitle { get; set; } = string.Empty;
    }

    public class EditTopicViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Notes { get; set; }

        public TopicStatus Status { get; set; }

        public int Order { get; set; }

        public int RoadmapId { get; set; }
        public string RoadmapTitle { get; set; } = string.Empty;
    }
}