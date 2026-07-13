using System.ComponentModel.DataAnnotations;
using DevTrack.Models.Entities;

namespace DevTrack.Models.ViewModels
{
    // For listing projects with pagination
    public class ProjectListViewModel
    {
        public List<ProjectItemViewModel> Projects { get; set; } = new();

        // ✅ Pagination properties
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public string? SearchTerm { get; set; }
        public string? StatusFilter { get; set; }

        // ✅ Pagination helpers
        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;
    }

    public class ProjectItemViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string StatusBadgeColor { get; set; } = string.Empty;
        public DateTime? Deadline { get; set; }
        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int ProgressPercentage { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // For Create
    public class CreateProjectViewModel
    {
        [Required(ErrorMessage = "Title is required")]
        [MaxLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        public ProjectStatus Status { get; set; } = ProjectStatus.Planning;

        public DateTime? Deadline { get; set; }
    }

    // For Edit
    public class EditProjectViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        public ProjectStatus Status { get; set; }

        public DateTime? Deadline { get; set; }
    }

    // For Details
    public class ProjectDetailsViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string StatusBadgeColor { get; set; } = string.Empty;
        public DateTime? Deadline { get; set; }
        public DateTime CreatedAt { get; set; }
        public int ProgressPercentage { get; set; }
        public List<TaskItemViewModel> Tasks { get; set; } = new();
    }
}
