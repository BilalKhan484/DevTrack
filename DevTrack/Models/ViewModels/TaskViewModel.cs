using System.ComponentModel.DataAnnotations;
using DevTrack.Models.Entities;

namespace DevTrack.Models.ViewModels
{
    public class TaskItemViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public string PriorityBadgeColor { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string StatusBadgeColor { get; set; } = string.Empty;
        public DateTime? DueDate { get; set; }
        public bool IsOverdue { get; set; }
        public string ProjectTitle { get; set; } = string.Empty;
        public int ProjectId { get; set; }
    }

    public class TaskListViewModel
    {
        public List<TaskItemViewModel> Tasks { get; set; } = new();

        // ✅ Pagination
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int TotalCount { get; set; }
        public int PageSize { get; set; }
        public string? SearchTerm { get; set; }
        public string? PriorityFilter { get; set; }
        public string? StatusFilter { get; set; }

        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;
    }

    public class CreateTaskViewModel
    {
        [Required(ErrorMessage = "Title is required")]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public TaskPriority Priority { get; set; } = TaskPriority.Medium;

        public TaskStatusEnum Status { get; set; } = TaskStatusEnum.Todo;

        public DateTime? DueDate { get; set; }

        [Required]
        public int ProjectId { get; set; }

        // For dropdown in View
        public List<ProjectSelectItem> UserProjects { get; set; } = new();
    }

    public class EditTaskViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public TaskPriority Priority { get; set; }

        public TaskStatusEnum Status { get; set; }

        public DateTime? DueDate { get; set; }

        public int ProjectId { get; set; }
        public string ProjectTitle { get; set; } = string.Empty;
    }

    public class ProjectSelectItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
    }
}