using DevTrack.Data;
using DevTrack.Models.Entities;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace DevTrack.Services
{
    public class PdfReportService
    {
        private readonly DevTrackDbContext _context;

        public PdfReportService(DevTrackDbContext context)
        {
            _context = context;
        }

        public async Task<byte[]> GenerateProgressReportAsync(string userId)
        {
            // ── Fetch all data in 3 queries ──────────────────────────────────
            var projects = await _context.Projects
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .Select(p => new
                {
                    p.Title,
                    p.Status,
                    p.CreatedAt
                })
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            var tasks = await _context.ProjectTasks
                .AsNoTracking()
                .Include(t => t.Project)
                .Where(t => t.Project.UserId == userId)
                .Select(t => new
                {
                    t.Title,
                    t.Priority,
                    t.Status,
                    t.DueDate,
                })
                .OrderBy(t => t.DueDate)
                .ToListAsync();

            var roadmaps = await _context.LearningRoadmaps
                .AsNoTracking()
                .Where(r => r.UserId == userId)
                .Select(r => new
                {
                    r.Title,
                    TotalTopics = r.Topics.Count,
                    CompletedTopics = r.Topics.Count(t => t.Status == TopicStatus.Completed)
                })
                .ToListAsync();

            // ── Summary stats ────────────────────────────────────────────────
            var totalTasks = tasks.Count;
            var completedTasks = tasks.Count(t => t.Status == TaskStatusEnum.Done);
            var overdueTasks = tasks.Count(t =>
                                 t.DueDate.HasValue &&
                                 t.DueDate.Value < DateTime.UtcNow &&
                                 t.Status != TaskStatusEnum.Done);
            var totalTopics = roadmaps.Sum(r => r.TotalTopics);
            var completedTopics = roadmaps.Sum(r => r.CompletedTopics);

            // ── QuestPDF Settings ─────────────────────────────────────────────
            QuestPDF.Settings.License = LicenseType.Community;

            // ── Build Document ───────────────────────────────────────────────
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontSize(11).FontFamily("Arial"));

                    // ── Header ───────────────────────────────────────────────
                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text("DevTrack")
                                    .FontSize(26).Bold()
                                    .FontColor(Color.FromHex("#4F46E5"));

                                c.Item().Text("Developer Progress Report")
                                    .FontSize(13)
                                    .FontColor(Color.FromHex("#6B7280"));
                            });

                            row.ConstantItem(150).AlignRight().Column(c =>
                            {
                                c.Item().Text($"Generated: {DateTime.Now:MMM dd, yyyy}")
                                    .FontSize(9).FontColor(Color.FromHex("#9CA3AF"));

                                c.Item().Text($"Time: {DateTime.Now:HH:mm}")
                                    .FontSize(9).FontColor(Color.FromHex("#9CA3AF"));
                            });
                        });

                        col.Item().PaddingTop(8).LineHorizontal(2)
                            .LineColor(Color.FromHex("#4F46E5"));

                        col.Item().PaddingTop(4);
                    });

                    // ── Content ──────────────────────────────────────────────
                    page.Content().Column(col =>
                    {
                        col.Spacing(20);

                        // Summary Cards
                        col.Item().PaddingTop(10).Row(row =>
                        {
                            row.Spacing(10);
                            SummaryCard(row, "Total Projects", projects.Count.ToString(), "#4F46E5");
                            SummaryCard(row, "Tasks Done", $"{completedTasks}/{totalTasks}", "#10B981");
                            SummaryCard(row, "Overdue", overdueTasks.ToString(), overdueTasks > 0 ? "#EF4444" : "#10B981");
                            SummaryCard(row, "Topics Learned", $"{completedTopics}/{totalTopics}", "#F59E0B");
                        });

                        // ── Projects Section ─────────────────────────────────
                        col.Item().Column(section =>
                        {
                            section.Item().Text("📁  Projects")
                                .FontSize(14).Bold().FontColor(Color.FromHex("#1F2937"));

                            section.Item().PaddingTop(6).Table(table =>
                            {
                                table.ColumnsDefinition(cols =>
                                {
                                    cols.RelativeColumn(3);
                                    cols.RelativeColumn(2);
                                    cols.RelativeColumn(1);
                                    cols.RelativeColumn(2);
                                });

                                // Header row
                                table.Header(header =>
                                {
                                    TableHeaderCell(header, "Project Name");
                                    TableHeaderCell(header, "Status");
                                    TableHeaderCell(header, "Progress");
                                    TableHeaderCell(header, "Created");
                                });

                                // Data rows
                                foreach (var project in projects)
                                {
                                    var isEven = projects.IndexOf(project) % 2 == 0;
                                    var rowBg = isEven ? "#F9FAFB" : "#FFFFFF";

                                    TableCell(table, project.Title, rowBg);
                                    TableCell(table, project.Status.ToString(), rowBg);
                                    TableCell(table, $"{project.Status}%", rowBg);
                                    TableCell(table, project.CreatedAt.ToString("MMM dd, yyyy"), rowBg);
                                }
                            });
                        });

                        // ── Tasks Section ────────────────────────────────────
                        col.Item().Column(section =>
                        {
                            section.Item().Text("✅  Tasks")
                                .FontSize(14).Bold().FontColor(Color.FromHex("#1F2937"));

                            section.Item().PaddingTop(6).Table(table =>
                            {
                                table.ColumnsDefinition(cols =>
                                {
                                    cols.RelativeColumn(4);
                                    cols.RelativeColumn(1);
                                    cols.RelativeColumn(1);
                                    cols.RelativeColumn(2);
                                });

                                table.Header(header =>
                                {
                                    TableHeaderCell(header, "Task");
                                    TableHeaderCell(header, "Priority");
                                    TableHeaderCell(header, "Status");
                                    TableHeaderCell(header, "Due Date");
                                });

                                foreach (var task in tasks)
                                {
                                    var isEven = tasks.IndexOf(task) % 2 == 0;
                                    var rowBg = isEven ? "#F9FAFB" : "#FFFFFF";
                                    var status = task.Status == TaskStatusEnum.Done ? "Done" : task.Status == TaskStatusEnum.Todo ? "⚠ Overdue" : "Pending";

                                    TableCell(table, task.Title, rowBg);
                                    TableCell(table, task.Priority.ToString(), rowBg);
                                    TableCell(table, status, rowBg,
                                        task.Status == TaskStatusEnum.Todo ? "#EF4444" : task.Status == TaskStatusEnum.Done ? "#10B981" : "#6B7280");
                                    TableCell(table, task.DueDate?.ToString("MMM dd, yyyy") ?? "—", rowBg);
                                }
                            });
                        });

                        // ── Roadmaps Section ─────────────────────────────────
                        col.Item().Column(section =>
                        {
                            section.Item().Text("🗺️  Learning Roadmaps")
                                .FontSize(14).Bold().FontColor(Color.FromHex("#1F2937"));

                            section.Item().PaddingTop(6).Table(table =>
                            {
                                table.ColumnsDefinition(cols =>
                                {
                                    cols.RelativeColumn(4);
                                    cols.RelativeColumn(2);
                                    cols.RelativeColumn(2);
                                });

                                table.Header(header =>
                                {
                                    TableHeaderCell(header, "Roadmap");
                                    TableHeaderCell(header, "Progress");
                                    TableHeaderCell(header, "Topics Done");
                                });

                                foreach (var roadmap in roadmaps)
                                {
                                    var isEven = roadmaps.IndexOf(roadmap) % 2 == 0;
                                    var rowBg = isEven ? "#F9FAFB" : "#FFFFFF";
                                    var pct = roadmap.TotalTopics > 0
                                        ? (int)((double)roadmap.CompletedTopics / roadmap.TotalTopics * 100)
                                        : 0;

                                    TableCell(table, roadmap.Title, rowBg);
                                    TableCell(table, $"{pct}%", rowBg);
                                    TableCell(table, $"{roadmap.CompletedTopics} / {roadmap.TotalTopics}", rowBg);
                                }
                            });
                        });
                    });

                    // ── Footer ───────────────────────────────────────────────
                    page.Footer().AlignCenter()
                        .Text(text =>
                        {
                            text.Span("DevTrack Progress Report  •  Page ")
                                .FontSize(9).FontColor(Color.FromHex("#9CA3AF"));
                            text.CurrentPageNumber().FontSize(9).FontColor(Color.FromHex("#9CA3AF"));
                            text.Span(" of ").FontSize(9).FontColor(Color.FromHex("#9CA3AF"));
                            text.TotalPages().FontSize(9).FontColor(Color.FromHex("#9CA3AF"));
                        });
                });
            });

            return document.GeneratePdf();
        }

        private static void TableHeaderCell(dynamic header, string text)
        {
            header.Cell().Background(Color.FromHex("#4F46E5"))
                .Padding(8)
                .Text(text).FontSize(10).Bold().FontColor(Colors.White);
        }

        // ── Helper: Summary Card ─────────────────────────────────────────────
        private static void SummaryCard(RowDescriptor row, string label, string value, string color)
        {
            row.RelativeItem().Border(1).BorderColor(Color.FromHex("#E5E7EB"))
                .Background(Color.FromHex("#F9FAFB"))
                .Padding(12).Column(c =>
                {
                    c.Item().Text(value)
                        .FontSize(22).Bold().FontColor(Color.FromHex(color));
                    c.Item().Text(label)
                        .FontSize(9).FontColor(Color.FromHex("#6B7280"));
                });
        }

        // ── Helper: Table Header Cell ────────────────────────────────────────
        

        // ── Helper: Table Data Cell ──────────────────────────────────────────
        private static void TableCell(TableDescriptor table, string text, string rowBg,
            string? textColor = null)
        {
            table.Cell().Background(Color.FromHex(rowBg))
                .BorderBottom(1).BorderColor(Color.FromHex("#E5E7EB"))
                .Padding(7)
                .Text(text)
                .FontSize(10)
                .FontColor(Color.FromHex(textColor ?? "#374151"));
        }
    }
}