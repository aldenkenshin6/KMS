using Microsoft.AspNetCore.Mvc;
using KMS_Project.Services.Sessions;
using KMS_Project.Services;
using Microsoft.AspNetCore.Identity;
using KMS_Project.Models;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace KMS_Project.Controllers
{
    public class ContentManagerController : BaseController
    {

        public ContentManagerController(ILogger<ContentManagerController> logger, Session session, KMS_Context context)
            : base (logger, session, context)
        {

        }

        // Content Manager Dashboard
        public IActionResult Index()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            // Fetch dashboard statistics
            ViewBag.PendingReviews = _context.Knowledge_Items.Count(k => k.status == "Draft" || k.status == "Pending");
            ViewBag.PublishedItems = _context.Knowledge_Items.Count(k => k.status == "Active");
            ViewBag.DraftItems = _context.Knowledge_Items.Count(k => k.status == "Draft");
            ViewBag.TotalContent = _context.Knowledge_Items.Count(k => k.status != "Delete");
            
            // Calculate total views from download logs as a proxy
            ViewBag.TotalViews = _context.Download_Logs.Count();

            // Get recent activity logs
            var recentActivities = _context.Activity_Logs
                .Include(a => a.User)
                .OrderByDescending(a => a.log_date)
                .Take(5)
                .ToList();
            ViewBag.RecentActivities = recentActivities;

            // Get top categories with item counts
            var topCategories = _context.Categories
                .Select(c => new
                {
                    Category = c,
                    ItemCount = _context.Knowledge_Items.Count(k => k.category_id == c.category_id && k.status != "Delete")
                })
                .OrderByDescending(x => x.ItemCount)
                .Take(5)
                .ToList();
            ViewBag.TopCategories = topCategories;

            // Get pending review items
            var pendingReviewItems = _context.Knowledge_Items
                .Include(k => k.Users)
                .Include(k => k.Category)
                .Where(k => k.status == "Draft" || k.status == "Pending")
                .OrderByDescending(k => k.created_at)
                .Take(3)
                .ToList();
            ViewBag.PendingReviewItems = pendingReviewItems;

            return View();
        }

        // Course - Display all knowledge items
        public IActionResult Course(string search, string category, string status)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            // Get all knowledge items (no user_id filter for Content Manager)
            var query = _context.Knowledge_Items
                .Include(k => k.Category)
                .Include(k => k.Users)
                .Where(k => k.status != "Delete" && k.status != "Archive");

            // Apply search filter
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(k => (k.title != null && k.title.Contains(search)) || 
                                        (k.description != null && k.description.Contains(search)));
            }

            // Apply category filter
            if (!string.IsNullOrEmpty(category))
            {
                if (int.TryParse(category, out int categoryId))
                {
                    query = query.Where(k => k.category_id == categoryId);
                }
            }

            // Apply status filter
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(k => k.status == status);
            }

            var knowledgeItems = query.OrderByDescending(k => k.created_at).ToList();

            // Load categories for filter dropdown
            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.SearchTerm = search;
            ViewBag.SelectedCategory = category;
            ViewBag.SelectedStatus = status;

            return View(knowledgeItems);
        }

        // CREATE - Display create content form
        public IActionResult Create()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            // Load categories for dropdown
            ViewBag.Categories = _context.Categories.ToList();

            return View();
        }

        // CREATE - Handle content creation
        [HttpPost]
        public async Task<IActionResult> Create(Knowledge_Item model, IFormFile? file)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                // Handle file upload if provided
                if (file != null && file.Length > 0)
                {
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(fileStream);
                    }

                    model.file_path = "/uploads/" + uniqueFileName;
                }

                // Set created by Content Manager (use session user_id)
                model.user_id = _session.UserId ?? 0;
                model.created_at = DateTime.Now;

                _context.Knowledge_Items.Add(model);
                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = $"Created knowledge item: {model.title}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                TempData["Success"] = "Knowledge item created successfully!";
                return RedirectToAction("Course");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating knowledge item");
                TempData["Error"] = "Error creating knowledge item. Please try again.";
                ViewBag.Categories = _context.Categories.ToList();
                return View(model);
            }
        }

        // READ - Display review queue
        public IActionResult ReviewQueue(string search, string category, string priority)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            // Get items that need review
            var query = _context.Knowledge_Items
                .Include(k => k.Users)
                .Include(k => k.Category)
                .Where(k => k.status == "Draft" || k.status == "Pending");

            // Apply search filter
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(k => (k.title != null && k.title.Contains(search)) || 
                                        (k.Users != null && k.Users.full_name != null && k.Users.full_name.Contains(search)));
            }

            // Apply category filter
            if (!string.IsNullOrEmpty(category))
            {
                if (int.TryParse(category, out int categoryId))
                {
                    query = query.Where(k => k.category_id == categoryId);
                }
            }

            // Apply priority filter (priority maps to status)
            if (!string.IsNullOrEmpty(priority))
            {
                query = query.Where(k => k.status == priority);
            }

            var reviewItems = query.OrderByDescending(k => k.created_at).ToList();

            // Load categories for filter dropdown
            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.SearchTerm = search;
            ViewBag.SelectedCategory = category;
            ViewBag.SelectedPriority = priority;

            return View(reviewItems);
        }

        // READ - View all content
        public IActionResult AllContent()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        // READ - Display single content item details
        public IActionResult Details(int id)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            var knowledgeItem = _context.Knowledge_Items
                .Include(k => k.Category)
                .Include(k => k.Users)
                .FirstOrDefault(k => k.knowledge_id == id);

            if (knowledgeItem == null)
            {
                TempData["Error"] = "Knowledge item not found.";
                return RedirectToAction("Course");
            }

            return View(knowledgeItem);
        }

        // UPDATE - Display edit form
        public IActionResult Edit(int id)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            var knowledgeItem = _context.Knowledge_Items
                .Include(k => k.Category)
                .FirstOrDefault(k => k.knowledge_id == id);

            if (knowledgeItem == null)
            {
                TempData["Error"] = "Knowledge item not found.";
                return RedirectToAction("Course");
            }

            ViewBag.Categories = _context.Categories.ToList();
            return View(knowledgeItem);
        }

        // UPDATE - Handle content update
        [HttpPost]
        public async Task<IActionResult> Edit(Knowledge_Item model, IFormFile? file)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var existingItem = _context.Knowledge_Items.Find(model.knowledge_id);
                if (existingItem == null)
                {
                    TempData["Error"] = "Knowledge item not found.";
                    return RedirectToAction("Course");
                }

                // Handle file upload if new file provided
                if (file != null && file.Length > 0)
                {
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(fileStream);
                    }

                    existingItem.file_path = "/uploads/" + uniqueFileName;
                }

                // Update fields
                existingItem.title = model.title;
                existingItem.description = model.description;
                existingItem.category_id = model.category_id;
                existingItem.content_type = model.content_type;
                existingItem.status = model.status;

                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = $"Updated knowledge item: {model.title}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                TempData["Success"] = "Knowledge item updated successfully!";
                return RedirectToAction("Course");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating knowledge item");
                TempData["Error"] = "Error updating knowledge item. Please try again.";
                ViewBag.Categories = _context.Categories.ToList();
                return View(model);
            }
        }

        // Approve Content
        [HttpPost]
        public IActionResult Approve(int id)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var knowledgeItem = _context.Knowledge_Items.Find(id);
                if (knowledgeItem != null)
                {
                    knowledgeItem.status = "Active";
                    _context.SaveChanges();

                    // Log activity
                    var activityLog = new Activity_Log
                    {
                        user_id = _session.UserId ?? 0,
                        action = $"Approved knowledge item: {knowledgeItem.title}",
                        log_date = DateTime.Now
                    };
                    _context.Activity_Logs.Add(activityLog);
                    _context.SaveChanges();

                    TempData["Success"] = "Content approved successfully!";
                }
                else
                {
                    TempData["Error"] = "Knowledge item not found.";
                }

                return RedirectToAction("ReviewQueue");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving content");
                TempData["Error"] = "Error approving content. Please try again.";
                return RedirectToAction("ReviewQueue");
            }
        }

        // Request Revisions
        [HttpPost]
        public IActionResult RequestRevision(int id, string comments)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }

            // TODO: Add database logic to request revisions
            return RedirectToAction("ReviewQueue");
        }

        // ARCHIVE - Handle content archiving (soft delete)
        [HttpPost]
        public IActionResult Archive(int id)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var knowledgeItem = _context.Knowledge_Items
                    .Include(ki => ki.Users)
                    .FirstOrDefault(ki => ki.knowledge_id == id);
                    
                if (knowledgeItem != null)
                {
                    // Store creator info and title before archiving
                    var creatorId = knowledgeItem.user_id;
                    var itemTitle = knowledgeItem.title;

                    // Archive by changing status
                    knowledgeItem.status = "Archived";

                    // Log activity
                    var activityLog = new Activity_Log
                    {
                        user_id = _session.UserId ?? 0,
                        action = $"Archived knowledge item: {knowledgeItem.title}",
                        log_date = DateTime.Now
                    };
                    _context.Activity_Logs.Add(activityLog);

                    // Create notification for the content owner
                    if (creatorId > 0)
                    {
                        var notification = new Notification
                        {
                            user_id = creatorId,
                            title = "Knowledge Content Archived",
                            message = $"Your knowledge item '{itemTitle}' has been archived by a content manager. It is no longer visible to other users but can be restored if needed.",
                            type = "Archive",
                            related_item_type = "Knowledge_Item",
                            related_item_id = id,
                            is_read = false,
                            created_at = DateTime.Now
                        };
                        _context.Notifications.Add(notification);
                    }

                    _context.SaveChanges();

                    TempData["Success"] = "Knowledge item archived successfully!";
                }
                else
                {
                    TempData["Error"] = "Knowledge item not found.";
                }

                return RedirectToAction("Course");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error archiving knowledge item");
                TempData["Error"] = "Error archiving knowledge item. Please try again.";
                return RedirectToAction("Course");
            }
        }

        // Analytics View
        public IActionResult Analytics()
        {
            if (!_session.IsLogin || _session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            // Total Content Statistics
            var totalKnowledgeItems = _context.Knowledge_Items.Count();
            var activeKnowledgeItems = _context.Knowledge_Items.Count(ki => ki.status == "Active");
            var pendingKnowledgeItems = _context.Knowledge_Items.Count(ki => ki.status == "Pending");
            var archivedKnowledgeItems = _context.Knowledge_Items.Count(ki => ki.status == "Archive");

            // Best Practices Statistics
            var totalBestPractices = _context.Best_Practices.Count(bp => bp.status != "Delete");
            var activeBestPractices = _context.Best_Practices.Count(bp => bp.status == "Active");
            var pendingBestPractices = _context.Best_Practices.Count(bp => bp.status == "Pending");

            // Lessons Learned Statistics
            var totalLessonsLearned = _context.Lesson_Learneds.Count(ll => ll.status != "Delete");
            var activeLessonsLearned = _context.Lesson_Learneds.Count(ll => ll.status == "Active");
            var pendingLessonsLearned = _context.Lesson_Learneds.Count(ll => ll.status == "Pending");

            // Categories Statistics
            var totalCategories = _context.Categories.Count();
            var activeCategories = totalCategories; // Categories don't have status, all are active

            // Content by Category
            var contentByCategory = _context.Knowledge_Items
                .Include(ki => ki.Category)
                .Where(ki => ki.Category != null)
                .GroupBy(ki => ki.Category.category_name)
                .Select(g => new { Category = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(10)
                .ToList();

            // Top Contributors (Users who created most content)
            var topContributors = _context.Knowledge_Items
                .Include(ki => ki.Users)
                .Where(ki => ki.Users != null)
                .GroupBy(ki => new { ki.user_id, ki.Users.full_name })
                .Select(g => new { 
                    UserId = g.Key.user_id, 
                    UserName = g.Key.full_name, 
                    ContentCount = g.Count() 
                })
                .OrderByDescending(x => x.ContentCount)
                .Take(10)
                .ToList();

            // Recent Activity (Last 30 days)
            var thirtyDaysAgo = DateTime.Now.AddDays(-30);
            var recentActivity = _context.Activity_Logs
                .Include(al => al.User)
                .Where(al => al.log_date >= thirtyDaysAgo)
                .OrderByDescending(al => al.log_date)
                .Take(20)
                .ToList();

            // Content Created Per Month (Last 6 months)
            var sixMonthsAgo = DateTime.Now.AddMonths(-6);
            var contentPerMonth = _context.Knowledge_Items
                .Where(ki => ki.created_at >= sixMonthsAgo)
                .GroupBy(ki => new { ki.created_at.Year, ki.created_at.Month })
                .Select(g => new { 
                    Year = g.Key.Year, 
                    Month = g.Key.Month, 
                    Count = g.Count() 
                })
                .OrderBy(x => x.Year).ThenBy(x => x.Month)
                .ToList();

            // Pass data to view
            ViewBag.TotalKnowledgeItems = totalKnowledgeItems;
            ViewBag.ActiveKnowledgeItems = activeKnowledgeItems;
            ViewBag.PendingKnowledgeItems = pendingKnowledgeItems;
            ViewBag.ArchivedKnowledgeItems = archivedKnowledgeItems;

            ViewBag.TotalBestPractices = totalBestPractices;
            ViewBag.ActiveBestPractices = activeBestPractices;
            ViewBag.PendingBestPractices = pendingBestPractices;

            ViewBag.TotalLessonsLearned = totalLessonsLearned;
            ViewBag.ActiveLessonsLearned = activeLessonsLearned;
            ViewBag.PendingLessonsLearned = pendingLessonsLearned;

            ViewBag.TotalCategories = totalCategories;
            ViewBag.ActiveCategories = activeCategories;

            ViewBag.ContentByCategory = contentByCategory;
            ViewBag.TopContributors = topContributors;
            ViewBag.RecentActivity = recentActivity;
            ViewBag.ContentPerMonth = contentPerMonth;

            // Current logged-in Content Manager (for print/export metadata)
            ViewBag.CurrentUserName = _session.FullName;

            return View();
        }

        // Export Analytics to PDF
        public IActionResult ExportAnalyticsPDF()
        {
            if (!_session.IsLogin || _session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            // Set QuestPDF license
            QuestPDF.Settings.License = LicenseType.Community;

            // Gather all analytics data
            var totalKnowledgeItems = _context.Knowledge_Items.Count();
            var activeKnowledgeItems = _context.Knowledge_Items.Count(ki => ki.status == "Active");
            var pendingKnowledgeItems = _context.Knowledge_Items.Count(ki => ki.status == "Pending");
            var archivedKnowledgeItems = _context.Knowledge_Items.Count(ki => ki.status == "Archive");

            var totalBestPractices = _context.Best_Practices.Count(bp => bp.status != "Delete");
            var activeBestPractices = _context.Best_Practices.Count(bp => bp.status == "Active");
            var pendingBestPractices = _context.Best_Practices.Count(bp => bp.status == "Pending");

            var totalLessonsLearned = _context.Lesson_Learneds.Count(ll => ll.status != "Delete");
            var activeLessonsLearned = _context.Lesson_Learneds.Count(ll => ll.status == "Active");
            var pendingLessonsLearned = _context.Lesson_Learneds.Count(ll => ll.status == "Pending");

            var totalCategories = _context.Categories.Count();

            var contentByCategory = _context.Knowledge_Items
                .Include(ki => ki.Category)
                .Where(ki => ki.Category != null)
                .GroupBy(ki => ki.Category.category_name)
                .Select(g => new { Category = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(10)
                .ToList();

            var topContributors = _context.Knowledge_Items
                .Include(ki => ki.Users)
                .Where(ki => ki.Users != null)
                .GroupBy(ki => new { ki.user_id, ki.Users.full_name })
                .Select(g => new {
                    UserId = g.Key.user_id,
                    UserName = g.Key.full_name,
                    ContentCount = g.Count()
                })
                .OrderByDescending(x => x.ContentCount)
                .Take(10)
                .ToList();

            // Generate PDF
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10).FontColor(Colors.Black));

                    page.Header()
                        .Height(100)
                        .Background(Colors.Orange.Medium)
                        .Padding(15)
                        .Column(column =>
                        {
                            column.Item().Text("Content Manager Analytics Report")
                                .FontSize(22)
                                .Bold()
                                .FontColor(Colors.White);
                            column.Item().Text($"SharpenKnow Knowledge Management System")
                                .FontSize(12)
                                .FontColor(Colors.White);
                            column.Item().Text($"Generated: {DateTime.Now:MMMM dd, yyyy hh:mm tt}")
                                .FontSize(9)
                                .FontColor(Colors.White);
                            column.Item().Text($"Generated by: {_session.FullName}")
                                .FontSize(9)
                                .FontColor(Colors.White);
                        });

                    page.Content()
                        .PaddingVertical(20)
                        .Column(column =>
                        {
                            column.Spacing(15);

                            // Overview Section
                            column.Item().Text("Content Overview")
                                .FontSize(16)
                                .Bold()
                                .FontColor(Colors.Orange.Darken2);

                            column.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten2);

                            // Statistics Cards
                            column.Item().Row(row =>
                            {
                                row.RelativeItem().Padding(10).Border(1).BorderColor(Colors.Grey.Lighten2)
                                    .Background(Colors.Grey.Lighten4).Column(col =>
                                    {
                                        col.Item().Text("Total Knowledge Items").FontSize(9).SemiBold();
                                        col.Item().Text(totalKnowledgeItems.ToString()).FontSize(18).Bold()
                                            .FontColor(Colors.Orange.Medium);
                                    });

                                row.RelativeItem().Padding(10).Border(1).BorderColor(Colors.Grey.Lighten2)
                                    .Background(Colors.Grey.Lighten4).Column(col =>
                                    {
                                        col.Item().Text("Active Items").FontSize(9).SemiBold();
                                        col.Item().Text(activeKnowledgeItems.ToString()).FontSize(18).Bold()
                                            .FontColor(Colors.Green.Darken1);
                                    });

                                row.RelativeItem().Padding(10).Border(1).BorderColor(Colors.Grey.Lighten2)
                                    .Background(Colors.Grey.Lighten4).Column(col =>
                                    {
                                        col.Item().Text("Pending Items").FontSize(9).SemiBold();
                                        col.Item().Text(pendingKnowledgeItems.ToString()).FontSize(18).Bold()
                                            .FontColor(Colors.Yellow.Darken2);
                                    });

                                row.RelativeItem().Padding(10).Border(1).BorderColor(Colors.Grey.Lighten2)
                                    .Background(Colors.Grey.Lighten4).Column(col =>
                                    {
                                        col.Item().Text("Archived Items").FontSize(9).SemiBold();
                                        col.Item().Text(archivedKnowledgeItems.ToString()).FontSize(18).Bold()
                                            .FontColor(Colors.Red.Medium);
                                    });
                            });

                            column.Item().PaddingTop(15);

                            // Best Practices & Lessons Learned
                            column.Item().Row(row =>
                            {
                                row.RelativeItem().Padding(5).Column(col =>
                                {
                                    col.Item().Text("Best Practices").FontSize(12).Bold()
                                        .FontColor(Colors.Blue.Darken1);
                                    col.Item().PaddingTop(5).Text($"Total: {totalBestPractices}").FontSize(10);
                                    col.Item().Text($"Active: {activeBestPractices}").FontSize(10);
                                    col.Item().Text($"Pending: {pendingBestPractices}").FontSize(10);
                                });

                                row.RelativeItem().Padding(5).Column(col =>
                                {
                                    col.Item().Text("Lessons Learned").FontSize(12).Bold()
                                        .FontColor(Colors.Purple.Darken1);
                                    col.Item().PaddingTop(5).Text($"Total: {totalLessonsLearned}").FontSize(10);
                                    col.Item().Text($"Active: {activeLessonsLearned}").FontSize(10);
                                    col.Item().Text($"Pending: {pendingLessonsLearned}").FontSize(10);
                                });

                                row.RelativeItem().Padding(5).Column(col =>
                                {
                                    col.Item().Text("Categories").FontSize(12).Bold()
                                        .FontColor(Colors.Teal.Darken1);
                                    col.Item().PaddingTop(5).Text($"Total Categories: {totalCategories}").FontSize(10);
                                });
                            });

                            column.Item().PaddingTop(15);

                            // Content by Category Section
                            column.Item().Text("Content Distribution by Category")
                                .FontSize(14)
                                .Bold()
                                .FontColor(Colors.Orange.Darken2);

                            column.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten2);

                            column.Item().PaddingTop(5).Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(3);
                                    columns.RelativeColumn(1);
                                });

                                // Header
                                table.Header(header =>
                                {
                                    header.Cell().Background(Colors.Orange.Lighten2)
                                        .Padding(5).Text("Category").SemiBold();
                                    header.Cell().Background(Colors.Orange.Lighten2)
                                        .Padding(5).AlignRight().Text("Count").SemiBold();
                                });

                                // Rows
                                foreach (var item in contentByCategory)
                                {
                                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2)
                                        .Padding(5).Text(item.Category ?? "Uncategorized");
                                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2)
                                        .Padding(5).AlignRight().Text(item.Count.ToString());
                                }
                            });

                            column.Item().PaddingTop(15);

                            // Top Contributors Section
                            column.Item().Text("Top Content Contributors")
                                .FontSize(14)
                                .Bold()
                                .FontColor(Colors.Orange.Darken2);

                            column.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten2);

                            column.Item().PaddingTop(5).Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.ConstantColumn(30);
                                    columns.RelativeColumn(3);
                                    columns.RelativeColumn(1);
                                });

                                // Header
                                table.Header(header =>
                                {
                                    header.Cell().Background(Colors.Orange.Lighten2)
                                        .Padding(5).Text("Rank").SemiBold();
                                    header.Cell().Background(Colors.Orange.Lighten2)
                                        .Padding(5).Text("Contributor").SemiBold();
                                    header.Cell().Background(Colors.Orange.Lighten2)
                                        .Padding(5).AlignRight().Text("Content Count").SemiBold();
                                });

                                // Rows
                                int rank = 1;
                                foreach (var contributor in topContributors)
                                {
                                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2)
                                        .Padding(5).AlignCenter().Text($"#{rank}");
                                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2)
                                        .Padding(5).Text(contributor.UserName ?? "Unknown");
                                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2)
                                        .Padding(5).AlignRight().Text(contributor.ContentCount.ToString());
                                    rank++;
                                }
                            });
                        });

                    page.Footer()
                        .Height(30)
                        .AlignCenter()
                        .Text(text =>
                        {
                            text.Span("Page ");
                            text.CurrentPageNumber();
                            text.Span(" of ");
                            text.TotalPages();
                            text.Span(" | SharpenKnow KMS - Content Manager Analytics");
                        });
                });
            });

            var pdfBytes = document.GeneratePdf();
            var fileName = $"Analytics_Report_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";

            return File(pdfBytes, "application/pdf", fileName);
        }

        // Archived Content View
        public IActionResult Archived_Content(string search, string category)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            // Get all archived knowledge items
            var query = _context.Knowledge_Items
                .Include(k => k.Category)
                .Include(k => k.Users)
                .Where(k => k.status == "Archived");

            // Apply search filter
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(k => (k.title != null && k.title.Contains(search)) || 
                                        (k.description != null && k.description.Contains(search)));
            }

            // Apply category filter
            if (!string.IsNullOrEmpty(category))
            {
                if (int.TryParse(category, out int categoryId))
                {
                    query = query.Where(k => k.category_id == categoryId);
                }
            }

            var archivedItems = query.OrderByDescending(k => k.created_at).ToList();

            // Load categories for filter dropdown
            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.SearchTerm = search;
            ViewBag.SelectedCategory = category;

            return View(archivedItems);
        }

        // Unarchive Content
        [HttpPost]
        public IActionResult Unarchive(int id)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var knowledgeItem = _context.Knowledge_Items
                    .Include(ki => ki.Users)
                    .FirstOrDefault(ki => ki.knowledge_id == id);
                    
                if (knowledgeItem != null)
                {
                    // Store creator info and title before restoring
                    var creatorId = knowledgeItem.user_id;
                    var itemTitle = knowledgeItem.title;

                    // Restore to Active status
                    knowledgeItem.status = "Active";

                    // Log activity
                    var activityLog = new Activity_Log
                    {
                        user_id = _session.UserId ?? 0,
                        action = $"Unarchived knowledge item: {knowledgeItem.title}",
                        log_date = DateTime.Now
                    };
                    _context.Activity_Logs.Add(activityLog);

                    // Create notification for the content owner
                    if (creatorId > 0)
                    {
                        var notification = new Notification
                        {
                            user_id = creatorId,
                            title = "Knowledge Content Restored",
                            message = $"Your knowledge item '{itemTitle}' has been restored by a content manager. It is now visible to other users again.",
                            type = "Update",
                            related_item_type = "Knowledge_Item",
                            related_item_id = id,
                            is_read = false,
                            created_at = DateTime.Now
                        };
                        _context.Notifications.Add(notification);
                    }

                    _context.SaveChanges();

                    TempData["Success"] = "Knowledge item restored successfully!";
                }
                else
                {
                    TempData["Error"] = "Knowledge item not found.";
                }

                return RedirectToAction("Archived_Content");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring knowledge item");
                TempData["Error"] = "Error restoring knowledge item. Please try again.";
                return RedirectToAction("Archived_Content");
            }
        }

        // Manage Categories
        public IActionResult Categories()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        // View Policies (Read-only for Content Managers)
        public IActionResult ViewPolicies()
        {
            if (!_session.IsLogin || _session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            // Get only active policies for content managers to view
            var policies = _context.Policies
                .Include(p => p.CreatedBy)
                .Include(p => p.ApprovedBy)
                .Where(p => p.status == "Active")
                .OrderByDescending(p => p.policy_id)
                .ToList();

            return View(policies);
        }

        // Best Practices Management
        public IActionResult Best_Practices(string search, string status)
        {
            if (!_session.IsLogin || _session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            // Get all best practices
            var query = _context.Best_Practices
                .Include(bp => bp.CreatedBy)
                .Include(bp => bp.Bookmark)
                    .ThenInclude(b => b.Knowledge_Item)
                .Where(bp => bp.status != "Delete" && bp.status != "Archived");

            // Apply search filter
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(bp => (bp.title != null && bp.title.Contains(search)) ||
                                         (bp.description != null && bp.description.Contains(search)));
            }

            // Apply status filter
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(bp => bp.status == status);
            }

            var bestPractices = query.OrderByDescending(bp => bp.practice_id).ToList();

            ViewBag.SearchTerm = search;
            ViewBag.SelectedStatus = status;

            return View(bestPractices);
        }

        // Archive Best Practice
        [HttpPost]
        public IActionResult ArchiveBestPractice(int id)
        {
            if (!_session.IsLogin || _session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var bestPractice = _context.Best_Practices
                    .Include(bp => bp.CreatedBy)
                    .FirstOrDefault(bp => bp.practice_id == id);
                    
                if (bestPractice != null)
                {
                    // Store creator info and title before archiving
                    var creatorId = bestPractice.created_by_id;
                    var practiceTitle = bestPractice.title;

                    bestPractice.status = "Archived";

                    // Log activity
                    var activityLog = new Activity_Log
                    {
                        user_id = _session.UserId ?? 0,
                        action = "Archived Best Practice",
                        description = $"Archived best practice: {bestPractice.title}",
                        log_date = DateTime.Now
                    };
                    _context.Activity_Logs.Add(activityLog);

                    // Create notification for the content owner
                    if (creatorId > 0)
                    {
                        var notification = new Notification
                        {
                            user_id = creatorId,
                            title = "Best Practice Archived",
                            message = $"Your best practice '{practiceTitle}' has been archived by a content manager. It is no longer visible to other users but can be restored if needed.",
                            type = "Archive",
                            related_item_type = "Best_Practice",
                            related_item_id = id,
                            is_read = false,
                            created_at = DateTime.Now
                        };
                        _context.Notifications.Add(notification);
                    }

                    _context.SaveChanges();

                    TempData["SuccessMessage"] = "Best practice archived successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Best practice not found.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"ArchiveBestPractice Error: {ex.Message}");
                TempData["ErrorMessage"] = "An error occurred while archiving the best practice.";
            }

            return RedirectToAction("Best_Practices");
        }

        // Archived Best Practices Management
        public IActionResult Archived_BestPractices(string search)
        {
            if (!_session.IsLogin || _session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            // Get all archived best practices
            var query = _context.Best_Practices
                .Include(bp => bp.CreatedBy)
                .Include(bp => bp.Bookmark)
                    .ThenInclude(b => b.Knowledge_Item)
                .Where(bp => bp.status == "Archived");

            // Apply search filter
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(bp => (bp.title != null && bp.title.Contains(search)) ||
                                         (bp.description != null && bp.description.Contains(search)) ||
                                         (bp.applicability_level != null && bp.applicability_level.Contains(search)));
            }

            var archivedBestPractices = query.OrderByDescending(bp => bp.practice_id).ToList();

            ViewBag.SearchTerm = search;

            return View(archivedBestPractices);
        }

        // Restore Best Practice from Archive
        [HttpPost]
        public IActionResult RestoreBestPractice(int id)
        {
            if (!_session.IsLogin || _session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var bestPractice = _context.Best_Practices.Find(id);
                if (bestPractice != null)
                {
                    bestPractice.status = "Active";
                    _context.SaveChanges();

                    // Log activity
                    var activityLog = new Activity_Log
                    {
                        user_id = _session.UserId ?? 0,
                        action = "Restored Best Practice",
                        description = $"Restored best practice: {bestPractice.title}",
                        log_date = DateTime.Now
                    };
                    _context.Activity_Logs.Add(activityLog);
                    _context.SaveChanges();

                    TempData["SuccessMessage"] = "Best practice restored successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Best practice not found.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"RestoreBestPractice Error: {ex.Message}");
                TempData["ErrorMessage"] = "An error occurred while restoring the best practice.";
            }

            return RedirectToAction("Archived_BestPractices");
        }

        // Lessons Learned Management
        public IActionResult Lessons_Learned(string search, string status)
        {
            if (!_session.IsLogin || _session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            // Get all lessons learned
            var query = _context.Lesson_Learneds
                .Include(ll => ll.CreatedBy)
                .Include(ll => ll.Bookmark)
                    .ThenInclude(b => b.Knowledge_Item)
                .Where(ll => ll.status != "Delete");

            // Apply search filter
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(ll => (ll.title != null && ll.title.Contains(search)) ||
                                         (ll.description != null && ll.description.Contains(search)));
            }

            // Apply status filter
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(ll => ll.status == status);
            }

            var lessonsLearned = query.OrderByDescending(ll => ll.lesson_id).ToList();

            ViewBag.SearchTerm = search;
            ViewBag.SelectedStatus = status;

            return View(lessonsLearned);
        }

        // Archive Lesson Learned
        [HttpPost]
        public IActionResult ArchiveLessonLearned(int id)
        {
            if (!_session.IsLogin || _session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var lessonLearned = _context.Lesson_Learneds.Find(id);
                if (lessonLearned != null)
                {
                    lessonLearned.status = "Archived";
                    _context.SaveChanges();

                    // Log activity
                    var activityLog = new Activity_Log
                    {
                        user_id = _session.UserId ?? 0,
                        action = "Archived Lesson Learned",
                        description = $"Archived lesson learned: {lessonLearned.title}",
                        log_date = DateTime.Now
                    };
                    _context.Activity_Logs.Add(activityLog);
                    _context.SaveChanges();

                    TempData["SuccessMessage"] = "Lesson learned archived successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Lesson learned not found.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"ArchiveLessonLearned Error: {ex.Message}");
                TempData["ErrorMessage"] = "An error occurred while archiving the lesson learned.";
            }

            return RedirectToAction("Lessons_Learned");
        }

        // Archived Lessons Learned
        public IActionResult Archived_LessonsLearned(string search)
        {
            if (!_session.IsLogin || _session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            // Get archived lessons learned
            var query = _context.Lesson_Learneds
                .Include(ll => ll.CreatedBy)
                .Include(ll => ll.Bookmark)
                    .ThenInclude(b => b.Knowledge_Item)
                .Where(ll => ll.status == "Archived");

            // Apply search filter
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(ll => (ll.title != null && ll.title.Contains(search)) ||
                                         (ll.description != null && ll.description.Contains(search)) ||
                                         (ll.related_project != null && ll.related_project.Contains(search)));
            }

            var archivedLessonsLearned = query.OrderByDescending(ll => ll.lesson_id).ToList();

            ViewBag.SearchTerm = search;

            return View(archivedLessonsLearned);
        }

        // Restore Lesson Learned
        [HttpPost]
        public IActionResult RestoreLessonLearned(int id)
        {
            if (!_session.IsLogin || _session.Role != "Content Manager")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var lessonLearned = _context.Lesson_Learneds.Find(id);
                if (lessonLearned != null)
                {
                    lessonLearned.status = "Active";
                    _context.SaveChanges();

                    // Log activity
                    var activityLog = new Activity_Log
                    {
                        user_id = _session.UserId ?? 0,
                        action = "Restored Lesson Learned",
                        description = $"Restored lesson learned: {lessonLearned.title}",
                        log_date = DateTime.Now
                    };
                    _context.Activity_Logs.Add(activityLog);
                    _context.SaveChanges();

                    TempData["SuccessMessage"] = "Lesson learned restored successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Lesson learned not found.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"RestoreLessonLearned Error: {ex.Message}");
                TempData["ErrorMessage"] = "An error occurred while restoring the lesson learned.";
            }

            return RedirectToAction("Archived_LessonsLearned");
        }
    }
}
