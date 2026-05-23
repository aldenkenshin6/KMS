using Microsoft.AspNetCore.Mvc;
using KMS_Project.Services.Sessions;
using KMS_Project.Services;
using Microsoft.EntityFrameworkCore;
using KMS_Project.Models.Data_Binding;
using Microsoft.AspNetCore.Identity;
using KMS_Project.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace KMS_Project.Controllers
{
    public class AdminController : BaseController
    {

        public AdminController(ILogger<AdminController> logger, Session session, KMS_Context context)
            : base(logger, session, context)
        {

        }

        public IActionResult Index()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            // Fetch dashboard statistics from database
            var viewModel = new AdminDashboardViewModel
            {
                TotalUsers = _context.Users.Count(),
                TotalKnowledgeItems = _context.Knowledge_Items.Count(),
                TotalCategories = _context.Categories.Count(),
                TotalActiveSubscriptions = _context.Subscriptions
                    .Count(s => s.status == "Active"),
                TotalDownloads = _context.Download_Logs.Count(),
                TotalBookmarks = _context.Bookmarks.Count(),
                TotalLessonsLearned = _context.Lesson_Learneds.Count(),
                TotalBestPractices = _context.Best_Practices.Count(),
                TotalPayments = _context.Payments.Any() ? _context.Payments.Sum(p => p.amount) : 0,
                RecentActivities = _context.Activity_Logs
                    .Include(a => a.User)
                    .OrderByDescending(a => a.log_date)
                    .Take(5)
                    .ToList()
            };

            // User Growth Data - Monthly for the past 12 months (Cumulative)
            var twelveMonthsAgo = DateTime.Now.AddMonths(-11).Date;
            var allMonths = new List<MonthlyUserData>();
            
            for (int i = 11; i >= 0; i--)
            {
                var date = DateTime.Now.AddMonths(-i);
                var monthStart = new DateTime(date.Year, date.Month, 1);
                var monthEnd = monthStart.AddMonths(1);
                
                // Get cumulative count up to this month
                var cumulativeCount = _context.Users
                    .Count(u => u.created_at < monthEnd);
                
                allMonths.Add(new MonthlyUserData
                {
                    Month = date.ToString("MMM"),
                    UserCount = cumulativeCount
                });
            }
            viewModel.UserGrowthData = allMonths;

            // Category Distribution
            viewModel.CategoryDistribution = _context.Knowledge_Items
                .Include(k => k.Category)
                .GroupBy(k => k.Category!.category_name)
                .Select(g => new CategoryData
                {
                    CategoryName = g.Key ?? "Uncategorized",
                    ItemCount = g.Count()
                })
                .OrderByDescending(c => c.ItemCount)
                .ToList();

            // Weekly Activity Data - Last 7 days
            var sevenDaysAgo = DateTime.Now.AddDays(-6);
            var weeklyActivity = new List<WeeklyActivityData>();
            
            for (int i = 6; i >= 0; i--)
            {
                var date = DateTime.Now.AddDays(-i);
                var dayName = date.ToString("ddd");
                
                var downloads = _context.Download_Logs
                    .Count(d => d.download_date.Date == date.Date);
                
                var bookmarks = _context.Bookmarks
                    .Where(b => _context.Activity_Logs
                        .Any(a => a.user_id == b.user_id && 
                                  a.log_date.Date == date.Date && 
                                  a.action!.Contains("bookmark")))
                    .Count();
                
                var views = _context.Activity_Logs
                    .Count(a => a.log_date.Date == date.Date && 
                                a.action!.ToLower().Contains("view"));
                
                weeklyActivity.Add(new WeeklyActivityData
                {
                    Day = dayName,
                    Downloads = downloads,
                    Bookmarks = bookmarks,
                    Views = views
                });
            }
            viewModel.WeeklyActivity = weeklyActivity;

            // Weekly Revenue - Last 4 weeks
            var fourWeeksAgo = DateTime.Now.AddDays(-28);
            var weeklyRevenue = new List<WeeklyRevenueData>();
            
            for (int i = 3; i >= 0; i--)
            {
                var weekStart = DateTime.Now.AddDays(-7 * (i + 1));
                var weekEnd = DateTime.Now.AddDays(-7 * i);
                
                var revenue = _context.Payments
                    .Where(p => p.payment_date >= weekStart && p.payment_date < weekEnd)
                    .Sum(p => p.amount);
                
                weeklyRevenue.Add(new WeeklyRevenueData
                {
                    Week = $"Week {4 - i}",
                    Revenue = revenue
                });
            }
            viewModel.WeeklyRevenue = weeklyRevenue;

            return View(viewModel);
        }

        // READ - List all knowledge items
        public IActionResult Knowledge()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            // Fetch all knowledge items with related data
            var knowledgeItems = _context.Knowledge_Items
                .Include(k => k.Category)
                .Include(k => k.Users)
                .OrderByDescending(k => k.created_at)
                .ToList();

            // Calculate statistics
            ViewBag.TotalItems = knowledgeItems.Count;
            ViewBag.PublishedItems = knowledgeItems.Count(k => k.status == "Published");
            ViewBag.DraftItems = knowledgeItems.Count(k => k.status == "Draft");
            ViewBag.TotalDownloads = _context.Download_Logs.Count();

            // Get download counts per item
            var downloadCounts = _context.Download_Logs
                .GroupBy(d => d.knowledge_id)
                .Select(g => new { KnowledgeId = g.Key, Count = g.Count() })
                .ToDictionary(x => x.KnowledgeId, x => x.Count);

            ViewBag.DownloadCounts = downloadCounts;

            // Get all categories for filter dropdown
            ViewBag.Categories = _context.Categories.OrderBy(c => c.category_name).ToList();

            // Get all unique authors for filter dropdown
            ViewBag.Authors = _context.Users
                .Where(u => _context.Knowledge_Items.Any(k => k.user_id == u.user_id))
                .OrderBy(u => u.full_name)
                .ToList();

            return View(knowledgeItems);
        }

        // AJAX endpoint for filtering knowledge items
        [HttpGet]
        public JsonResult GetKnowledgeData(int page = 1, int pageSize = 10, string search = "", string category = "", string status = "", string author = "")
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            // Start with base query
            var knowledgeQuery = _context.Knowledge_Items
                .Include(k => k.Category)
                .Include(k => k.Users)
                .AsQueryable();

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.ToLower();
                knowledgeQuery = knowledgeQuery.Where(k =>
                    (k.title != null && k.title.ToLower().Contains(search)) ||
                    (k.description != null && k.description.ToLower().Contains(search)));
            }

            // Apply category filter
            if (!string.IsNullOrWhiteSpace(category))
            {
                knowledgeQuery = knowledgeQuery.Where(k => k.Category != null && k.Category.category_name == category);
            }

            // Apply status filter
            if (!string.IsNullOrWhiteSpace(status))
            {
                knowledgeQuery = knowledgeQuery.Where(k => k.status == status);
            }

            // Apply author filter
            if (!string.IsNullOrWhiteSpace(author))
            {
                knowledgeQuery = knowledgeQuery.Where(k => k.Users != null && k.Users.full_name == author);
            }

            // Order by created date
            knowledgeQuery = knowledgeQuery.OrderByDescending(k => k.created_at);

            // Get total count for pagination
            var totalItems = knowledgeQuery.Count();
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            // Apply pagination
            var items = knowledgeQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(k => new
                {
                    knowledgeId = k.knowledge_id,
                    title = k.title ?? "Untitled",
                    description = k.description ?? "",
                    categoryName = k.Category != null ? k.Category.category_name : "Uncategorized",
                    authorName = k.Users != null ? k.Users.full_name : "Unknown",
                    status = k.status ?? "Draft",
                    createdAt = k.created_at.ToString("MMM dd, yyyy"),
                    downloadCount = _context.Download_Logs.Count(d => d.knowledge_id == k.knowledge_id),
                    views = 0 // Placeholder for views
                })
                .ToList();

            return Json(new
            {
                success = true,
                items = items,
                currentPage = page,
                totalPages = totalPages,
                pageSize = pageSize,
                totalRecords = totalItems
            });
        }

        // READ - List all users
        public IActionResult Users(int page = 1, int pageSize = 10)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            // Start with base query - active students
            var usersQuery = _context.Users
                .Include(u => u.Roles)
                .Where(u => u.status == "Active" && u.Roles != null && u.Roles.role_name == "Student")
                .AsQueryable();

            // Order by created date
            usersQuery = usersQuery.OrderByDescending(u => u.created_at);

            // Get total count for pagination
            var totalUsers = usersQuery.Count();
            var totalPages = (int)Math.Ceiling(totalUsers / (double)pageSize);

            // Apply pagination
            var users = usersQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // Pagination info
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalRecords = totalUsers;

            // Calculate statistics from all users
            var allUsers = _context.Users.ToList();
            ViewBag.TotalUsers = _context.Users.Count(u => u.status == "Active" && u.Roles != null && u.Roles.role_name == "Student");
            ViewBag.ActiveUsers = totalUsers; // Filtered count
            ViewBag.InactiveUsers = allUsers.Count(u => u.status == "Inactive" || u.status == "Archived" || u.status == "Deleted");
            ViewBag.AdminUsers = allUsers.Count(u => u.Roles != null && u.Roles.role_name == "Admin");

            // Get knowledge items count per user
            var knowledgeItemCounts = _context.Knowledge_Items
                .GroupBy(k => k.user_id)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToDictionary(x => x.UserId, x => x.Count);

            ViewBag.KnowledgeItemCounts = knowledgeItemCounts;

            // Get subscription info per user
            var activeSubscriptions = _context.Subscriptions
                .Where(s => s.status == "Active")
                .GroupBy(s => s.user_id)
                .Select(g => new { UserId = g.Key, HasSubscription = true })
                .ToDictionary(x => x.UserId, x => x.HasSubscription);

            ViewBag.ActiveSubscriptions = activeSubscriptions;

            // Get all roles for filter dropdown
            ViewBag.Roles = _context.Roles.OrderBy(r => r.role_name).ToList();

            return View(users);
        }

        // AJAX endpoint for filtering users
        [HttpGet]
        public JsonResult GetUsersData(int page = 1, int pageSize = 10, string search = "", string role = "", string status = "", string subscription = "")
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            // Start with base query - active students
            var usersQuery = _context.Users
                .Include(u => u.Roles)
                .Where(u => u.status == "Active" && u.Roles != null && u.Roles.role_name == "Student")
                .AsQueryable();

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.ToLower();
                usersQuery = usersQuery.Where(u =>
                    (u.full_name != null && u.full_name.ToLower().Contains(search)) ||
                    (u.email != null && u.email.ToLower().Contains(search)));
            }

            // Apply role filter
            if (!string.IsNullOrWhiteSpace(role))
            {
                usersQuery = usersQuery.Where(u => u.Roles != null && u.Roles.role_name == role);
            }

            // Apply status filter
            if (!string.IsNullOrWhiteSpace(status))
            {
                usersQuery = usersQuery.Where(u => u.status == status);
            }

            // Apply subscription filter
            if (!string.IsNullOrWhiteSpace(subscription))
            {
                if (subscription == "Active Subscription")
                {
                    var activeSubscriptionUserIds = _context.Subscriptions
                        .Where(s => s.status == "Active")
                        .Select(s => s.user_id)
                        .Distinct();
                    usersQuery = usersQuery.Where(u => activeSubscriptionUserIds.Contains(u.user_id));
                }
                else if (subscription == "No Subscription")
                {
                    var activeSubscriptionUserIds = _context.Subscriptions
                        .Where(s => s.status == "Active")
                        .Select(s => s.user_id)
                        .Distinct();
                    usersQuery = usersQuery.Where(u => !activeSubscriptionUserIds.Contains(u.user_id));
                }
            }

            // Order by created date
            usersQuery = usersQuery.OrderByDescending(u => u.created_at);

            // Get total count for pagination
            var totalUsers = usersQuery.Count();
            var totalPages = (int)Math.Ceiling(totalUsers / (double)pageSize);

            // Apply pagination
            var users = usersQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new
                {
                    userId = u.user_id,
                    fullName = u.full_name ?? "Unknown",
                    email = u.email,
                    roleName = u.Roles != null ? u.Roles.role_name : "No Role",
                    status = u.status,
                    createdAt = u.created_at.ToString("MMM dd, yyyy"),
                    knowledgeItemCount = _context.Knowledge_Items.Count(k => k.user_id == u.user_id),
                    hasSubscription = _context.Subscriptions.Any(s => s.user_id == u.user_id && s.status == "Active")
                })
                .ToList();

            return Json(new
            {
                success = true,
                users = users,
                currentPage = page,
                totalPages = totalPages,
                pageSize = pageSize,
                totalRecords = totalUsers
            });
        }

        // READ - List archived users
        public IActionResult Archived_Users()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            // Fetch archived users (Inactive status)
            var archivedUsers = _context.Users
                .Include(u => u.Roles)
                .Where(u => u.status == "Inactive" || u.status == "Archived" || u.status == "Deleted")
                .OrderByDescending(u => u.created_at)
                .ToList();

            // Calculate statistics
            ViewBag.TotalArchivedUsers = archivedUsers.Count;
            ViewBag.InactiveUsers = archivedUsers.Count(u => u.status == "Inactive");
            ViewBag.DeletedUsers = archivedUsers.Count(u => u.status == "Deleted");
            ViewBag.ArchivedThisMonth = archivedUsers.Count(u => u.created_at.Month == DateTime.Now.Month && u.created_at.Year == DateTime.Now.Year);

            // Get knowledge items count per user
            var knowledgeItemCounts = _context.Knowledge_Items
                .GroupBy(k => k.user_id)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToDictionary(x => x.UserId, x => x.Count);

            ViewBag.KnowledgeItemCounts = knowledgeItemCounts;

            // Get all roles for filter dropdown
            ViewBag.Roles = _context.Roles.OrderBy(r => r.role_name).ToList();

            return View(archivedUsers);
        }

        // Get Knowledge Item Details for Modal (AJAX)
        [HttpGet]
        public JsonResult Details(int id)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            try
            {
                var knowledge = _context.Knowledge_Items
                    .Include(k => k.Category)
                    .Include(k => k.Users)
                    .FirstOrDefault(k => k.knowledge_id == id);

                if (knowledge == null)
                {
                    return Json(new { success = false, message = "Knowledge item not found" });
                }

                // Get download count
                var downloadCount = _context.Download_Logs.Count(d => d.knowledge_id == id);

                var result = new
                {
                    success = true,
                    data = new
                    {
                        knowledge_id = knowledge.knowledge_id,
                        title = knowledge.title,
                        description = knowledge.description,
                        content_type = knowledge.content_type,
                        category_name = knowledge.Category?.category_name ?? "Uncategorized",
                        category_id = knowledge.category_id,
                        author_name = knowledge.Users?.full_name ?? "Unknown",
                        author_email = knowledge.Users?.email ?? "",
                        status = knowledge.status,
                        file_path = knowledge.file_path,
                        created_at = knowledge.created_at.ToString("MMM dd, yyyy"),
                        download_count = downloadCount
                    }
                };

                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError($"GetKnowledgeDetails Error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred while fetching knowledge details" });
            }
        }

        // CREATE - Show create form
        public IActionResult Create()
        {
            return View();
        }

        // CREATE - Handle form submission
        [HttpPost]
        public IActionResult Create(string title, string category)
        {
            // TODO: Add logic to save to database
            return RedirectToAction("Knowledge");
        }

        // UPDATE - Show edit form
        public IActionResult Edit(int id)
        {
            return View();
        }

        // Update Knowledge Item (AJAX)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult UpdateKnowledge(int knowledge_id, string title, string description, int category_id, string status)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            try
            {
                var knowledge = _context.Knowledge_Items.FirstOrDefault(k => k.knowledge_id == knowledge_id);
                if (knowledge == null)
                {
                    return Json(new { success = false, message = "Knowledge item not found" });
                }

                // Validate required fields
                if (string.IsNullOrWhiteSpace(title))
                {
                    return Json(new { success = false, message = "Title is required" });
                }

                // Update fields
                knowledge.title = title;
                knowledge.description = description;
                knowledge.category_id = category_id;
                knowledge.status = status;

                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = "Updated Knowledge Item",
                    description = $"Admin updated knowledge item: {title}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                return Json(new { success = true, message = "Knowledge item updated successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"UpdateKnowledge Error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred while updating the knowledge item" });
            }
        }

        // UPDATE - Handle form submission (legacy)
        [HttpPost]
        public IActionResult Edit(int id, string title, string category)
        {
            // TODO: Add logic to update database
            return RedirectToAction("Knowledge");
        }

        // ARCHIVE - Archive user (soft delete)
        [HttpPost]
        public IActionResult ArchiveUser(int id)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var user = _context.Users.Find(id);
            if (user != null)
            {
                user.status = "Inactive";
                _context.SaveChanges();
            }

            return RedirectToAction("Users");
        }

        // RESTORE - Restore archived user
        [HttpPost]
        public IActionResult RestoreUser(int id)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var user = _context.Users.Find(id);
            if (user != null)
            {
                user.status = "Active";
                _context.SaveChanges();
            }

            return RedirectToAction("Archived_Users");
        }

        // EDIT USER - Show edit form
        public IActionResult EditUser(int id)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var user = _context.Users.Include(u => u.Roles).FirstOrDefault(u => u.user_id == id);
            if (user == null)
            {
                return NotFound();
            }

            // Load roles for dropdown
            ViewBag.Roles = _context.Roles.ToList();

            return View("Edit", user);
        }

        // EDIT USER - Handle form submission
        [HttpPost]
        public IActionResult EditUser(int id, string full_name, string email, int role_id, string status)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var user = _context.Users.Find(id);
            if (user == null)
            {
                TempData["ErrorMessage"] = "User not found.";
                return RedirectToAction("Users");
            }

            try
            {
                user.full_name = full_name;
                user.email = email;
                user.role_id = role_id;
                user.status = status;
                _context.SaveChanges();

                TempData["SuccessMessage"] = "User updated successfully!";
                return RedirectToAction("Users");
            }
            catch (Exception ex)
            {
                // If there's an error, reload the roles and return to edit view
                ViewBag.Roles = _context.Roles.ToList();
                TempData["ErrorMessage"] = "Error updating user: " + ex.Message;
                return View("Edit", user);
            }
        }

        // Get User Details for Modal (AJAX)
        [HttpGet]
        public JsonResult GetUserDetails(int id)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            try
            {
                var user = _context.Users
                    .Include(u => u.Roles)
                    .FirstOrDefault(u => u.user_id == id);

                if (user == null)
                {
                    return Json(new { success = false, message = "User not found" });
                }

                // Get knowledge item count
                var knowledgeCount = _context.Knowledge_Items.Count(k => k.user_id == id);

                // Check active subscription
                var hasActiveSubscription = _context.Subscriptions
                    .Any(s => s.user_id == id && s.status == "Active" && s.end_date > DateTime.Now);

                var result = new
                {
                    success = true,
                    data = new
                    {
                        user_id = user.user_id,
                        full_name = user.full_name ?? "Unknown",
                        email = user.email ?? "",
                        role_name = user.Roles?.role_name ?? "No Role",
                        role_id = user.role_id,
                        status = user.status ?? "Active",
                        created_at = user.created_at.ToString("MMM dd, yyyy"),
                        knowledge_count = knowledgeCount,
                        has_subscription = hasActiveSubscription
                    }
                };

                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError($"GetUserDetails Error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred while fetching user details" });
            }
        }

        // Update User (AJAX)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult UpdateUser(int user_id, string full_name, string email, int role_id, string status)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            try
            {
                var user = _context.Users.Find(user_id);
                if (user == null)
                {
                    return Json(new { success = false, message = "User not found" });
                }

                // Validate inputs
                if (string.IsNullOrWhiteSpace(full_name))
                {
                    return Json(new { success = false, message = "Full name is required" });
                }

                if (string.IsNullOrWhiteSpace(email))
                {
                    return Json(new { success = false, message = "Email is required" });
                }

                // Check if email is already taken by another user
                var existingUser = _context.Users.FirstOrDefault(u => u.email == email && u.user_id != user_id);
                if (existingUser != null)
                {
                    return Json(new { success = false, message = "Email is already taken by another user" });
                }

                // Update user fields
                user.full_name = full_name;
                user.email = email;
                user.role_id = role_id;
                user.status = status;

                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = "Updated User",
                    description = $"Admin updated user: {full_name}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                return Json(new { success = true, message = "User updated successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"UpdateUser Error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred while updating the user" });
            }
        }

        // Change User Password (AJAX)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult ChangeUserPassword(int user_id, string new_password)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            try
            {
                var user = _context.Users.Find(user_id);
                if (user == null)
                {
                    return Json(new { success = false, message = "User not found" });
                }

                // Validate password requirements
                if (string.IsNullOrWhiteSpace(new_password) || new_password.Length < 12)
                {
                    return Json(new { success = false, message = "Password must be at least 12 characters long" });
                }

                if (!new_password.Any(char.IsUpper))
                {
                    return Json(new { success = false, message = "Password must contain at least one uppercase letter" });
                }

                if (!new_password.Any(char.IsLower))
                {
                    return Json(new { success = false, message = "Password must contain at least one lowercase letter" });
                }

                if (!new_password.Any(char.IsDigit))
                {
                    return Json(new { success = false, message = "Password must contain at least one number" });
                }

                if (!new_password.Any(ch => !char.IsLetterOrDigit(ch)))
                {
                    return Json(new { success = false, message = "Password must contain at least one special character" });
                }

                // Hash the password
                var passwordHasher = new PasswordHasher<User>();
                user.password = passwordHasher.HashPassword(user, new_password);

                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = "Changed User Password",
                    description = $"Admin changed password for user: {user.full_name}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                return Json(new { success = true, message = "Password changed successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"ChangeUserPassword Error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred while changing the password" });
            }
        }

        // DELETE - Handle delete action
        [HttpPost]
        [HttpPost]
        public IActionResult ArchiveKnowledgeItem(int id)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var item = _context.Knowledge_Items
                .Include(ki => ki.Users)
                .FirstOrDefault(ki => ki.knowledge_id == id);
                
            if (item != null)
            {
                // Store creator info and title before archiving
                var creatorId = item.user_id;
                var itemTitle = item.title;

                item.status = "Archived";

                // Create notification for the content owner
                if (creatorId > 0)
                {
                    var notification = new Notification
                    {
                        user_id = creatorId,
                        title = "Knowledge Content Archived",
                        message = $"Your knowledge item '{itemTitle}' has been archived by an administrator. It is no longer visible to other users but can be restored if needed.",
                        type = "Archive",
                        related_item_type = "Knowledge_Item",
                        related_item_id = id,
                        is_read = false,
                        created_at = DateTime.Now
                    };
                    _context.Notifications.Add(notification);
                }

                _context.SaveChanges();
            }

            return RedirectToAction("Knowledge");
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            // TODO: Add logic to delete from database
            return RedirectToAction("Knowledge");
        }

        // Manage Policies (Admin can create, view their drafts and active policies)
        public IActionResult ManagePolicies(string? status)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            // Get policies created by this admin or active policies
            var query = _context.Policies
                .Include(p => p.CreatedBy)
                .Include(p => p.ApprovedBy)
                .Where(p => p.created_by_id == _session.UserId || p.status == "Active");

            // Apply status filter
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(p => p.status == status);
            }

            var policies = query.OrderByDescending(p => p.policy_id).ToList();

            ViewBag.SelectedStatus = status ?? "All";
            return View(policies);
        }

        // Create Policy (GET)
        public IActionResult CreatePolicy()
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        // Create Policy (POST)
        [HttpPost]
        public IActionResult CreatePolicy(string title, string content)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var policy = new Policy
                {
                    title = title,
                    content = content,
                    version = "1.0",
                    status = "Draft",
                    created_by_id = _session.UserId ?? 0,
                    approved_by_id = _session.UserId ?? 0 // Will be updated when Super Admin approves
                };

                _context.Policies.Add(policy);
                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = "Created Policy (Draft)",
                    description = $"Admin created draft policy: {title}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                TempData["SuccessMessage"] = "Policy created successfully! Waiting for Super Admin approval.";
                return RedirectToAction("ManagePolicies");
            }
            catch (Exception ex)
            {
                _logger.LogError($"CreatePolicy Error: {ex.Message}");
                TempData["ErrorMessage"] = "An error occurred while creating the policy.";
                return View();
            }
        }

        // Manage Content Managers
        public IActionResult ManageContentManagers()
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            // Get Content Manager role
            var contentManagerRole = _context.Roles.FirstOrDefault(r => r.role_name == "Content Manager");
            if (contentManagerRole == null)
            {
                TempData["ErrorMessage"] = "Content Manager role not found in the system.";
                return RedirectToAction("Index");
            }

            // Get all Content Managers
            var contentManagers = _context.Users
                .Include(u => u.Roles)
                .Where(u => u.role_id == contentManagerRole.role_id && u.status == "Active")
                .OrderByDescending(u => u.created_at)
                .ToList();

            // Get archived content managers count
            var archivedCount = _context.Users
                .Where(u => u.role_id == contentManagerRole.role_id && u.status == "Inactive")
                .Count();

            ViewBag.ArchivedCount = archivedCount;
            ViewBag.ContentManagerRoleId = contentManagerRole.role_id;

            return View(contentManagers);
        }

        // Add Content Manager (POST)
        [HttpPost]
        public IActionResult AddContentManager(string full_name, string email, string password)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized access" });
            }

            try
            {
                // Validate password requirements
                if (string.IsNullOrEmpty(password) || password.Length < 12)
                {
                    return Json(new { success = false, message = "Password must be at least 12 characters long" });
                }

                if (!password.Any(char.IsUpper))
                {
                    return Json(new { success = false, message = "Password must contain at least one uppercase letter" });
                }

                if (!password.Any(char.IsLower))
                {
                    return Json(new { success = false, message = "Password must contain at least one lowercase letter" });
                }

                if (!password.Any(char.IsDigit))
                {
                    return Json(new { success = false, message = "Password must contain at least one number" });
                }

                var specialChars = "!@#$%^&*()_+-=[]{}|;:',.<>?/~`";
                if (!password.Any(c => specialChars.Contains(c)))
                {
                    return Json(new { success = false, message = "Password must contain at least one special character" });
                }

                // Check if email already exists
                var existingUser = _context.Users.FirstOrDefault(u => u.email == email);
                if (existingUser != null)
                {
                    return Json(new { success = false, message = "Email already exists in the system" });
                }

                // Get Content Manager role
                var contentManagerRole = _context.Roles.FirstOrDefault(r => r.role_name == "Content Manager");
                if (contentManagerRole == null)
                {
                    return Json(new { success = false, message = "Content Manager role not found" });
                }

                // Hash password
                var passwordHasher = new PasswordHasher<User>();
                var newUser = new User
                {
                    full_name = full_name,
                    email = email,
                    role_id = contentManagerRole.role_id,
                    status = "Active",
                    created_at = DateTime.Now,
                    AuthProvider = "Local"
                };
                
                newUser.password = passwordHasher.HashPassword(newUser, password);

                _context.Users.Add(newUser);
                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = "Added Content Manager",
                    description = $"Admin added new Content Manager: {full_name} ({email})",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                return Json(new { success = true, message = "Content Manager added successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"AddContentManager Error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred while adding the Content Manager" });
            }
        }

        // Archive Content Manager
        [HttpPost]
        public IActionResult ArchiveContentManager(int id)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var user = _context.Users.Include(u => u.Roles).FirstOrDefault(u => u.user_id == id);
                if (user != null && user.Roles?.role_name == "Content Manager")
                {
                    user.status = "Inactive";
                    _context.SaveChanges();

                    // Log activity
                    var activityLog = new Activity_Log
                    {
                        user_id = _session.UserId ?? 0,
                        action = "Archived Content Manager",
                        description = $"Admin archived Content Manager: {user.full_name}",
                        log_date = DateTime.Now
                    };
                    _context.Activity_Logs.Add(activityLog);
                    _context.SaveChanges();

                    TempData["SuccessMessage"] = "Content Manager archived successfully!";
                }
                else
                {
                    TempData["ErrorMessage"] = "Content Manager not found.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"ArchiveContentManager Error: {ex.Message}");
                TempData["ErrorMessage"] = "An error occurred while archiving the Content Manager.";
            }

            return RedirectToAction("ManageContentManagers");
        }

        // Edit Content Manager
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditContentManager(int user_id, string full_name, string email)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized access" });
            }

            try
            {
                var user = _context.Users.Include(u => u.Roles).FirstOrDefault(u => u.user_id == user_id);
                if (user == null || user.Roles?.role_name != "Content Manager")
                {
                    return Json(new { success = false, message = "Content Manager not found" });
                }

                // Check if email already exists for another user
                var existingUser = _context.Users.FirstOrDefault(u => u.email == email && u.user_id != user_id);
                if (existingUser != null)
                {
                    return Json(new { success = false, message = "Email already exists in the system" });
                }

                user.full_name = full_name;
                user.email = email;
                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = "Edited Content Manager",
                    description = $"Admin updated Content Manager: {full_name} ({email})",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                return Json(new { success = true, message = "Content Manager updated successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"EditContentManager Error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred while updating the Content Manager" });
            }
        }

        // Change Content Manager Password
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ChangeContentManagerPassword(int user_id, string new_password)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized access" });
            }

            try
            {
                // Validate password requirements
                if (string.IsNullOrEmpty(new_password) || new_password.Length < 12)
                {
                    return Json(new { success = false, message = "Password must be at least 12 characters long" });
                }

                if (!new_password.Any(char.IsUpper))
                {
                    return Json(new { success = false, message = "Password must contain at least one uppercase letter" });
                }

                if (!new_password.Any(char.IsLower))
                {
                    return Json(new { success = false, message = "Password must contain at least one lowercase letter" });
                }

                if (!new_password.Any(char.IsDigit))
                {
                    return Json(new { success = false, message = "Password must contain at least one number" });
                }

                var specialChars = "!@#$%^&*()_+-=[]{}|;:',.<>?/~`";
                if (!new_password.Any(c => specialChars.Contains(c)))
                {
                    return Json(new { success = false, message = "Password must contain at least one special character" });
                }

                var user = _context.Users.Include(u => u.Roles).FirstOrDefault(u => u.user_id == user_id);
                if (user == null || user.Roles?.role_name != "Content Manager")
                {
                    return Json(new { success = false, message = "Content Manager not found" });
                }

                // Hash new password
                var passwordHasher = new PasswordHasher<User>();
                user.password = passwordHasher.HashPassword(user, new_password);
                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = "Changed Content Manager Password",
                    description = $"Admin changed password for Content Manager: {user.full_name}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                return Json(new { success = true, message = "Password changed successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"ChangeContentManagerPassword Error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred while changing the password" });
            }
        }

        // MONETARY GAINS - View revenue statistics
        public IActionResult MonetaryGains()
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                // Get all payments with subscriptions
                var payments = _context.Payments
                    .Include(p => p.Subscription)
                    .ThenInclude(s => s!.User)
                    .Include(p => p.Subscription)
                    .ThenInclude(s => s!.Subscription_Plan)
                    .Where(p => p.payment_status == "Completed" || p.payment_status == "Paid")
                    .OrderByDescending(p => p.payment_date)
                    .ToList();

                // Calculate total revenue
                var totalRevenue = payments.Sum(p => p.amount);

                // Calculate monthly revenue (last 12 months)
                var monthlyData = new List<object>();
                for (int i = 11; i >= 0; i--)
                {
                    var date = DateTime.Now.AddMonths(-i);
                    var monthStart = new DateTime(date.Year, date.Month, 1);
                    var monthEnd = monthStart.AddMonths(1);

                    var monthRevenue = payments
                        .Where(p => p.payment_date >= monthStart && p.payment_date < monthEnd)
                        .Sum(p => p.amount);

                    monthlyData.Add(new
                    {
                        Month = date.ToString("MMM yyyy"),
                        Revenue = monthRevenue
                    });
                }

                // Calculate annual revenue (last 5 years)
                var annualData = new List<object>();
                for (int i = 4; i >= 0; i--)
                {
                    var year = DateTime.Now.Year - i;
                    var yearStart = new DateTime(year, 1, 1);
                    var yearEnd = yearStart.AddYears(1);

                    var yearRevenue = payments
                        .Where(p => p.payment_date >= yearStart && p.payment_date < yearEnd)
                        .Sum(p => p.amount);

                    annualData.Add(new
                    {
                        Year = year.ToString(),
                        Revenue = yearRevenue
                    });
                }

                // Calculate this month and year
                var currentMonthStart = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
                var currentMonthRevenue = payments
                    .Where(p => p.payment_date >= currentMonthStart)
                    .Sum(p => p.amount);

                var currentYearStart = new DateTime(DateTime.Now.Year, 1, 1);
                var currentYearRevenue = payments
                    .Where(p => p.payment_date >= currentYearStart)
                    .Sum(p => p.amount);

                // Calculate previous month for comparison
                var previousMonthStart = currentMonthStart.AddMonths(-1);
                var previousMonthRevenue = payments
                    .Where(p => p.payment_date >= previousMonthStart && p.payment_date < currentMonthStart)
                    .Sum(p => p.amount);

                // Calculate growth percentage
                var monthlyGrowth = previousMonthRevenue > 0 
                    ? ((currentMonthRevenue - previousMonthRevenue) / previousMonthRevenue) * 100 
                    : 0;

                // Payment method breakdown
                var paymentMethodData = payments
                    .GroupBy(p => p.payment_method ?? "Unknown")
                    .Select(g => new
                    {
                        Method = g.Key,
                        Count = g.Count(),
                        Amount = g.Sum(p => p.amount)
                    })
                    .OrderByDescending(x => x.Amount)
                    .ToList();

                // Top paying users
                var topUsers = payments
                    .GroupBy(p => p.Subscription!.User)
                    .Select(g => new
                    {
                        UserName = g.Key!.full_name,
                        Email = g.Key.email,
                        TotalPaid = g.Sum(p => p.amount),
                        PaymentCount = g.Count()
                    })
                    .OrderByDescending(x => x.TotalPaid)
                    .Take(10)
                    .ToList();

                // Recent payments
                var recentPayments = payments.Take(20).ToList();

                // Pass data to view
                ViewBag.TotalRevenue = totalRevenue;
                ViewBag.CurrentMonthRevenue = currentMonthRevenue;
                ViewBag.CurrentYearRevenue = currentYearRevenue;
                ViewBag.MonthlyGrowth = monthlyGrowth;
                ViewBag.TotalTransactions = payments.Count;
                ViewBag.MonthlyData = monthlyData;
                ViewBag.AnnualData = annualData;
                ViewBag.PaymentMethodData = paymentMethodData;
                ViewBag.TopUsers = topUsers;
                ViewBag.RecentPayments = recentPayments;

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError($"MonetaryGains Error: {ex.Message}");
                TempData["ErrorMessage"] = "An error occurred while loading monetary gains data.";
                return RedirectToAction("Index");
            }
        }

        // EXPORT MONETARY GAINS PDF
        public IActionResult ExportMonetaryGainsPDF()
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                // Configure QuestPDF License
                QuestPDF.Settings.License = LicenseType.Community;

                // Get all payments data
                var payments = _context.Payments
                    .Include(p => p.Subscription)
                    .ThenInclude(s => s!.User)
                    .Include(p => p.Subscription)
                    .ThenInclude(s => s!.Subscription_Plan)
                    .Where(p => p.payment_status == "Completed" || p.payment_status == "Paid")
                    .OrderByDescending(p => p.payment_date)
                    .ToList();

                // Calculate statistics
                var totalRevenue = payments.Sum(p => p.amount);
                var currentMonthStart = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
                var currentMonthRevenue = payments
                    .Where(p => p.payment_date >= currentMonthStart)
                    .Sum(p => p.amount);
                var currentYearStart = new DateTime(DateTime.Now.Year, 1, 1);
                var currentYearRevenue = payments
                    .Where(p => p.payment_date >= currentYearStart)
                    .Sum(p => p.amount);

                // Calculate monthly revenue (last 12 months)
                var monthlyData = new List<(string Month, decimal Revenue)>();
                for (int i = 11; i >= 0; i--)
                {
                    var date = DateTime.Now.AddMonths(-i);
                    var monthStart = new DateTime(date.Year, date.Month, 1);
                    var monthEnd = monthStart.AddMonths(1);
                    var monthRevenue = payments
                        .Where(p => p.payment_date >= monthStart && p.payment_date < monthEnd)
                        .Sum(p => p.amount);
                    monthlyData.Add((date.ToString("MMM yyyy"), monthRevenue));
                }

                // Top paying users
                var topUsers = payments
                    .GroupBy(p => p.Subscription!.User)
                    .Select(g => new
                    {
                        UserName = g.Key!.full_name,
                        Email = g.Key.email,
                        TotalPaid = g.Sum(p => p.amount),
                        PaymentCount = g.Count()
                    })
                    .OrderByDescending(x => x.TotalPaid)
                    .Take(10)
                    .ToList();

                // Generate PDF
                var pdfBytes = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(30);
                        page.PageColor(Colors.White);
                        page.DefaultTextStyle(x => x.FontSize(10));

                        // Header
                        page.Header()
                            .Background(Colors.Orange.Medium)
                            .Padding(15)
                            .Column(column =>
                            {
                                column.Item().Text("MONETARY GAINS REPORT")
                                    .FontSize(18)
                                    .FontColor(Colors.White)
                                    .Bold();
                                column.Item().Text($"Generated on {DateTime.Now:MMMM dd, yyyy}")
                                    .FontSize(10)
                                    .FontColor(Colors.White);
                            });

                        // Content
                        page.Content()
                            .PaddingVertical(10)
                            .Column(column =>
                            {
                                column.Spacing(10);

                                // Summary Statistics
                                column.Item().Text("Revenue Overview")
                                    .FontSize(14)
                                    .Bold()
                                    .FontColor(Colors.Orange.Darken2);

                                column.Item().Row(row =>
                                {
                                    row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2)
                                        .Padding(10).Column(col =>
                                        {
                                            col.Item().Text("Total Revenue").FontSize(10).FontColor(Colors.Grey.Darken1);
                                            col.Item().Text($"${totalRevenue:N2}").FontSize(16).Bold().FontColor(Colors.Orange.Medium);
                                        });

                                    row.Spacing(5);

                                    row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2)
                                        .Padding(10).Column(col =>
                                        {
                                            col.Item().Text("This Month").FontSize(10).FontColor(Colors.Grey.Darken1);
                                            col.Item().Text($"${currentMonthRevenue:N2}").FontSize(16).Bold().FontColor(Colors.Orange.Medium);
                                        });

                                    row.Spacing(5);

                                    row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2)
                                        .Padding(10).Column(col =>
                                        {
                                            col.Item().Text("This Year").FontSize(10).FontColor(Colors.Grey.Darken1);
                                            col.Item().Text($"${currentYearRevenue:N2}").FontSize(16).Bold().FontColor(Colors.Orange.Medium);
                                        });
                                });

                                // Monthly Revenue Table
                                column.Item().PaddingTop(15).Text("Monthly Revenue (Last 12 Months)")
                                    .FontSize(12)
                                    .Bold()
                                    .FontColor(Colors.Orange.Darken2);

                                column.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.RelativeColumn();
                                        columns.RelativeColumn();
                                    });

                                    // Header
                                    table.Header(header =>
                                    {
                                        header.Cell().Background(Colors.Orange.Lighten3).Padding(5).Text("Month").Bold().FontSize(10);
                                        header.Cell().Background(Colors.Orange.Lighten3).Padding(5).Text("Revenue").Bold().FontSize(10);
                                    });

                                    // Data
                                    foreach (var data in monthlyData)
                                    {
                                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(data.Month).FontSize(9);
                                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text($"${data.Revenue:N2}").FontSize(9);
                                    }
                                });

                                // Top Paying Users
                                column.Item().PageBreak();
                                column.Item().Text("Top 10 Paying Users")
                                    .FontSize(12)
                                    .Bold()
                                    .FontColor(Colors.Orange.Darken2);

                                column.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.ConstantColumn(30);
                                        columns.RelativeColumn(2);
                                        columns.RelativeColumn(2);
                                        columns.RelativeColumn(1);
                                        columns.RelativeColumn(1);
                                    });

                                    // Header
                                    table.Header(header =>
                                    {
                                        header.Cell().Background(Colors.Orange.Lighten3).Padding(5).Text("#").Bold().FontSize(9);
                                        header.Cell().Background(Colors.Orange.Lighten3).Padding(5).Text("User Name").Bold().FontSize(9);
                                        header.Cell().Background(Colors.Orange.Lighten3).Padding(5).Text("Email").Bold().FontSize(9);
                                        header.Cell().Background(Colors.Orange.Lighten3).Padding(5).Text("Total").Bold().FontSize(9);
                                        header.Cell().Background(Colors.Orange.Lighten3).Padding(5).Text("Count").Bold().FontSize(9);
                                    });

                                    // Data
                                    int rank = 1;
                                    foreach (var user in topUsers)
                                    {
                                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(rank.ToString()).FontSize(8);
                                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(user.UserName ?? "N/A").FontSize(8);
                                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(user.Email ?? "N/A").FontSize(8);
                                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text($"${user.TotalPaid:N2}").Bold().FontColor(Colors.Orange.Medium).FontSize(8);
                                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(user.PaymentCount.ToString()).FontSize(8);
                                        rank++;
                                    }
                                });

                                // Recent Payments
                                column.Item().PageBreak();
                                column.Item().Text("Recent Payments (Last 20)")
                                    .FontSize(12)
                                    .Bold()
                                    .FontColor(Colors.Orange.Darken2);

                                var recentPayments = payments.Take(20);
                                column.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.ConstantColumn(40);
                                        columns.RelativeColumn(2);
                                        columns.RelativeColumn(1);
                                        columns.RelativeColumn(1);
                                        columns.RelativeColumn(1);
                                    });

                                    // Header
                                    table.Header(header =>
                                    {
                                        header.Cell().Background(Colors.Orange.Lighten3).Padding(5).Text("ID").Bold().FontSize(9);
                                        header.Cell().Background(Colors.Orange.Lighten3).Padding(5).Text("User").Bold().FontSize(9);
                                        header.Cell().Background(Colors.Orange.Lighten3).Padding(5).Text("Amount").Bold().FontSize(9);
                                        header.Cell().Background(Colors.Orange.Lighten3).Padding(5).Text("Method").Bold().FontSize(9);
                                        header.Cell().Background(Colors.Orange.Lighten3).Padding(5).Text("Date").Bold().FontSize(9);
                                    });

                                    // Data
                                    foreach (var payment in recentPayments)
                                    {
                                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text($"#{payment.payment_id}").FontSize(8);
                                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(payment.Subscription?.User?.full_name ?? "N/A").FontSize(8);
                                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text($"${payment.amount:N2}").Bold().FontSize(8);
                                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(payment.payment_method ?? "N/A").FontSize(7);
                                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(payment.payment_date.ToString("MMM dd, yy")).FontSize(8);
                                    }
                                });
                            });

                        // Footer
                        page.Footer()
                            .AlignCenter()
                            .Text(text =>
                            {
                                text.Span("Page ");
                                text.CurrentPageNumber();
                                text.Span(" of ");
                                text.TotalPages();
                            });
                    });
                }).GeneratePdf();

                // Return PDF file
                return File(pdfBytes, "application/pdf", $"MonetaryGains_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"ExportMonetaryGainsPDF Error: {ex.Message}");
                TempData["ErrorMessage"] = $"An error occurred while generating the PDF report: {ex.Message}";
                return RedirectToAction("MonetaryGains");
            }
        }

        // Best Practices Management
        public IActionResult BestPractices()
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var bestPractices = _context.Best_Practices
                .Include(bp => bp.CreatedBy)
                .Include(bp => bp.Bookmark)
                .OrderByDescending(bp => bp.practice_id)
                .ToList();

            // Statistics
            ViewBag.TotalPractices = bestPractices.Count;
            ViewBag.ActivePractices = bestPractices.Count(bp => bp.status == "Active");
            ViewBag.ArchivedPractices = bestPractices.Count(bp => bp.status == "Archived");
            ViewBag.DraftPractices = bestPractices.Count(bp => bp.status == "Draft");

            // Get unique creators and applicability levels for filters
            ViewBag.Creators = _context.Users.Include(u => u.Roles).Where(u => u.Roles!.role_name == "Admin" || u.Roles.role_name == "Content Manager").ToList();
            ViewBag.ApplicabilityLevels = bestPractices.Select(bp => bp.applicability_level).Distinct().ToList();

            return View(bestPractices);
        }

        [HttpGet]
        public IActionResult CreateBestPractice()
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Bookmarks = _context.Bookmarks.Include(b => b.User).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateBestPractice(Best_Practice bestPractice)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                if (ModelState.IsValid)
                {
                    bestPractice.created_by_id = _session.UserId ?? 0;
                    _context.Best_Practices.Add(bestPractice);
                    _context.SaveChanges();
                    TempData["SuccessMessage"] = "Best Practice created successfully!";
                    return RedirectToAction("BestPractices");
                }

                ViewBag.Bookmarks = _context.Bookmarks.Include(b => b.User).ToList();
                TempData["ErrorMessage"] = "Please fill in all required fields.";
                return View(bestPractice);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating best practice");
                ViewBag.Bookmarks = _context.Bookmarks.Include(b => b.User).ToList();
                TempData["ErrorMessage"] = "An error occurred while creating the best practice.";
                return View(bestPractice);
            }
        }

        [HttpGet]
        public IActionResult EditBestPractice(int id)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var bestPractice = _context.Best_Practices.Find(id);
            if (bestPractice == null)
            {
                TempData["ErrorMessage"] = "Best Practice not found.";
                return RedirectToAction("BestPractices");
            }

            ViewBag.Bookmarks = _context.Bookmarks.Include(b => b.User).ToList();
            return View(bestPractice);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditBestPractice(Best_Practice bestPractice)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                if (ModelState.IsValid)
                {
                    _context.Best_Practices.Update(bestPractice);
                    _context.SaveChanges();
                    TempData["SuccessMessage"] = "Best Practice updated successfully!";
                    return RedirectToAction("BestPractices");
                }

                ViewBag.Bookmarks = _context.Bookmarks.Include(b => b.User).ToList();
                TempData["ErrorMessage"] = "Please fill in all required fields.";
                return View(bestPractice);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating best practice");
                ViewBag.Bookmarks = _context.Bookmarks.Include(b => b.User).ToList();
                TempData["ErrorMessage"] = "An error occurred while updating the best practice.";
                return View(bestPractice);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ArchiveBestPractice(int id)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            try
            {
                var bestPractice = _context.Best_Practices
                    .Include(bp => bp.CreatedBy)
                    .FirstOrDefault(bp => bp.practice_id == id);
                    
                if (bestPractice == null)
                {
                    return Json(new { success = false, message = "Best Practice not found" });
                }

                // Store creator info and title before archiving
                var creatorId = bestPractice.created_by_id;
                var practiceTitle = bestPractice.title;

                bestPractice.status = "Archived";
                _context.Best_Practices.Update(bestPractice);

                // Create notification for the content owner
                if (creatorId > 0)
                {
                    var notification = new Notification
                    {
                        user_id = creatorId,
                        title = "Best Practice Archived",
                        message = $"Your best practice '{practiceTitle}' has been archived by an administrator. It is no longer visible to other users but can be restored if needed.",
                        type = "Archive",
                        related_item_type = "Best_Practice",
                        related_item_id = id,
                        is_read = false,
                        created_at = DateTime.Now
                    };
                    _context.Notifications.Add(notification);
                }

                _context.SaveChanges();

                return Json(new { success = true, message = "Best Practice archived successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error archiving best practice");
                return Json(new { success = false, message = "An error occurred while archiving the best practice" });
            }
        }

        // Lessons Learned CRUD
        [HttpGet]
        public IActionResult LessonsLearned()
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var lessonsLearned = _context.Lesson_Learneds
                .Include(ll => ll.CreatedBy)
                .Include(ll => ll.Bookmark)
                .OrderByDescending(ll => ll.created_at)
                .ToList();

            ViewBag.TotalLessons = lessonsLearned.Count;
            ViewBag.ActiveLessons = lessonsLearned.Count(ll => ll.status == "Active");
            ViewBag.DraftLessons = lessonsLearned.Count(ll => ll.status == "Draft");
            ViewBag.ArchivedLessons = lessonsLearned.Count(ll => ll.status == "Archived");

            var creators = _context.Users.Include(u => u.Roles).Where(u => u.role_id == 1 || u.role_id == 2).ToList();
            ViewBag.Creators = creators;

            return View(lessonsLearned);
        }

        [HttpGet]
        public IActionResult CreateLessonLearned()
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Bookmarks = _context.Bookmarks.Include(b => b.User).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateLessonLearned(Lesson_Learned lessonLearned)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                if (ModelState.IsValid)
                {
                    lessonLearned.created_by_id = _session.UserId ?? 0;
                    lessonLearned.created_at = DateTime.Now;
                    _context.Lesson_Learneds.Add(lessonLearned);
                    _context.SaveChanges();
                    TempData["SuccessMessage"] = "Lesson Learned created successfully!";
                    return RedirectToAction("LessonsLearned");
                }

                ViewBag.Bookmarks = _context.Bookmarks.Include(b => b.User).ToList();
                TempData["ErrorMessage"] = "Please fill in all required fields.";
                return View(lessonLearned);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating lesson learned");
                ViewBag.Bookmarks = _context.Bookmarks.Include(b => b.User).ToList();
                TempData["ErrorMessage"] = "An error occurred while creating the lesson learned.";
                return View(lessonLearned);
            }
        }

        [HttpGet]
        public IActionResult EditLessonLearned(int id)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var lessonLearned = _context.Lesson_Learneds.Find(id);
            if (lessonLearned == null)
            {
                TempData["ErrorMessage"] = "Lesson Learned not found.";
                return RedirectToAction("LessonsLearned");
            }

            ViewBag.Bookmarks = _context.Bookmarks.Include(b => b.User).ToList();
            return View(lessonLearned);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditLessonLearned(Lesson_Learned lessonLearned)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                if (ModelState.IsValid)
                {
                    _context.Lesson_Learneds.Update(lessonLearned);
                    _context.SaveChanges();
                    TempData["SuccessMessage"] = "Lesson Learned updated successfully!";
                    return RedirectToAction("LessonsLearned");
                }

                ViewBag.Bookmarks = _context.Bookmarks.Include(b => b.User).ToList();
                TempData["ErrorMessage"] = "Please fill in all required fields.";
                return View(lessonLearned);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating lesson learned");
                ViewBag.Bookmarks = _context.Bookmarks.Include(b => b.User).ToList();
                TempData["ErrorMessage"] = "An error occurred while updating the lesson learned.";
                return View(lessonLearned);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ArchiveLessonLearned(int id)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            try
            {
                var lessonLearned = _context.Lesson_Learneds
                    .Include(ll => ll.CreatedBy)
                    .FirstOrDefault(ll => ll.lesson_id == id);
                    
                if (lessonLearned == null)
                {
                    return Json(new { success = false, message = "Lesson Learned not found" });
                }

                // Store the creator ID before archiving
                int creatorId = lessonLearned.created_by_id;
                string lessonTitle = lessonLearned.title ?? "Untitled";

                // Archive the lesson
                lessonLearned.status = "Archived";
                _context.Lesson_Learneds.Update(lessonLearned);

                // Create notification for the content owner
                var notification = new Notification
                {
                    user_id = creatorId,
                    title = "Lesson Learned Archived",
                    message = $"Your lesson learned '{lessonTitle}' has been archived by an administrator. It is no longer visible to other users but can be restored if needed.",
                    type = "Archive",
                    related_item_type = "Lesson_Learned",
                    related_item_id = id,
                    is_read = false,
                    created_at = DateTime.Now
                };
                _context.Notifications.Add(notification);

                _context.SaveChanges();

                return Json(new { success = true, message = "Lesson Learned archived successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error archiving lesson learned");
                return Json(new { success = false, message = "An error occurred while archiving the lesson learned" });
            }
        }

        // Categories Management
        [HttpGet]
        public IActionResult Categories()
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var categories = _context.Categories
                .OrderBy(c => c.category_name)
                .ToList();

            // Get knowledge item counts per category
            var categoryUsage = _context.Knowledge_Items
                .GroupBy(k => k.category_id)
                .Select(g => new { CategoryId = g.Key, Count = g.Count() })
                .ToDictionary(x => x.CategoryId, x => x.Count);

            ViewBag.CategoryUsage = categoryUsage;
            ViewBag.TotalCategories = categories.Count;
            ViewBag.ActiveCategories = categories.Count(c => c.status == "Active");
            ViewBag.ArchivedCategories = categories.Count(c => c.status == "Archived");

            return View(categories);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateCategory(string category_name)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            try
            {
                if (string.IsNullOrWhiteSpace(category_name))
                {
                    return Json(new { success = false, message = "Category name is required" });
                }

                // Check if category already exists
                var existingCategory = _context.Categories
                    .FirstOrDefault(c => c.category_name == category_name.Trim());

                if (existingCategory != null)
                {
                    return Json(new { success = false, message = "Category already exists" });
                }

                var category = new Category
                {
                    category_name = category_name.Trim(),
                    status = "Active"
                };

                _context.Categories.Add(category);
                _context.SaveChanges();

                return Json(new { success = true, message = "Category created successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating category");
                return Json(new { success = false, message = "An error occurred while creating the category" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditCategory(int category_id, string category_name)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            try
            {
                if (string.IsNullOrWhiteSpace(category_name))
                {
                    return Json(new { success = false, message = "Category name is required" });
                }

                var category = _context.Categories.Find(category_id);
                if (category == null)
                {
                    return Json(new { success = false, message = "Category not found" });
                }

                // Check if another category with same name exists
                var existingCategory = _context.Categories
                    .FirstOrDefault(c => c.category_name == category_name.Trim() && c.category_id != category_id);

                if (existingCategory != null)
                {
                    return Json(new { success = false, message = "Another category with this name already exists" });
                }

                category.category_name = category_name.Trim();
                _context.Categories.Update(category);
                _context.SaveChanges();

                return Json(new { success = true, message = "Category updated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating category");
                return Json(new { success = false, message = "An error occurred while updating the category" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ArchiveCategory(int id)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            try
            {
                var category = _context.Categories.Find(id);
                if (category == null)
                {
                    return Json(new { success = false, message = "Category not found" });
                }

                // Check if category is in use
                var knowledgeItemCount = _context.Knowledge_Items
                    .Count(k => k.category_id == id && k.status == "Active");

                if (knowledgeItemCount > 0)
                {
                    return Json(new { 
                        success = false, 
                        message = $"Cannot archive category. It is currently used by {knowledgeItemCount} active knowledge item(s)" 
                    });
                }

                category.status = "Archived";
                _context.Categories.Update(category);
                _context.SaveChanges();

                return Json(new { success = true, message = "Category archived successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error archiving category");
                return Json(new { success = false, message = "An error occurred while archiving the category" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RestoreCategory(int id)
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            try
            {
                var category = _context.Categories.Find(id);
                if (category == null)
                {
                    return Json(new { success = false, message = "Category not found" });
                }

                category.status = "Active";
                _context.Categories.Update(category);
                _context.SaveChanges();

                return Json(new { success = true, message = "Category restored successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring category");
                return Json(new { success = false, message = "An error occurred while restoring the category" });
            }
        }

        // Security & Audit Logs
        public IActionResult AuditLogs(string search, DateTime? startDate, DateTime? endDate, string sortBy = "date")
        {
            if (!_session.IsLogin || _session.Role != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            // Exclude Super Admin logs to prevent lower-level admins from seeing Super Admin activities
            var query = _context.Activity_Logs
                .Include(a => a.User)
                .AsQueryable()
                .Where(a => a.User == null || a.User.Roles == null || a.User.Roles.role_name != "Super Admin");

            // Apply search filter
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(a => 
                    (a.action != null && a.action.Contains(search)) || 
                    (a.description != null && a.description.Contains(search)) ||
                    (a.User != null && a.User.full_name != null && a.User.full_name.Contains(search)) ||
                    (a.User != null && a.User.email != null && a.User.email.Contains(search))
                );
            }

            // Apply date range filter
            if (startDate.HasValue)
            {
                query = query.Where(a => a.log_date >= startDate.Value);
            }
            if (endDate.HasValue)
            {
                query = query.Where(a => a.log_date <= endDate.Value);
            }

            // Apply sorting
            query = sortBy switch
            {
                "user" => query.OrderBy(a => a.User!.full_name),
                "action" => query.OrderBy(a => a.action),
                "date_asc" => query.OrderBy(a => a.log_date),
                _ => query.OrderByDescending(a => a.log_date), // default: date descending
            };

            var auditLogs = query.ToList();

            // Pass filter values to view
            ViewBag.Search = search;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
            ViewBag.SortBy = sortBy;
            ViewBag.TotalLogs = auditLogs.Count;

            return View(auditLogs);
        }
    }
}
