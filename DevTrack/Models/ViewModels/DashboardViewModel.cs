namespace DevTrack.Models.ViewModels
{
    public class DashboardViewModel
    {
        // Summary Stats
        public int TotalProjects { get; set; }
        public int ActiveProjects { get; set; }
        public int CompletedProjects { get; set; }
        public int TotalTasks { get; set; }
        public int TasksDueToday { get; set; }
        public int CompletedTasks { get; set; }
        public int TotalRoadmaps { get; set; }

        // Recent data for dashboard lists
        public List<RecentProjectViewModel> RecentProjects { get; set; } = new();
        public List<RecentTaskViewModel> RecentTasks { get; set; } = new();
    }

    public class RecentProjectViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string StatusBadgeColor { get; set; } = string.Empty;
        public DateTime? Deadline { get; set; }
        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
    }

    public class RecentTaskViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public string PriorityBadgeColor { get; set; } = string.Empty;
        public string ProjectTitle { get; set; } = string.Empty;
        public DateTime? DueDate { get; set; }
        public bool IsOverdue { get; set; }
    }
}