using DevTrack.Data;
using DevTrack.Models.Entities;
using DevTrack.Models.ViewModels;
using DevTrack.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DevTrack.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly DevTrackDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly PdfReportService _pdfService;

        public DashboardController(
            DevTrackDbContext context,
            UserManager<IdentityUser> userManager , PdfReportService pdfService)
        {
            _context = context;
            _userManager = userManager;
            _pdfService = pdfService;
        }

        [HttpGet]
        public async Task<IActionResult> DownloadProgressReport()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var pdfBytes = await _pdfService.GenerateProgressReportAsync(userId);

            var fileName = $"DevTrack_Progress_{DateTime.Now:yyyyMMdd_HHmm}.pdf";
            return File(pdfBytes, "application/pdf", fileName);
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var today = DateTime.UtcNow.Date;

            // ✅ Query 1 — GroupBy for project stats (ONE DB hit for all counts!)
            var stats = await _context.Projects
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .GroupBy(p => p.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            // ✅ Query 2 — Task stats (needs tasks data)
            var taskStats = await _context.ProjectTasks
                .AsNoTracking()
                .Where(t => t.Project.UserId == userId)
                .GroupBy(t => t.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            // ✅ Query 3 — Tasks due today count
            var tasksDueToday = await _context.ProjectTasks
                .AsNoTracking()
                .Where(t => t.Project.UserId == userId
                         && t.DueDate.HasValue
                         && t.DueDate.Value.Date == today
                         && t.Status != TaskStatusEnum.Done)
                .CountAsync();

            // ✅ Query 4 — Recent Projects with Select projection
            var recentProjects = await _context.Projects
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .Take(5)
                .Select(p => new RecentProjectViewModel
                {
                    Id = p.Id,
                    Title = p.Title,
                    Status = p.Status.ToString(),
                    StatusBadgeColor = p.Status == ProjectStatus.Completed ? "success" :
                                       p.Status == ProjectStatus.InProgress ? "primary" :
                                       p.Status == ProjectStatus.OnHold ? "warning" : "secondary",
                    Deadline = p.Deadline,
                    TotalTasks = p.Tasks.Count(t => !t.IsDeleted),
                    CompletedTasks = p.Tasks.Count(t =>
                        t.Status == TaskStatusEnum.Done && !t.IsDeleted)
                })
                .ToListAsync();

            // ✅ Query 5 — Recent pending tasks
            var recentTasks = await _context.ProjectTasks
                .AsNoTracking()
                .Where(t => t.Project.UserId == userId
                         && t.Status != TaskStatusEnum.Done)
                .OrderBy(t => t.DueDate)
                .Take(5)
                .Select(t => new RecentTaskViewModel
                {
                    Id = t.Id,
                    Title = t.Title,
                    Priority = t.Priority.ToString(),
                    PriorityBadgeColor = t.Priority == TaskPriority.Critical ? "danger" :
                                         t.Priority == TaskPriority.High ? "warning" :
                                         t.Priority == TaskPriority.Medium ? "primary" : "secondary",
                    ProjectTitle = t.Project.Title,
                    DueDate = t.DueDate,
                    IsOverdue = t.DueDate.HasValue && t.DueDate.Value.Date < today
                })
                .ToListAsync();

            // ✅ Build ViewModel — no duplicates, clean single source!
            var viewModel = new DashboardViewModel
            {
                // From GroupBy stats — ONE query for all three! ✅
                TotalProjects = stats.Sum(s => s.Count),
                ActiveProjects = stats.FirstOrDefault(s =>
                    s.Status == ProjectStatus.InProgress)?.Count ?? 0,
                CompletedProjects = stats.FirstOrDefault(s =>
                    s.Status == ProjectStatus.Completed)?.Count ?? 0,

                // From task stats
                TotalTasks = taskStats.Sum(s => s.Count),
                CompletedTasks = taskStats.FirstOrDefault(s =>
                    s.Status == TaskStatusEnum.Done)?.Count ?? 0,

                // From dedicated count query
                TasksDueToday = tasksDueToday,

                // Roadmaps count
                TotalRoadmaps = await _context.LearningRoadmaps
                    .AsNoTracking()
                    .CountAsync(r => r.UserId == userId),

                RecentProjects = recentProjects,
                RecentTasks = recentTasks
            };

            return View(viewModel);
        }
    }
}