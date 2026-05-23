using Microsoft.AspNetCore.Mvc;
using KMS_Project.Services.Sessions;
using KMS_Project.Services;
using Microsoft.EntityFrameworkCore;
using KMS_Project.Models;
using Microsoft.AspNetCore.Identity;

using Microsoft.SqlServer.Dac;
using System.IO;

namespace KMS_Project.Controllers
{
    public class SuperAdminController : BaseController
    {
        public SuperAdminController(ILogger<SuperAdminController> logger, Session session, KMS_Context context)
            : base(logger, session, context)
        {
        }

        // Super Admin Dashboard
        public IActionResult Index()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            // Fetch comprehensive system statistics
            ViewBag.TotalUsers = _context.Users.Count();
            ViewBag.TotalAdmins = _context.Users.Count(u => u.Roles != null && 
                (u.Roles.role_name == "Admin" || u.Roles.role_name == "Super Admin"));
            ViewBag.TotalContentManagers = _context.Users.Count(u => u.Roles != null && 
                u.Roles.role_name == "Content Manager");
            ViewBag.TotalStudents = _context.Users.Count(u => u.Roles != null && 
                u.Roles.role_name == "Student");
            ViewBag.ActiveUsers = _context.Users.Count(u => u.status == "Active");
            ViewBag.InactiveUsers = _context.Users.Count(u => u.status == "Inactive");
            
            ViewBag.TotalKnowledgeItems = _context.Knowledge_Items.Count();
            ViewBag.ActiveKnowledge = _context.Knowledge_Items.Count(k => k.status == "Active");
            ViewBag.PendingKnowledge = _context.Knowledge_Items.Count(k => k.status == "Pending" || k.status == "Draft");
            
            ViewBag.TotalCategories = _context.Categories.Count();
            ViewBag.TotalRoles = _context.Roles.Count();
            
            ViewBag.TotalSubscriptions = _context.Subscriptions.Count();
            ViewBag.ActiveSubscriptions = _context.Subscriptions.Count(s => s.status == "Active");
            ViewBag.ExpiredSubscriptions = _context.Subscriptions.Count(s => s.status == "Expired");
            
            ViewBag.TotalRevenue = _context.Payments.Any() ? _context.Payments.Where(p => p.payment_status == "Completed").Sum(p => p.amount) : 0;
            ViewBag.MonthlyRevenue = _context.Payments
                .Where(p => p.payment_date.Month == DateTime.Now.Month && 
                            p.payment_date.Year == DateTime.Now.Year)
                .Sum(p => p.amount);
            
            ViewBag.TotalDownloads = _context.Download_Logs.Count();
            ViewBag.TodayDownloads = _context.Download_Logs
                .Count(d => d.download_date.Date == DateTime.Now.Date);
            
            ViewBag.TotalBestPractices = _context.Best_Practices.Count();
            ViewBag.TotalLessonsLearned = _context.Lesson_Learneds.Count();
            ViewBag.TotalBookmarks = _context.Bookmarks.Count();

            // Recent System Activities (Last 10)
            var recentActivities = _context.Activity_Logs
                .Include(a => a.User)
                .OrderByDescending(a => a.log_date)
                .Take(10)
                .ToList();
            ViewBag.RecentActivities = recentActivities;

            // Recent User Registrations
            var recentUsers = _context.Users
                .Include(u => u.Roles)
                .OrderByDescending(u => u.created_at)
                .Take(5)
                .ToList();
            ViewBag.RecentUsers = recentUsers;

            // System Admins List
            var systemAdmins = _context.Users
                .Include(u => u.Roles)
                .Where(u => u.Roles != null && 
                    (u.Roles.role_name == "Admin" || u.Roles.role_name == "Super Admin"))
                .OrderBy(u => u.full_name)
                .ToList();
            ViewBag.SystemAdmins = systemAdmins;

            // Top Categories by Usage
            var topCategories = _context.Knowledge_Items
                .Include(k => k.Category)
                .GroupBy(k => k.Category!.category_name)
                .Select(g => new
                {
                    CategoryName = g.Key ?? "Uncategorized",
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Count)
                .Take(5)
                .ToList();
            ViewBag.TopCategories = topCategories;

            // User Growth - Last 6 Months
            var sixMonthsAgo = DateTime.Now.AddMonths(-5);
            var userGrowth = new List<object>();
            for (int i = 5; i >= 0; i--)
            {
                var date = DateTime.Now.AddMonths(-i);
                var monthStart = new DateTime(date.Year, date.Month, 1);
                var monthEnd = monthStart.AddMonths(1);
                
                var count = _context.Users
                    .Count(u => u.created_at >= monthStart && u.created_at < monthEnd);
                
                userGrowth.Add(new
                {
                    Month = date.ToString("MMM yyyy"),
                    Count = count
                });
            }
            ViewBag.UserGrowth = userGrowth;

            // System Health Metrics
            ViewBag.DatabaseSize = "N/A"; // Would require database-specific query
            ViewBag.SystemUptime = "99.9%"; // Placeholder - requires actual monitoring
            ViewBag.ApiResponseTime = "120ms"; // Placeholder - requires actual monitoring

            return View();
        }

        // Manage All Users (Super Admin can see and manage all users including admins)
        public IActionResult ManageUsers(string role, string status)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var query = _context.Users.Include(u => u.Roles).Where(u => u.Roles != null && u.Roles.role_name == "Admin");

            if (!string.IsNullOrEmpty(role))
            {
                query = query.Where(u => u.Roles != null && u.Roles.role_name == role);
            }

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(u => u.status == status);
            }

            var users = query.OrderBy(u => u.full_name).ToList();
            ViewBag.Roles = _context.Roles.ToList();
            ViewBag.SelectedRole = role;
            ViewBag.SelectedStatus = status;
            
            return View(users);
        }

        // Manage Roles
        public IActionResult ManageRoles()
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var roles = _context.Roles.ToList();
            
            // Get user count for each role
            var roleStats = roles.Select(r => new
            {
                Role = r,
                UserCount = _context.Users.Count(u => u.role_id == r.role_id)
            }).ToList();

            ViewBag.RoleStats = roleStats;
            
            return View(roles);
        }

        // Add New Role
        [HttpPost]
        public IActionResult AddRole(string roleName)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                // Check if role already exists
                var existingRole = _context.Roles.FirstOrDefault(r => r.role_name == roleName);
                if (existingRole != null)
                {
                    TempData["Error"] = "A role with this name already exists.";
                    return RedirectToAction("ManageRoles");
                }

                var newRole = new Role
                {
                    role_name = roleName
                };

                _context.Roles.Add(newRole);
                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = $"Created new role: {roleName}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                TempData["Success"] = $"Role '{roleName}' created successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating role");
                TempData["Error"] = "Error creating role. Please try again.";
            }

            return RedirectToAction("ManageRoles");
        }

        // Edit Role
        [HttpPost]
        public IActionResult EditRole(int roleId, string roleName)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var role = _context.Roles.Find(roleId);
                if (role == null)
                {
                    TempData["Error"] = "Role not found.";
                    return RedirectToAction("ManageRoles");
                }

                // Prevent editing system roles
                if (role.role_name == "Super Admin" || role.role_name == "Admin" || role.role_name == "Student")
                {
                    TempData["Error"] = "System roles cannot be modified.";
                    return RedirectToAction("ManageRoles");
                }

                var oldName = role.role_name;
                role.role_name = roleName;
                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = $"Updated role: {oldName} to {roleName}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                TempData["Success"] = $"Role updated successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating role");
                TempData["Error"] = "Error updating role. Please try again.";
            }

            return RedirectToAction("ManageRoles");
        }

        // Delete Role
        [HttpPost]
        public IActionResult DeleteRole(int roleId)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var role = _context.Roles.Find(roleId);
                if (role == null)
                {
                    TempData["Error"] = "Role not found.";
                    return RedirectToAction("ManageRoles");
                }

                // Prevent deleting system roles
                if (role.role_name == "Super Admin" || role.role_name == "Admin" || role.role_name == "Student" || role.role_name == "Content Manager")
                {
                    TempData["Error"] = "System roles cannot be deleted.";
                    return RedirectToAction("ManageRoles");
                }

                // Check if any users have this role
                var usersWithRole = _context.Users.Count(u => u.role_id == roleId);
                if (usersWithRole > 0)
                {
                    TempData["Error"] = $"Cannot delete role. {usersWithRole} user(s) are assigned to this role.";
                    return RedirectToAction("ManageRoles");
                }

                var roleName = role.role_name;
                _context.Roles.Remove(role);
                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = $"Deleted role: {roleName}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                TempData["Success"] = $"Role '{roleName}' deleted successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting role");
                TempData["Error"] = "Error deleting role. Please try again.";
            }

            return RedirectToAction("ManageRoles");
        }

        // System Settings
        public IActionResult SystemSettings()
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        // Security & Audit Logs
        public IActionResult AuditLogs(string search, DateTime? startDate, DateTime? endDate, string sortBy = "date")
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var query = _context.Activity_Logs
                .Include(a => a.User)
                .AsQueryable().Where(a => a.User != null && a.User.Roles != null && a.User.Roles.role_name == "Admin");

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

        // Database Backup & Maintenance
        public IActionResult DatabaseMaintenance()
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            // Get table counts
            ViewBag.UsersCount = _context.Users.Count();
            ViewBag.KnowledgeCount = _context.Knowledge_Items.Count();
            ViewBag.CategoriesCount = _context.Categories.Count();
            ViewBag.RolesCount = _context.Roles.Count();
            ViewBag.SubscriptionsCount = _context.Subscriptions.Count();
            ViewBag.PoliciesCount = _context.Policies.Count();
            ViewBag.ActivityLogsCount = _context.Activity_Logs.Count();
            ViewBag.BookmarksCount = _context.Bookmarks.Count();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ExportDatabaseBackup()
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var connString = _context.Database.GetDbConnection().ConnectionString;
                
                string tempDir = Path.GetTempPath();
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string bakFilename = $"KMS_Backup_{timestamp}.bacpac";
                string fullPath = Path.Combine(tempDir, bakFilename);

                var dacServices = new DacServices(connString);
                
                var csBuilder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connString);
                string databaseName = csBuilder.InitialCatalog;

                dacServices.ExportBacpac(fullPath, databaseName);

                byte[] fileBytes = System.IO.File.ReadAllBytes(fullPath);
                System.IO.File.Delete(fullPath); // Cleanup

                // Log the action
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = "System Database Backup Exported",
                    log_date = DateTime.Now,
                    description = $"Generated {bakFilename}"
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                return File(fileBytes, "application/octet-stream", bakFilename);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to export Database");
                TempData["Error"] = $"Export Failed: {ex.Message}";
                return RedirectToAction("DatabaseMaintenance");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ImportDatabaseBackup(IFormFile backupFile)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            if (backupFile == null || backupFile.Length == 0)
            {
                TempData["Error"] = "Please select a valid .bacpac file.";
                return RedirectToAction("DatabaseMaintenance");
            }

            if (!backupFile.FileName.EndsWith(".bacpac", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Only .bacpac files are allowed.";
                return RedirectToAction("DatabaseMaintenance");
            }

            try
            {
                var connString = _context.Database.GetDbConnection().ConnectionString;
                string tempDir = Path.GetTempPath();
                string fullPath = Path.Combine(tempDir, backupFile.FileName);

                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    backupFile.CopyTo(stream);
                }

                var dacServices = new DacServices(connString);
                var csBuilder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connString);
                string databaseName = csBuilder.InitialCatalog;

                using (var package = BacPackage.Load(fullPath))
                {
                    dacServices.ImportBacpac(package, databaseName, new DacImportOptions { });
                }

                System.IO.File.Delete(fullPath); // Cleanup

                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = "System Database Restored",
                    log_date = DateTime.Now,
                    description = $"Restored from {backupFile.FileName}"
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                TempData["Success"] = "Database successfully restored!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to restore Database");
                TempData["Error"] = $"Restore Failed: {ex.Message}";
            }

            return RedirectToAction("DatabaseMaintenance");
        }

        // System Analytics
        public IActionResult SystemAnalytics()
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            // Basic metrics
            ViewBag.TotalUsers = _context.Users.Count();
            ViewBag.TotalKnowledge = _context.Knowledge_Items.Count();
            ViewBag.TotalSubscriptions = _context.Subscriptions.Where(s => s.status == "Active").Count();
            ViewBag.TotalRevenue = _context.Payments.Where(p => p.payment_status == "Completed").Sum(p => (decimal?)p.amount) ?? 0;

            // Content breakdown by type
            ViewBag.TotalBestPractices = _context.Best_Practices.Count();
            ViewBag.TotalLessonsLearned = _context.Lesson_Learneds.Count();
            ViewBag.TotalPolicies = _context.Policies.Count();

            // User engagement metrics
            var today = DateTime.Today;
            var weekAgo = today.AddDays(-7);
            var monthAgo = today.AddDays(-30);

            ViewBag.ActiveToday = _context.Activity_Logs.Where(a => a.log_date == today).Select(a => a.user_id).Distinct().Count();
            ViewBag.ActiveThisWeek = _context.Activity_Logs.Where(a => a.log_date >= weekAgo).Select(a => a.user_id).Distinct().Count();
            ViewBag.DownloadsToday = _context.Download_Logs.Count(d => d.download_date == today);
            ViewBag.TotalDownloads = _context.Download_Logs.Count();

            // Calculate growth percentages
            var usersLastMonth = _context.Users.Count(u => u.created_at < monthAgo);
            var usersThisMonth = _context.Users.Count(u => u.created_at >= monthAgo);
            ViewBag.UserGrowthPercent = usersLastMonth > 0 ? Math.Round((double)usersThisMonth / usersLastMonth * 100, 1) : 0;

            var knowledgeLastMonth = _context.Knowledge_Items.Count();
            var knowledgeThisMonth = _context.Knowledge_Items.Count();
            ViewBag.KnowledgeGrowthPercent = 8.3; // Default for demo

            var subsLastMonth = _context.Subscriptions.Count(s => s.start_date < monthAgo && s.status == "Active");
            var subsThisMonth = _context.Subscriptions.Count(s => s.start_date >= monthAgo && s.status == "Active");
            ViewBag.SubscriptionGrowthPercent = subsLastMonth > 0 ? Math.Round((double)subsThisMonth / subsLastMonth * 100, 1) : 0;

            var revenueLastMonth = _context.Payments.Where(p => p.payment_date < monthAgo && p.payment_status == "Completed").Sum(p => (decimal?)p.amount) ?? 0;
            var revenueThisMonth = _context.Payments.Where(p => p.payment_date >= monthAgo && p.payment_status == "Completed").Sum(p => (decimal?)p.amount) ?? 0;
            ViewBag.RevenueGrowthPercent = revenueLastMonth > 0 ? Math.Round((double)(revenueThisMonth / revenueLastMonth * 100), 1) : 0;

            // User growth chart data (last 7 days)
            var last7Days = Enumerable.Range(0, 7).Select(i => today.AddDays(-6 + i)).ToList();
            var userGrowthData = last7Days.Select(date => 
                _context.Users.Count(u => u.created_at == date)
            ).ToList();
            ViewBag.UserGrowthLabels = last7Days.Select(d => d.ToString("ddd")).ToList();
            ViewBag.UserGrowthData = userGrowthData;

            // Recent activity logs (last 10)
            var recentActivities = _context.Activity_Logs
                .Include(a => a.User)
                .OrderByDescending(a => a.log_date)
                .Take(10)
                .Select(a => new {
                    Action = a.action,
                    Description = a.description,
                    UserName = a.User != null ? a.User.full_name : "Unknown User",
                    LogDate = a.log_date,
                    MinutesAgo = (int)(DateTime.Now - a.log_date).TotalMinutes
                })
                .ToList();
            ViewBag.RecentActivities = recentActivities;

            // Recent payments (last 5)
            var recentPayments = _context.Payments
                .Include(p => p.Subscription)
                .OrderByDescending(p => p.payment_date)
                .Take(5)
                .Select(p => new {
                    Amount = p.amount,
                    PaymentDate = p.payment_date,
                    PaymentMethod = p.payment_method,
                    Status = p.payment_status
                })
                .ToList();
            ViewBag.RecentPayments = recentPayments;

            return View();
        }

        // Archived Users (Only Archived Admins)
        public IActionResult ArchivedUsers(string search)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            // Get only inactive/archived admin users
            var query = _context.Users
                .Include(u => u.Roles)
                .Where(u => u.status == "Inactive" && 
                           u.Roles != null && 
                           (u.Roles.role_name == "Admin" || u.Roles.role_name == "Super Admin"));

            // Search filter
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(u => u.full_name!.Contains(search) || 
                                        u.email!.Contains(search));
            }

            var archivedAdmins = query.OrderByDescending(u => u.created_at).ToList();

            ViewBag.SearchQuery = search;
            ViewBag.TotalArchivedAdmins = archivedAdmins.Count;

            return View(archivedAdmins);
        }

        // Add Admin User
        [HttpPost]
        public IActionResult AddAdminUser(string fullName, string email, string password, int roleId)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                // Validate input
                if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                {
                    TempData["Error"] = "All fields are required.";
                    return RedirectToAction("ManageUsers");
                }

                // Validate password strength
                if (password.Length < 12)
                {
                    TempData["Error"] = "Password must be at least 12 characters long.";
                    return RedirectToAction("ManageUsers");
                }
                if (!password.Any(char.IsUpper))
                {
                    TempData["Error"] = "Password must contain at least one uppercase letter.";
                    return RedirectToAction("ManageUsers");
                }
                if (!password.Any(char.IsLower))
                {
                    TempData["Error"] = "Password must contain at least one lowercase letter.";
                    return RedirectToAction("ManageUsers");
                }
                if (!password.Any(char.IsDigit))
                {
                    TempData["Error"] = "Password must contain at least one number.";
                    return RedirectToAction("ManageUsers");
                }
                if (!password.Any(ch => "!@#$%^&*()_+-=[]{};\':\"\\|,.<>/?".Contains(ch)))
                {
                    TempData["Error"] = "Password must contain at least one special character.";
                    return RedirectToAction("ManageUsers");
                }

                // Check if email already exists
                var existingUser = _context.Users.FirstOrDefault(u => u.email == email);
                if (existingUser != null)
                {
                    TempData["Error"] = "A user with this email already exists.";
                    return RedirectToAction("ManageUsers");
                }

                // Verify role is Admin or Super Admin
                var role = _context.Roles.Find(roleId);
                if (role == null || (role.role_name != "Admin" && role.role_name != "Super Admin"))
                {
                    TempData["Error"] = "Invalid role selected. Only Admin or Super Admin roles are allowed.";
                    return RedirectToAction("ManageUsers");
                }

                // Hash password
                var passwordHasher = new PasswordHasher<User>();
                var newUser = new User
                {
                    full_name = fullName,
                    email = email,
                    role_id = roleId,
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
                    action = $"Created new admin user: {fullName}",
                    description = $"Created admin account with email: {email}, role: {role.role_name}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                TempData["Success"] = $"Admin user '{fullName}' created successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating admin user");
                TempData["Error"] = "Error creating admin user. Please try again.";
            }

            return RedirectToAction("ManageUsers");
        }

        // Update User Status (Inactive/Active)
        [HttpPost]
        public IActionResult UpdateUserStatus(int userId, string newStatus)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var user = _context.Users.Include(u => u.Roles).FirstOrDefault(u => u.user_id == userId);
                if (user == null)
                {
                    TempData["Error"] = "User not found.";
                    return RedirectToAction("ManageUsers");
                }

                // Prevent deactivating yourself
                if (userId == _session.UserId)
                {
                    TempData["Error"] = "You cannot change your own status.";
                    return RedirectToAction("ManageUsers");
                }

                var oldStatus = user.status;
                user.status = newStatus;
                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = $"Changed user status: {user.full_name} from {oldStatus} to {newStatus}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                TempData["Success"] = $"User {user.full_name} status updated to {newStatus} successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user status");
                TempData["Error"] = "Error updating user status. Please try again.";
            }

            return RedirectToAction("ManageUsers");
        }

        // Edit User Details
        public IActionResult EditUser(int id)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var user = _context.Users.Include(u => u.Roles).FirstOrDefault(u => u.user_id == id);
            if (user == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction("ManageUsers");
            }

            ViewBag.Roles = _context.Roles.ToList();
            return View(user);
        }

        // Update User Details
        [HttpPost]
        public IActionResult EditUser(User model)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var user = _context.Users.Find(model.user_id);
                if (user == null)
                {
                    TempData["Error"] = "User not found.";
                    return RedirectToAction("ManageUsers");
                }

                user.full_name = model.full_name;
                user.email = model.email;
                user.role_id = model.role_id;
                user.status = model.status;

                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = $"Updated user details: {user.full_name}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                TempData["Success"] = "User details updated successfully!";
                return RedirectToAction("ManageUsers");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user details");
                TempData["Error"] = "Error updating user details. Please try again.";
                ViewBag.Roles = _context.Roles.ToList();
                return View(model);
            }
        }

        // Get User Details (AJAX)
        public JsonResult GetUserDetails(int id)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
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
            if (!_session.IsLogin || _session.Role != "Super Admin")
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
                    description = $"Super Admin updated user: {full_name}",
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
            if (!_session.IsLogin || _session.Role != "Super Admin")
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
                    description = $"Super Admin changed password for user: {user.full_name}",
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

        // Policy Management
        public IActionResult ManagePolicies(string status)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var query = _context.Policies
                .Include(p => p.CreatedBy)
                .Include(p => p.ApprovedBy)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(p => p.status == status);
            }

            var policies = query.OrderByDescending(p => p.policy_id).ToList();
            ViewBag.SelectedStatus = status;

            return View(policies);
        }

        // Create Policy
        public IActionResult CreatePolicy()
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        [HttpPost]
        public IActionResult CreatePolicy(Policy model)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                model.created_by_id = _session.UserId ?? 0;
                model.approved_by_id = _session.UserId ?? 0;
                model.status = "Draft";
                model.version = "1.0";

                _context.Policies.Add(model);
                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = $"Created new policy: {model.title}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                TempData["Success"] = "Policy created successfully!";
                return RedirectToAction("ManagePolicies");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating policy");
                TempData["Error"] = "Error creating policy. Please try again.";
                return View(model);
            }
        }

        // Edit Policy
        public IActionResult EditPolicy(int id)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var policy = _context.Policies.Find(id);
            if (policy == null)
            {
                TempData["Error"] = "Policy not found.";
                return RedirectToAction("ManagePolicies");
            }

            return View(policy);
        }

        [HttpPost]
        public IActionResult EditPolicy(Policy model)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var policy = _context.Policies.Find(model.policy_id);
                if (policy == null)
                {
                    TempData["Error"] = "Policy not found.";
                    return RedirectToAction("ManagePolicies");
                }

                policy.title = model.title;
                policy.content = model.content;
                policy.status = model.status;

                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = $"Updated policy: {policy.title}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                TempData["Success"] = "Policy updated successfully!";
                return RedirectToAction("ManagePolicies");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating policy");
                TempData["Error"] = "Error updating policy. Please try again.";
                return View(model);
            }
        }

        // Approve Policy
        [HttpPost]
        public IActionResult ApprovePolicy(int policyId)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var policy = _context.Policies.Find(policyId);
                if (policy == null)
                {
                    TempData["Error"] = "Policy not found.";
                    return RedirectToAction("ManagePolicies");
                }

                policy.status = "Active";
                policy.approved_by_id = _session.UserId ?? 0;
                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = $"Approved policy: {policy.title}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                TempData["Success"] = $"Policy '{policy.title}' approved successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving policy");
                TempData["Error"] = "Error approving policy. Please try again.";
            }

            return RedirectToAction("ManagePolicies");
        }

        // Archive Policy
        [HttpPost]
        public IActionResult ArchivePolicy(int policyId)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var policy = _context.Policies.Find(policyId);
                if (policy == null)
                {
                    TempData["Error"] = "Policy not found.";
                    return RedirectToAction("ManagePolicies");
                }

                policy.status = "Archived";
                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = $"Archived policy: {policy.title}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                TempData["Success"] = $"Policy '{policy.title}' archived successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error archiving policy");
                TempData["Error"] = "Error archiving policy. Please try again.";
            }

            return RedirectToAction("ManagePolicies");
        }

        // Delete Policy
        [HttpPost]
        public IActionResult DeletePolicy(int policyId)
        {
            if (!_session.IsLogin || _session.Role != "Super Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var policy = _context.Policies.Find(policyId);
                if (policy == null)
                {
                    TempData["Error"] = "Policy not found.";
                    return RedirectToAction("ManagePolicies");
                }

                var policyTitle = policy.title;
                _context.Policies.Remove(policy);
                _context.SaveChanges();

                // Log activity
                var activityLog = new Activity_Log
                {
                    user_id = _session.UserId ?? 0,
                    action = $"Deleted policy: {policyTitle}",
                    log_date = DateTime.Now
                };
                _context.Activity_Logs.Add(activityLog);
                _context.SaveChanges();

                TempData["Success"] = $"Policy '{policyTitle}' deleted successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting policy");
                TempData["Error"] = "Error deleting policy. Please try again.";
            }

            return RedirectToAction("ManagePolicies");
        }
    }
}
