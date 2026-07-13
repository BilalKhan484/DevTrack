using DevTrack.Data;
using DevTrack.Models.Entities;
using DevTrack.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevTrack.Controllers
{
    [Authorize]
    public class TasksController : Controller
    {
        private readonly DevTrackDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public TasksController(
            DevTrackDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Tasks — with Pagination + Filter
        public async Task<IActionResult> Index(
            int page = 1,
            int pageSize = 8,
            string? searchTerm = null,
            string? priorityFilter = null,
            string? statusFilter = null)
        {
            var userId = _userManager.GetUserId(User);
            var today = DateTime.UtcNow.Date;

            // ✅ Build query lazily
            var query = _context.ProjectTasks
                .AsNoTracking()
                .Where(t => t.Project.UserId == userId)
                .AsQueryable();

            // ✅ Search
            if (!string.IsNullOrEmpty(searchTerm))
                query = query.Where(t => t.Title.Contains(searchTerm));

            // ✅ Priority Filter
            if (!string.IsNullOrEmpty(priorityFilter) &&
                Enum.TryParse<TaskPriority>(priorityFilter, out var priority))
                query = query.Where(t => t.Priority == priority);

            // ✅ Status Filter
            if (!string.IsNullOrEmpty(statusFilter) &&
                Enum.TryParse<TaskStatusEnum>(statusFilter, out var status))
                query = query.Where(t => t.Status == status);

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            // ✅ Pagination with projection
            var tasks = await query
                .OrderBy(t => t.DueDate)
                .ThenByDescending(t => t.Priority)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(t => new TaskItemViewModel
                {
                    Id = t.Id,
                    Title = t.Title,
                    Priority = t.Priority.ToString(),
                    PriorityBadgeColor = t.Priority == TaskPriority.Critical ? "danger" :
                                         t.Priority == TaskPriority.High ? "warning" :
                                         t.Priority == TaskPriority.Medium ? "primary" : "secondary",
                    Status = t.Status.ToString(),
                    StatusBadgeColor = t.Status == TaskStatusEnum.Done ? "success" :
                                       t.Status == TaskStatusEnum.InProgress ? "primary" : "secondary",
                    DueDate = t.DueDate,
                    IsOverdue = t.DueDate.HasValue &&
                                t.DueDate.Value.Date < today &&
                                t.Status != TaskStatusEnum.Done,
                    ProjectTitle = t.Project.Title,
                    ProjectId = t.ProjectId
                })
                .ToListAsync();

            return View(new TaskListViewModel
            {
                Tasks = tasks,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalCount = totalCount,
                PageSize = pageSize,
                SearchTerm = searchTerm,
                PriorityFilter = priorityFilter,
                StatusFilter = statusFilter
            });
        }

        // GET: Tasks/Create?projectId=1
        public async Task<IActionResult> Create(int? projectId)
        {
            var userId = _userManager.GetUserId(User);

            // ✅ Load user's projects for dropdown
            var userProjects = await _context.Projects
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .Select(p => new ProjectSelectItem
                {
                    Id = p.Id,
                    Title = p.Title
                })
                .ToListAsync();

            return View(new CreateTaskViewModel
            {
                ProjectId = projectId ?? 0,
                UserProjects = userProjects
            });
        }

        // POST: Tasks/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateTaskViewModel model)
        {
            var userId = _userManager.GetUserId(User);

            // Reload projects for dropdown if validation fails
            if (!ModelState.IsValid)
            {
                model.UserProjects = await _context.Projects
                    .AsNoTracking()
                    .Where(p => p.UserId == userId)
                    .Select(p => new ProjectSelectItem { Id = p.Id, Title = p.Title })
                    .ToListAsync();
                return View(model);
            }

            // Verify project belongs to user
            var project = await _context.Projects
                .FirstOrDefaultAsync(p => p.Id == model.ProjectId && p.UserId == userId);

            if (project == null) return NotFound();

            var task = new ProjectTask
            {
                Title = model.Title,
                Description = model.Description,
                Priority = model.Priority,
                Status = model.Status,
                DueDate = model.DueDate,
                ProjectId = model.ProjectId
            };

            _context.ProjectTasks.Add(task);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Task created successfully!";
            return RedirectToAction("Details", "Projects", new { id = model.ProjectId });
        }

        // GET: Tasks/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);

            var task = await _context.ProjectTasks
                .Include(t => t.Project)
                .FirstOrDefaultAsync(t => t.Id == id && t.Project.UserId == userId);

            if (task == null) return NotFound();

            return View(new EditTaskViewModel
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                Priority = task.Priority,
                Status = task.Status,
                DueDate = task.DueDate,
                ProjectId = task.ProjectId,
                ProjectTitle = task.Project.Title
            });
        }

        // POST: Tasks/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditTaskViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var userId = _userManager.GetUserId(User);

            var task = await _context.ProjectTasks
                .Include(t => t.Project)
                .FirstOrDefaultAsync(t => t.Id == model.Id && t.Project.UserId == userId);

            if (task == null) return NotFound();

            task.Title = model.Title;
            task.Description = model.Description;
            task.Priority = model.Priority;
            task.Status = model.Status;
            task.DueDate = model.DueDate;

            // ✅ Audit Trail stamps UpdatedAt automatically!
            await _context.SaveChangesAsync();

            TempData["Success"] = "Task updated!";
            return RedirectToAction("Details", "Projects", new { id = task.ProjectId });
        }

        // POST: Tasks/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);

            var task = await _context.ProjectTasks
                .Include(t => t.Project)
                .FirstOrDefaultAsync(t => t.Id == id && t.Project.UserId == userId);

            if (task == null) return NotFound();

            var projectId = task.ProjectId;

            // ✅ Soft Delete intercept!
            _context.ProjectTasks.Remove(task);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Task deleted!";
            return RedirectToAction("Details", "Projects", new { id = projectId });
        }
    }
}