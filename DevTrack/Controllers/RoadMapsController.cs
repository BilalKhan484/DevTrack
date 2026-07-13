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
    public class RoadmapsController : Controller
    {
        private readonly DevTrackDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public RoadmapsController(
            DevTrackDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Roadmaps — Pagination + Search
        public async Task<IActionResult> Index(
            int page = 1,
            int pageSize = 6,
            string? searchTerm = null)
        {
            var userId = _userManager.GetUserId(User);

            // ✅ IQueryable — lazy, not executed yet
            var query = _context.LearningRoadmaps
                .AsNoTracking()
                .Where(r => r.UserId == userId)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
                query = query.Where(r =>
                    r.Title.Contains(searchTerm) ||
                    r.Description.Contains(searchTerm));

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            // ✅ Pagination + Projection
            var roadmaps = await query
                .OrderByDescending(r => r.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new RoadmapItemViewModel
                {
                    Id = r.Id,
                    Title = r.Title,
                    Description = r.Description,
                    TotalTopics = r.Topics.Count(t => !t.IsDeleted),
                    CompletedTopics = r.Topics.Count(t =>
                        t.Status == TopicStatus.Completed && !t.IsDeleted),
                    ProgressPercentage = r.Topics.Count(t => !t.IsDeleted) == 0 ? 0 :
                        (int)((double)r.Topics.Count(t =>
                            t.Status == TopicStatus.Completed && !t.IsDeleted) /
                            r.Topics.Count(t => !t.IsDeleted) * 100),
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();

            return View(new RoadmapListViewModel
            {
                Roadmaps = roadmaps,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalCount = totalCount,
                PageSize = pageSize,
                SearchTerm = searchTerm
            });
        }

        // GET: Roadmaps/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User);

            // ✅ AsNoTracking + Select projection — only what view needs!
            var roadmap = await _context.LearningRoadmaps
                .AsNoTracking()
                .Where(r => r.Id == id && r.UserId == userId)
                .Select(r => new RoadmapDetailsViewModel
                {
                    Id = r.Id,
                    Title = r.Title,
                    Description = r.Description,
                    ProgressPercentage = r.Topics.Count(t => !t.IsDeleted) == 0 ? 0 :
                        (int)((double)r.Topics.Count(t =>
                            t.Status == TopicStatus.Completed && !t.IsDeleted) /
                            r.Topics.Count(t => !t.IsDeleted) * 100),
                    Topics = r.Topics
                        .Where(t => !t.IsDeleted)
                        .OrderBy(t => t.Order)
                        .Select(t => new RoadmapTopicViewModel
                        {
                            Id = t.Id,
                            Title = t.Title,
                            Notes = t.Notes,
                            Status = t.Status.ToString(),
                            StatusBadgeColor = t.Status == TopicStatus.Completed ? "success" :
                                               t.Status == TopicStatus.InProgress ? "primary" : "secondary",
                            Order = t.Order
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (roadmap == null) return NotFound();

            return View(roadmap);
        }

        // GET: Roadmaps/Create
        public IActionResult Create()
        {
            return View(new CreateRoadmapViewModel());
        }

        // POST: Roadmaps/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateRoadmapViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var userId = _userManager.GetUserId(User);

            var roadmap = new LearningRoadmap
            {
                Title = model.Title,
                Description = model.Description,
                UserId = userId!
            };

            _context.LearningRoadmaps.Add(roadmap);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Roadmap created!";
            return RedirectToAction(nameof(Details), new { id = roadmap.Id });
        }

        // GET: Roadmaps/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);

            var roadmap = await _context.LearningRoadmaps
                .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

            if (roadmap == null) return NotFound();

            return View(new EditRoadmapViewModel
            {
                Id = roadmap.Id,
                Title = roadmap.Title,
                Description = roadmap.Description
            });
        }

        // POST: Roadmaps/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditRoadmapViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var userId = _userManager.GetUserId(User);

            var roadmap = await _context.LearningRoadmaps
                .FirstOrDefaultAsync(r => r.Id == model.Id && r.UserId == userId);

            if (roadmap == null) return NotFound();

            roadmap.Title = model.Title;
            roadmap.Description = model.Description;

            // ✅ Audit Trail stamps UpdatedAt automatically!
            await _context.SaveChangesAsync();

            TempData["Success"] = "Roadmap updated!";
            return RedirectToAction(nameof(Details), new { id = roadmap.Id });
        }

        // POST: Roadmaps/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);

            var roadmap = await _context.LearningRoadmaps
                .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

            if (roadmap == null) return NotFound();

            // ✅ Soft Delete!
            _context.LearningRoadmaps.Remove(roadmap);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Roadmap deleted!";
            return RedirectToAction(nameof(Index));
        }

        // GET: Roadmaps/AddTopic/5
        public async Task<IActionResult> AddTopic(int roadmapId)
        {
            var userId = _userManager.GetUserId(User);

            var roadmap = await _context.LearningRoadmaps
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == roadmapId && r.UserId == userId);

            if (roadmap == null) return NotFound();

            // ✅ Get next order number automatically
            var nextOrder = await _context.RoadmapTopics
                .Where(t => t.RoadmapId == roadmapId)
                .CountAsync() + 1;

            return View(new CreateTopicViewModel
            {
                RoadmapId = roadmapId,
                RoadmapTitle = roadmap.Title,
                Order = nextOrder
            });
        }

        // POST: Roadmaps/AddTopic
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTopic(CreateTopicViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var userId = _userManager.GetUserId(User);

            var roadmap = await _context.LearningRoadmaps
                .FirstOrDefaultAsync(r => r.Id == model.RoadmapId && r.UserId == userId);

            if (roadmap == null) return NotFound();

            var topic = new RoadmapTopic
            {
                Title = model.Title,
                Notes = model.Notes,
                Status = model.Status,
                Order = model.Order,
                RoadmapId = model.RoadmapId
            };

            _context.RoadmapTopics.Add(topic);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Topic added!";
            return RedirectToAction(nameof(Details), new { id = model.RoadmapId });
        }

        // GET: Roadmaps/EditTopic/5
        public async Task<IActionResult> EditTopic(int id)
        {
            var userId = _userManager.GetUserId(User);

            var topic = await _context.RoadmapTopics
                .Include(t => t.Roadmap)
                .FirstOrDefaultAsync(t => t.Id == id && t.Roadmap.UserId == userId);

            if (topic == null) return NotFound();

            return View(new EditTopicViewModel
            {
                Id = topic.Id,
                Title = topic.Title,
                Notes = topic.Notes,
                Status = topic.Status,
                Order = topic.Order,
                RoadmapId = topic.RoadmapId,
                RoadmapTitle = topic.Roadmap.Title
            });
        }

        // POST: Roadmaps/EditTopic
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTopic(EditTopicViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var userId = _userManager.GetUserId(User);

            var topic = await _context.RoadmapTopics
                .Include(t => t.Roadmap)
                .FirstOrDefaultAsync(t => t.Id == model.Id && t.Roadmap.UserId == userId);

            if (topic == null) return NotFound();

            topic.Title = model.Title;
            topic.Notes = model.Notes;
            topic.Status = model.Status;
            topic.Order = model.Order;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Topic updated!";
            return RedirectToAction(nameof(Details), new { id = topic.RoadmapId });
        }

        // POST: Roadmaps/DeleteTopic/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteTopic(int id)
        {
            var userId = _userManager.GetUserId(User);

            var topic = await _context.RoadmapTopics
                .Include(t => t.Roadmap)
                .FirstOrDefaultAsync(t => t.Id == id && t.Roadmap.UserId == userId);

            if (topic == null) return NotFound();

            var roadmapId = topic.RoadmapId;

            // ✅ Soft Delete!
            _context.RoadmapTopics.Remove(topic);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Topic deleted!";
            return RedirectToAction(nameof(Details), new { id = roadmapId });
        }
    }
}