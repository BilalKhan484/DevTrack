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
    public class ProjectsController : Controller
    {
        private readonly DevTrackDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ProjectsController(
            DevTrackDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ✅ GET: Projects — with Pagination + Search + Filter
        public async Task<IActionResult> Index(
            int page = 1,
            int pageSize = 5,
            string? searchTerm = null,
            string? statusFilter = null)
        {
            var userId = _userManager.GetUserId(User);

            // ✅ Pagination Concept — Build query first, don't execute yet!
            // IQueryable is lazy — no DB hit until ToListAsync()
            var query = _context.Projects
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .AsQueryable();

            // ✅ Apply Search Filter
            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(p =>
                    p.Title.Contains(searchTerm) ||
                    p.Description.Contains(searchTerm));
            }

            // ✅ Apply Status Filter
            if (!string.IsNullOrEmpty(statusFilter) &&
                Enum.TryParse<ProjectStatus>(statusFilter, out var status))
            {
                query = query.Where(p => p.Status == status);
            }

            // ✅ Get total count BEFORE pagination — needed for page calculation
            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            // ✅ Apply Pagination — Skip and Take
            // Skip = go past previous pages
            // Take = only get current page items
            var projects = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize) // ✅ Skip previous pages
                .Take(pageSize)               // ✅ Take only current page
                .Include(p => p.Tasks)
                .Select(p => new ProjectItemViewModel
                {
                    Id = p.Id,
                    Title = p.Title,
                    Description = p.Description,
                    Status = p.Status.ToString(),
                    StatusBadgeColor = p.Status == ProjectStatus.Completed ? "success" :
                                       p.Status == ProjectStatus.InProgress ? "primary" :
                                       p.Status == ProjectStatus.OnHold ? "warning" : "secondary",
                    Deadline = p.Deadline,
                    TotalTasks = p.Tasks.Count(t => !t.IsDeleted),
                    CompletedTasks = p.Tasks.Count(t =>
                        t.Status == TaskStatusEnum.Done && !t.IsDeleted),
                    ProgressPercentage = p.Tasks.Count(t => !t.IsDeleted) == 0 ? 0 :
                        (int)((double)p.Tasks.Count(t =>
                            t.Status == TaskStatusEnum.Done && !t.IsDeleted) /
                            p.Tasks.Count(t => !t.IsDeleted) * 100),
                    CreatedAt = p.CreatedAt
                })
                .ToListAsync();

            var viewModel = new ProjectListViewModel
            {
                Projects = projects,
                CurrentPage = page,
                TotalPages = totalPages,
                PageSize = pageSize,
                TotalCount = totalCount,
                SearchTerm = searchTerm,
                StatusFilter = statusFilter
            };

            return View(viewModel);
        }

        // GET: Projects/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User);

            var project = await _context.Projects
                .AsNoTracking()
                .Where(p => p.Id == id && p.UserId == userId)
                .Include(p => p.Tasks)
                .FirstOrDefaultAsync();

            if (project == null) return NotFound();

            var totalTasks = project.Tasks.Count(t => !t.IsDeleted);
            var completedTasks = project.Tasks.Count(t =>
                t.Status == TaskStatusEnum.Done && !t.IsDeleted);

            var viewModel = new ProjectDetailsViewModel
            {
                Id = project.Id,
                Title = project.Title,
                Description = project.Description,
                Status = project.Status.ToString(),
                StatusBadgeColor = project.Status == ProjectStatus.Completed ? "success" :
                                   project.Status == ProjectStatus.InProgress ? "primary" :
                                   project.Status == ProjectStatus.OnHold ? "warning" : "secondary",
                Deadline = project.Deadline,
                CreatedAt = project.CreatedAt,
                ProgressPercentage = totalTasks == 0 ? 0 :
                    (int)((double)completedTasks / totalTasks * 100),
                Tasks = project.Tasks
                    .Where(t => !t.IsDeleted)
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
                                    t.DueDate.Value.Date < DateTime.UtcNow.Date &&
                                    t.Status != TaskStatusEnum.Done
                    }).ToList()
            };

            return View(viewModel);
        }

        // GET: Projects/Create
        public IActionResult Create()
        {
            return View(new CreateProjectViewModel());
        }

        // POST: Projects/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateProjectViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var userId = _userManager.GetUserId(User);

            var project = new Project
            {
                Title = model.Title,
                Description = model.Description,
                Status = model.Status,
                Deadline = model.Deadline,
                UserId = userId!
            };

            _context.Projects.Add(project);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Project created successfully!";
            return RedirectToAction(nameof(Index));
        }

        // GET: Projects/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);

            var project = await _context.Projects
                .FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);

            if (project == null) return NotFound();

            var viewModel = new EditProjectViewModel
            {
                Id = project.Id,
                Title = project.Title,
                Description = project.Description,
                Status = project.Status,
                Deadline = project.Deadline
            };

            return View(viewModel);
        }

        // POST: Projects/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditProjectViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var userId = _userManager.GetUserId(User);

            var project = await _context.Projects
                .FirstOrDefaultAsync(p => p.Id == model.Id && p.UserId == userId);

            if (project == null) return NotFound();

            // ✅ Audit Trail automatically updates UpdatedAt via SaveChangesAsync!
            project.Title = model.Title;
            project.Description = model.Description;
            project.Status = model.Status;
            project.Deadline = model.Deadline;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Project updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        // POST: Projects/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);

            var project = await _context.Projects
                .FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);

            if (project == null) return NotFound();

            // ✅ Soft Delete — DbContext intercepts this and sets IsDeleted = true!
            _context.Projects.Remove(project);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Project deleted successfully!";
            return RedirectToAction(nameof(Index));
        }
    }
}