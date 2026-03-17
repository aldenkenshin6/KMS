using KMS_Project.Services;
using KMS_Project.Services.Sessions;
using KMS_Project.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;

namespace KMS_Project.Controllers
{
    public class StudentController : BaseController
    {
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;

        public StudentController(ILogger<StudentController> logger, Session session, KMS_Context context, IConfiguration configuration, IHttpClientFactory httpClientFactory)
            : base (logger, session, context)
        {
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
        }

        public IActionResult Index()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }

            var userId = _session.UserId;

            // Create dashboard view model
            var viewModel = new Models.Data_Binding.StudentDashboardViewModel
            {
                // Get statistics counts
                BookmarkCount = _context.Bookmarks.Count(b => b.user_id == userId),
                DownloadCount = _context.Download_Logs.Count(d => d.user_id == userId),
                ActivityCount = _context.Activity_Logs.Count(a => a.user_id == userId),

                // Get recent knowledge items (3 most recent, excluding deleted and archived)
                RecentKnowledgeItems = _context.Knowledge_Items
                    .Include(k => k.Category)
                    .Where(k => k.user_id == userId && k.status != "Delete" && k.status != "Archived")
                    .OrderByDescending(k => k.created_at)
                    .Take(3)
                    .ToList(),

                // Get recent activities (4 most recent)
                RecentActivities = _context.Activity_Logs
                    .Where(a => a.user_id == userId)
                    .OrderByDescending(a => a.log_date)
                    .Take(4)
                    .ToList(),

                // Get best practices (3 most recent active)
                BestPractices = _context.Best_Practices
                    .Include(b => b.CreatedBy)
                    .Where(b => b.status == "Active")
                    .OrderByDescending(b => b.practice_id)
                    .Take(3)
                    .ToList(),

                // Get lessons learned (3 most recent)
                LessonsLearned = _context.Lesson_Learneds
                    .Include(l => l.CreatedBy)
                    .OrderByDescending(l => l.created_at)
                    .Take(3)
                    .ToList()
            };

            return View(viewModel);
        }

        // READ - List all resources (only user's own items, excluding deleted and archived)
        public IActionResult Course()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }
            var userId = _session.UserId;
            
            var knowledgeItems = _context.Knowledge_Items
                .Include(k => k.Category)
                .Include(k => k.Users)
                .Where(k => k.user_id == userId && k.status != "Delete" && k.status != "Archived")
                .OrderByDescending(k => k.created_at)
                .ToList();
            
            return View(knowledgeItems);
        }

        // READ - View single resource details (only user's own items, excluding deleted and archived)
        public IActionResult Details(int id)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }
            var userId = _session.UserId;
            
            var knowledgeItem = _context.Knowledge_Items
                .Include(k => k.Category)
                .Include(k => k.Users)
                .FirstOrDefault(k => k.knowledge_id == id && k.user_id == userId && k.status != "Delete" && k.status != "Archived");
            
            if (knowledgeItem == null)
            {
                return NotFound();
            }
            
            return View(knowledgeItem);
        }

        // CREATE - Show create form
        public IActionResult Create()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }
            ViewBag.Categories = _context.Categories.ToList();
            return View();
        }

        // CREATE - Handle form submission
        [HttpPost]
        public async Task<IActionResult> Create(string title, string description, int category_id, string content_type, IFormFile? file)
        {
            // Handle file upload
            string? filePath = null;
            if (file != null && file.Length > 0)
            {
                // Validate file type (only PDF, images, and videos)
                var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".svg", ".webp", ".mp4", ".avi", ".mov", ".wmv", ".flv", ".mkv", ".webm", ".mpeg", ".mpg" };
                var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
                
                if (!allowedExtensions.Contains(fileExtension))
                {
                    TempData["Error"] = "Invalid file type. Please upload only PDF, Image (JPG, PNG, GIF, etc.), or Video (MP4, AVI, etc.) files.";
                    ViewBag.Categories = await _context.Categories.ToListAsync();
                    return View();
                }

                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                Directory.CreateDirectory(uploadsFolder); // Ensure folder exists
                
                var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                filePath = "/uploads/" + uniqueFileName;
                var fullPath = Path.Combine(uploadsFolder, uniqueFileName);
                
                using (var fileStream = new FileStream(fullPath, FileMode.Create))
                {
                    file.CopyTo(fileStream);
                }
            }

            var knowledgeItem = new Knowledge_Item
            {
                user_id = _session.UserId ?? 0,
                title = title,
                description = description,
                category_id = category_id,
                content_type = content_type,
                status = "Draft",
                file_path = filePath,
                created_at = DateTime.Now
            };

            await _context.Knowledge_Items.AddAsync(knowledgeItem);
            await _context.SaveChangesAsync();

            return RedirectToAction("Course");
        }

        // UPDATE - Show edit form (only user's own items, excluding deleted)
        public IActionResult Edit(int id)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }
            var userId = _session.UserId;
            
            var knowledgeItem = _context.Knowledge_Items
                .Include(k => k.Category)
                .FirstOrDefault(k => k.knowledge_id == id && k.user_id == userId && k.status != "Delete" && k.status != "Archived");
            
            if (knowledgeItem == null)
            {
                return NotFound();
            }

            ViewBag.Categories = _context.Categories.ToList();
            return View(knowledgeItem);
        }

        // UPDATE - Handle form submission (only user's own items, excluding deleted)
        [HttpPost]
        public async Task<IActionResult> Edit(int id, string title, string description, int category_id, string content_type, string file_path)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }
            var userId = _session.UserId;
            var knowledgeItem = _context.Knowledge_Items
                .FirstOrDefault(k => k.knowledge_id == id && k.user_id == userId && k.status != "Delete" && k.status != "Archived");
            
            if (knowledgeItem == null)
            {
                return NotFound();
            }

            knowledgeItem.title = title;
            knowledgeItem.description = description;
            knowledgeItem.category_id = category_id;
            knowledgeItem.content_type = content_type;
            knowledgeItem.status = "Draft";
            knowledgeItem.file_path = file_path;

            await _context.SaveChangesAsync();

            return RedirectToAction("Course");
        }

        // ARCHIVE - Archive knowledge item by updating status to "Archived"
        [HttpPost]
        public IActionResult Delete(int id)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }

            var userId = _session.UserId;
            var knowledgeItem = _context.Knowledge_Items
                .FirstOrDefault(k => k.knowledge_id == id && k.user_id == userId && k.status != "Archived");
            
            if (knowledgeItem == null)
            {
                return NotFound();
            }

            // Archive - update status to "Archived" instead of removing from database
            knowledgeItem.status = "Archived";
            _context.SaveChanges();

            return RedirectToAction("Course");
        }

        // BROWSE KNOWLEDGE - Display all active knowledge items with search/filter
        public IActionResult Browse_Knowledge()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }
            
            var userId = _session.UserId;

            // Check subscription status and download count
            var hasActiveSubscription = _context.Subscriptions
                .Any(s => s.user_id == userId && s.status == "Active" && s.end_date >= DateTime.Now);
            
            var downloadCount = _context.Download_Logs.Count(d => d.user_id == userId);

            // Fetch all active knowledge items with related data
            var knowledgeItems = _context.Knowledge_Items
                .Include(k => k.Category)
                .Include(k => k.Users)
                .Where(k => k.status == "Active")
                .OrderByDescending(k => k.created_at)
                .ToList();

            // Fetch all active best practices
            var bestPractices = _context.Best_Practices
                .Include(bp => bp.CreatedBy)
                .Include(bp => bp.Bookmark)
                .Where(bp => bp.status == "Active")
                .OrderByDescending(bp => bp.practice_id)
                .ToList();

            // Fetch all active lessons learned
            var lessonsLearned = _context.Lesson_Learneds
                .Include(ll => ll.CreatedBy)
                .Include(ll => ll.Bookmark)
                .Where(ll => ll.status == "Active")
                .OrderByDescending(ll => ll.created_at)
                .ToList();

            // Create view model
            var viewModel = new Models.Data_Binding.BrowseKnowledgeViewModel
            {
                KnowledgeItems = knowledgeItems,
                BestPractices = bestPractices,
                LessonsLearned = lessonsLearned,
                HasActiveSubscription = hasActiveSubscription,
                DownloadCount = downloadCount
            };

            // Load categories and bookmarks for filter dropdown
            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.Bookmarks = _context.Bookmarks.ToList();

            return View(viewModel);
        }

        // VIEW DETAILS - View-only details page for browsing (no edit/delete)
        public IActionResult ViewDetails(int id)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }
            var knowledgeItem = _context.Knowledge_Items
                .Include(k => k.Category)
                .Include(k => k.Users)
                .FirstOrDefault(k => k.knowledge_id == id);
            
            if (knowledgeItem == null)
            {
                return NotFound();
            }

            // Check subscription status and download count
            var userId = _session.UserId;
            var hasActiveSubscription = _context.Subscriptions
                .Any(s => s.user_id == userId && s.status == "Active" && s.end_date >= DateTime.Now);
            
            var downloadCount = _context.Download_Logs.Count(d => d.user_id == userId);

            ViewBag.HasActiveSubscription = hasActiveSubscription;
            ViewBag.DownloadCount = downloadCount;
            ViewBag.CanDownload = hasActiveSubscription || downloadCount < 3;
            
            return View(knowledgeItem);
        }

        // BOOKMARKS - Display user's bookmarked knowledge items
        public IActionResult Bookmarks()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }

            var userId = _session.UserId;

            // Get all bookmarks with knowledge item details
            var bookmarks = _context.Bookmarks
                .Include(b => b.Knowledge_Item!)
                    .ThenInclude(k => k.Category)
                .Include(b => b.Knowledge_Item!)
                    .ThenInclude(k => k.Users)
                .Where(b => b.user_id == userId)
                .OrderByDescending(b => b.bookmark_id)
                .ToList();

            // Check subscription status
            var hasActiveSubscription = _context.Subscriptions
                .Any(s => s.user_id == userId && s.status == "Active" && s.end_date >= DateTime.Now);

            ViewBag.HasActiveSubscription = hasActiveSubscription;

            return View(bookmarks);
        }

        // DOWNLOADS - Display user's download history
        public IActionResult Downloads()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }

            var userId = _session.UserId;

            // Get all download logs with knowledge item details
            var downloads = _context.Download_Logs
                .Include(d => d.Knowledge_Item!)
                    .ThenInclude(k => k.Category)
                .Include(d => d.Knowledge_Item!)
                    .ThenInclude(k => k.Users)
                .Where(d => d.user_id == userId)
                .OrderByDescending(d => d.download_date)
                .ToList();

            // Check subscription status
            var hasActiveSubscription = _context.Subscriptions
                .Any(s => s.user_id == userId && s.status == "Active" && s.end_date >= DateTime.Now);

            var downloadCount = downloads.Count;
            ViewBag.HasActiveSubscription = hasActiveSubscription;
            ViewBag.DownloadCount = downloadCount;

            return View(downloads);
        }

        // ADD BOOKMARK - Add a knowledge item to bookmarks via AJAX
        [HttpPost]
        public async Task<IActionResult> AddBookmark(int knowledge_id)
        {
            if (!_session.IsLogin)
            {
                return Json(new { success = false, message = "Not authenticated" });
            }

            try
            {
                var userId = _session.UserId ?? 0;

                // Check if already bookmarked
                var existingBookmark = await _context.Bookmarks
                    .FirstOrDefaultAsync(b => b.user_id == userId && b.knowledge_id == knowledge_id);

                if (existingBookmark != null)
                {
                    return Json(new { success = false, message = "Already bookmarked" });
                }

                // Check current bookmark count
                var bookmarkCount = await _context.Bookmarks.CountAsync(b => b.user_id == userId);

                // Check if user has active subscription
                var hasActiveSubscription = await _context.Subscriptions
                    .AnyAsync(s => s.user_id == userId && s.status == "Active" && s.end_date >= DateTime.Now);

                // Free users limited to 5 bookmarks
                if (!hasActiveSubscription && bookmarkCount >= 5)
                {
                    return Json(new { success = false, message = "Bookmark limit reached. Subscribe to add more bookmarks.", requiresSubscription = true });
                }

                // Check if knowledge item exists
                var knowledgeExists = await _context.Knowledge_Items
                    .AnyAsync(k => k.knowledge_id == knowledge_id);

                if (!knowledgeExists)
                {
                    return Json(new { success = false, message = "Knowledge item not found" });
                }

                // Add bookmark
                var bookmark = new Bookmark
                {
                    user_id = userId,
                    knowledge_id = knowledge_id
                };

                _context.Bookmarks.Add(bookmark);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Bookmark added successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"AddBookmark Error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred" });
            }
        }

        // REMOVE BOOKMARK - Remove a bookmark via AJAX
        [HttpPost]
        public async Task<IActionResult> RemoveBookmark(int id)
        {
            if (!_session.IsLogin)
            {
                return Json(new { success = false, message = "Not authenticated" });
            }

            try
            {
                var userId = _session.UserId;
                var bookmark = await _context.Bookmarks
                    .FirstOrDefaultAsync(b => b.bookmark_id == id && b.user_id == userId);

                if (bookmark == null)
                {
                    return Json(new { success = false, message = "Bookmark not found" });
                }

                // Check if bookmark is being used by Best Practices
                var bestPracticesCount = await _context.Best_Practices
                    .CountAsync(bp => bp.bookmark_id == id);

                if (bestPracticesCount > 0)
                {
                    return Json(new 
                    { 
                        success = false, 
                        message = $"Cannot remove bookmark. It is currently being used by {bestPracticesCount} Best Practice(s)." 
                    });
                }

                // Check if bookmark is being used by Lessons Learned
                var lessonsLearnedCount = await _context.Lesson_Learneds
                    .CountAsync(ll => ll.bookmark_id == id);

                if (lessonsLearnedCount > 0)
                {
                    return Json(new 
                    { 
                        success = false, 
                        message = $"Cannot remove bookmark. It is currently being used by {lessonsLearnedCount} Lesson(s) Learned." 
                    });
                }

                _context.Bookmarks.Remove(bookmark);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Bookmark removed successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"RemoveBookmark Error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred" });
            }
        }

        // DOWNLOAD - Download resource file with subscription check
        [HttpPost]
        public IActionResult Download(int id)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }

            var userId = _session.UserId ?? 0;

            // Check if user has active subscription
            var hasActiveSubscription = _context.Subscriptions
                .Any(s => s.user_id == userId && s.status == "Active" && s.end_date >= DateTime.Now);

            // Check download count for non-subscribed users
            if (!hasActiveSubscription)
            {
                var downloadCount = _context.Download_Logs.Count(d => d.user_id == userId);
                if (downloadCount >= 3)
                {
                    TempData["DownloadError"] = "Download limit reached! You have used all 3 free downloads. Please subscribe for unlimited downloads.";
                    return RedirectToAction("ViewDetails", new { id = id });
                }
            }

            // Get the knowledge item
            var knowledgeItem = _context.Knowledge_Items.FirstOrDefault(k => k.knowledge_id == id);
            if (knowledgeItem == null || string.IsNullOrEmpty(knowledgeItem.file_path))
            {
                TempData["DownloadError"] = "File not found.";
                return RedirectToAction("ViewDetails", new { id = id });
            }

            // Get the physical file path
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", knowledgeItem.file_path.TrimStart('/'));
            
            if (!System.IO.File.Exists(filePath))
            {
                TempData["DownloadError"] = "File not found on server.";
                return RedirectToAction("ViewDetails", new { id = id });
            }

            // Log the download
            var downloadLog = new Download_Log
            {
                user_id = userId,
                knowledge_id = id,
                download_date = DateTime.Now
            };
            _context.Download_Logs.Add(downloadLog);
            _context.SaveChanges();

            // Return the file
            var fileBytes = System.IO.File.ReadAllBytes(filePath);
            var fileName = Path.GetFileName(knowledgeItem.file_path);
            return File(fileBytes, "application/octet-stream", fileName);
        }

        // VIEW ATTACHMENT - Preview/view attachment without downloading
        public IActionResult ViewAttachment(int id)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }

            // Get the knowledge item
            var knowledgeItem = _context.Knowledge_Items.FirstOrDefault(k => k.knowledge_id == id);
            if (knowledgeItem == null || string.IsNullOrEmpty(knowledgeItem.file_path))
            {
                return NotFound();
            }

            // Get the physical file path
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", knowledgeItem.file_path.TrimStart('/'));
            
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound();
            }

            // Determine content type based on file extension
            var extension = Path.GetExtension(knowledgeItem.file_path).ToLower();
            var contentType = extension switch
            {
                ".pdf" => "application/pdf",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".txt" => "text/plain",
                ".doc" or ".docx" => "application/msword",
                ".xls" or ".xlsx" => "application/vnd.ms-excel",
                ".ppt" or ".pptx" => "application/vnd.ms-powerpoint",
                _ => "application/octet-stream"
            };

            // Return the file for viewing (inline display)
            var fileBytes = System.IO.File.ReadAllBytes(filePath);
            return File(fileBytes, contentType);
        }

        // SUBSCRIPTIONS - Display subscription plans
        public IActionResult Subscriptions()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }

            var userId = _session.UserId ?? 0;

            // Get current subscription if any
            var currentSubscription = _context.Subscriptions
                .Include(s => s.Subscription_Plan)
                .Include(s => s.User)
                .FirstOrDefault(s => s.user_id == userId && s.status == "Active" && s.end_date >= DateTime.Now);

            // Get all available subscription plans
            var subscriptionPlans = _context.Subscription_Plans.ToList();

            // Get download count
            var downloadCount = _context.Download_Logs.Count(d => d.user_id == userId);

            ViewBag.CurrentSubscription = currentSubscription;
            ViewBag.DownloadCount = downloadCount;
            ViewBag.HasActiveSubscription = currentSubscription != null;

            return View(subscriptionPlans);
        }

        [HttpPost]
        public async Task<IActionResult> SubscribeToPlan([FromBody] SubscriptionRequest request)
        {
            try
            {
                // Check if user is logged in
                if (_session.IsLogin == false)
                {
                    return Json(new { success = false, message = "Please login to subscribe" });
                }

                var userId = _session.UserId ?? 0;

                // Validate plan exists
                var plan = await _context.Subscription_Plans.FindAsync(request.PlanId);
                if (plan == null)
                {
                    return Json(new { success = false, message = "Invalid subscription plan" });
                }

                // Check if user already has an active subscription
                var existingSubscription = await _context.Subscriptions
                    .FirstOrDefaultAsync(s => s.user_id == userId && s.status == "Active" && s.end_date >= DateTime.Now);

                if (existingSubscription != null)
                {
                    return Json(new { success = false, message = "You already have an active subscription" });
                }

                // Calculate subscription dates
                var startDate = DateTime.Now.Date;
                var endDate = CalculateEndDate(startDate, request.Duration);

                // Create PayMongo checkout session
                var user = await _context.Users.FindAsync(userId);
                var checkoutSession = await CreatePayMongoCheckout(
                    request.Amount, 
                    request.PlanName, 
                    userId, 
                    request.PlanId,
                    user?.email ?? "student@example.com"
                );

                if (checkoutSession?.data?.attributes?.checkout_url == null)
                {
                    return Json(new { success = false, message = "Failed to create payment session. Please try again." });
                }

                // Store pending subscription info temporarily (will be activated after payment)
                // We'll create it as "Pending" and update to "Active" via webhook
                var pendingSubscription = new Subscription
                {
                    user_id = userId,
                    plan_id = request.PlanId,
                    start_date = startDate,
                    end_date = endDate,
                    status = "Pending"  // Will be updated to "Active" after payment confirmation
                };

                _context.Subscriptions.Add(pendingSubscription);
                await _context.SaveChangesAsync();

                // Create pending payment record
                var payment = new Payment
                {
                    subscription_id = pendingSubscription.subscription_id,
                    amount = request.Amount,
                    payment_method = "PayMongo",
                    payment_date = DateTime.Now,
                    payment_status = "Pending"  // Will be updated via webhook
                };

                _context.Payments.Add(payment);
                await _context.SaveChangesAsync();

                // Return PayMongo checkout URL
                return Json(new
                {
                    success = true,
                    message = "Redirecting to payment gateway...",
                    checkoutUrl = checkoutSession.data.attributes.checkout_url,
                    sessionId = checkoutSession.data.id,
                    subscriptionId = pendingSubscription.subscription_id
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"SubscribeToPlan Error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred: " + ex.Message });
            }
        }

        private DateTime CalculateEndDate(DateTime startDate, string duration)
        {
            // Parse duration and calculate end date
            if (duration.Contains("month", StringComparison.OrdinalIgnoreCase))
            {
                var months = int.Parse(System.Text.RegularExpressions.Regex.Match(duration, @"\d+").Value);
                return startDate.AddMonths(months);
            }
            else if (duration.Contains("year", StringComparison.OrdinalIgnoreCase))
            {
                var years = int.Parse(System.Text.RegularExpressions.Regex.Match(duration, @"\d+").Value);
                return startDate.AddYears(years);
            }
            else if (duration.Contains("day", StringComparison.OrdinalIgnoreCase))
            {
                var days = int.Parse(System.Text.RegularExpressions.Regex.Match(duration, @"\d+").Value);
                return startDate.AddDays(days);
            }

            // Default to 1 month if duration format is not recognized
            return startDate.AddMonths(1);
        }

        private async Task<PayMongoCheckoutResponse?> CreatePayMongoCheckout(decimal amount, string planName, int userId, int planId, string email)
        {
            try
            {
                var secretKey = _configuration["PayMongo:SecretKey"];
                var baseUrl = "https://api.paymongo.com/v1";

                // Create HTTP client
                var httpClient = _httpClientFactory.CreateClient();

                // Encode secret key for Basic Auth
                var authToken = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{secretKey}:"));
                httpClient.DefaultRequestHeaders.Authorization = 
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", authToken);

                // Create success and cancel URLs
                var successUrl = $"{Request.Scheme}://{Request.Host}/Student/PaymentSuccess?userId={userId}&planId={planId}";
                var cancelUrl = $"{Request.Scheme}://{Request.Host}/Student/Subscriptions?cancelled=true";

                // Create checkout session payload
                var payload = new
                {
                    data = new
                    {
                        attributes = new
                        {
                            line_items = new[]
                            {
                                new
                                {
                                    name = $"SharpenKnow - {planName}",
                                    amount = (int)(amount * 100), // Convert to centavos
                                    currency = "PHP",
                                    quantity = 1,
                                    description = $"Subscription to {planName}"
                                }
                            },
                            payment_method_types = new[] { "card", "gcash", "paymaya", "grab_pay" },
                            success_url = successUrl,
                            cancel_url = cancelUrl,
                            description = $"SharpenKnow Subscription - {planName}",
                            statement_descriptor = "SharpenKnow Sub",
                            metadata = new
                            {
                                user_id = userId.ToString(),
                                plan_id = planId.ToString(),
                                plan_name = planName
                            }
                        }
                    }
                };

                var jsonPayload = JsonSerializer.Serialize(payload);
                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                _logger.LogInformation($"Creating PayMongo checkout for user {userId}, amount: {amount}");

                var response = await httpClient.PostAsync($"{baseUrl}/checkout_sessions", content);
                var responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var checkoutData = JsonSerializer.Deserialize<PayMongoCheckoutResponse>(responseContent, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    _logger.LogInformation($"PayMongo checkout created successfully: {checkoutData?.data?.id}");
                    return checkoutData;
                }
                else
                {
                    _logger.LogError($"PayMongo API Error: {response.StatusCode} - {responseContent}");
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"CreatePayMongoCheckout Error: {ex.Message}");
                return null;
            }
        }

        public async Task<IActionResult> PaymentSuccess(int userId, int planId)
        {
            try
            {
                // Find the pending subscription
                var subscription = await _context.Subscriptions
                    .Include(s => s.Subscription_Plan)
                    .FirstOrDefaultAsync(s => s.user_id == userId && s.plan_id == planId && s.status == "Pending");

                if (subscription != null)
                {
                    // Activate the subscription
                    subscription.status = "Active";
                    await _context.SaveChangesAsync();

                    // Update payment status
                    var payment = await _context.Payments
                        .FirstOrDefaultAsync(p => p.subscription_id == subscription.subscription_id);

                    if (payment != null)
                    {
                        payment.payment_status = "Completed";
                        payment.payment_date = DateTime.Now;
                        await _context.SaveChangesAsync();
                    }

                    ViewBag.Success = true;
                    ViewBag.PlanName = subscription.Subscription_Plan?.plan_name;
                    ViewBag.EndDate = subscription.end_date.ToString("MMMM dd, yyyy");
                }
                else
                {
                    ViewBag.Success = false;
                    ViewBag.Message = "Subscription not found or already active.";
                }

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError($"PaymentSuccess Error: {ex.Message}");
                ViewBag.Success = false;
                ViewBag.Message = "An error occurred processing your subscription.";
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> PayMongoWebhook()
        {
            try
            {
                using var reader = new StreamReader(Request.Body);
                var webhookBody = await reader.ReadToEndAsync();

                _logger.LogInformation($"PayMongo Webhook Received: {webhookBody}");

                // Parse webhook data
                var webhookData = JsonSerializer.Deserialize<PayMongoWebhookData>(webhookBody, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (webhookData?.data?.attributes?.type == "checkout_session.payment.paid")
                {
                    // Extract metadata
                    var metadata = webhookData.data.attributes.data?.attributes?.metadata;
                    if (metadata != null)
                    {
                        var userId = int.Parse(metadata.user_id ?? "0");
                        var planId = int.Parse(metadata.plan_id ?? "0");

                        // Find and activate subscription
                        var subscription = await _context.Subscriptions
                            .FirstOrDefaultAsync(s => s.user_id == userId && s.plan_id == planId && s.status == "Pending" && s.start_date <= DateTime.Now);

                        if (subscription != null)
                        {
                            subscription.status = "Active";
                            await _context.SaveChangesAsync();

                            // Update payment
                            var payment = await _context.Payments
                                .FirstOrDefaultAsync(p => p.subscription_id == subscription.subscription_id);

                            if (payment != null)
                            {
                                payment.payment_status = "Completed";
                                payment.payment_date = DateTime.Now;
                                await _context.SaveChangesAsync();
                            }

                            _logger.LogInformation($"Subscription activated for user {userId} via webhook");
                        }
                    }
                }

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError($"PayMongoWebhook Error: {ex.Message}");
                return StatusCode(500);
            }
        }

        // Lessons Learned Actions
        public IActionResult Lessons_Learned()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }

            var userId = _session.UserId;

            // Get all lessons learned by the current user
            var lessonsLearned = _context.Lesson_Learneds
                .Include(l => l.CreatedBy)
                .Where(l => l.created_by_id == userId && l.status == "Active")
                .OrderByDescending(l => l.created_at)
                .ToList();

            return View(lessonsLearned);
        }

        [HttpPost]
        public async Task<IActionResult> SaveLesson(Lesson_Learned model)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var userId = _session.UserId ?? 0;

                if (model.lesson_id == 0)
                {
                    // Create new lesson
                    model.created_by_id = userId;
                    model.created_at = model.created_at == default ? DateTime.Now : model.created_at;
                    
                    _context.Lesson_Learneds.Add(model);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Lesson learned added successfully!";
                }
                else
                {
                    // Update existing lesson
                    var existingLesson = await _context.Lesson_Learneds
                        .FirstOrDefaultAsync(l => l.lesson_id == model.lesson_id && l.created_by_id == userId);

                    if (existingLesson != null)
                    {
                        existingLesson.title = model.title;
                        existingLesson.description = model.description;
                        existingLesson.related_project = model.related_project;
                        existingLesson.created_at = model.created_at;

                        await _context.SaveChangesAsync();
                        TempData["Success"] = "Lesson learned updated successfully!";
                    }
                    else
                    {
                        TempData["Error"] = "Lesson not found or you don't have permission to edit it.";
                    }
                }

                return RedirectToAction("Lessons_Learned");
            }
            catch (Exception ex)
            {
                _logger.LogError($"SaveLesson Error: {ex.Message}");
                TempData["Error"] = "An error occurred while saving the lesson.";
                return RedirectToAction("Lessons_Learned");
            }
        }

        public async Task<IActionResult> DeleteLesson(int id)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var userId = _session.UserId;
                var lesson = await _context.Lesson_Learneds
                    .FirstOrDefaultAsync(l => l.lesson_id == id && l.created_by_id == userId);

                if (lesson != null)
                {
                    _context.Lesson_Learneds.Remove(lesson);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Lesson learned deleted successfully!";
                }
                else
                {
                    TempData["Error"] = "Lesson not found or you don't have permission to delete it.";
                }

                return RedirectToAction("Lessons_Learned");
            }
            catch (Exception ex)
            {
                _logger.LogError($"DeleteLesson Error: {ex.Message}");
                TempData["Error"] = "An error occurred while deleting the lesson.";
                return RedirectToAction("Lessons_Learned");
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetLesson(int id)
        {
            if (!_session.IsLogin)
            {
                return Json(new { success = false, message = "Not authenticated" });
            }

            try
            {
                var userId = _session.UserId;
                var lesson = await _context.Lesson_Learneds
                    .Include(l => l.CreatedBy)
                    .FirstOrDefaultAsync(l => l.lesson_id == id && l.created_by_id == userId);

                if (lesson != null)
                {
                    return Json(new
                    {
                        success = true,
                        data = new
                        {
                            lesson_id = lesson.lesson_id,
                            title = lesson.title,
                            description = lesson.description,
                            related_project = lesson.related_project,
                            created_at = lesson.created_at.ToString("yyyy-MM-dd"),
                            created_by = lesson.CreatedBy?.full_name ?? "Unknown"
                        }
                    });
                }

                return Json(new { success = false, message = "Lesson not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"GetLesson Error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred" });
            }
        }

        // Best Practices Actions
        public IActionResult Best_Practices()
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }

            var userId = _session.UserId;

            // Get all best practices by the current user
            var bestPractices = _context.Best_Practices
                .Include(p => p.CreatedBy)
                .Include(p => p.Bookmark!)
                    .ThenInclude(b => b.Knowledge_Item)
                .Where(p => p.created_by_id == userId)
                .OrderByDescending(p => p.practice_id)
                .ToList();

            // Load bookmarks for dropdown
            ViewBag.Bookmarks = _context.Bookmarks
                .Include(b => b.Knowledge_Item)
                .Where(b => b.user_id == userId)
                .OrderBy(b => b.Knowledge_Item!.title)
                .ToList();

            return View(bestPractices);
        }

        [HttpPost]
        public async Task<IActionResult> SavePractice(Best_Practice model)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var userId = _session.UserId ?? 0;

                // Validate that the bookmark exists and belongs to the user
                if (model.bookmark_id > 0)
                {
                    var bookmarkExists = await _context.Bookmarks
                        .AnyAsync(b => b.bookmark_id == model.bookmark_id && b.user_id == userId);
                    
                    if (!bookmarkExists)
                    {
                        TempData["Error"] = "Invalid bookmark selection. Please select a valid bookmark.";
                        return RedirectToAction("Best_Practices");
                    }
                }

                if (model.practice_id == 0)
                {
                    // Create new practice
                    model.created_by_id = userId;
                    
                    _context.Best_Practices.Add(model);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Best practice added successfully!";
                }
                else
                {
                    // Update existing practice
                    var existingPractice = await _context.Best_Practices
                        .FirstOrDefaultAsync(p => p.practice_id == model.practice_id && p.created_by_id == userId);

                    if (existingPractice != null)
                    {
                        existingPractice.title = model.title;
                        existingPractice.description = model.description;
                        existingPractice.applicability_level = model.applicability_level;
                        existingPractice.status = model.status;
                        existingPractice.bookmark_id = model.bookmark_id;

                        await _context.SaveChangesAsync();
                        TempData["Success"] = "Best practice updated successfully!";
                    }
                    else
                    {
                        TempData["Error"] = "Practice not found or you don't have permission to edit it.";
                    }
                }

                return RedirectToAction("Best_Practices");
            }
            catch (Exception ex)
            {
                _logger.LogError($"SavePractice Error: {ex.Message}");
                TempData["Error"] = "An error occurred while saving the practice.";
                return RedirectToAction("Best_Practices");
            }
        }

        public async Task<IActionResult> DeletePractice(int id)
        {
            if (!_session.IsLogin)
            {
                return RedirectToAction("Index", "Home");
            }
            if (_session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var userId = _session.UserId;
                var practice = await _context.Best_Practices
                    .FirstOrDefaultAsync(p => p.practice_id == id && p.created_by_id == userId);

                if (practice != null)
                {
                    _context.Best_Practices.Remove(practice);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Best practice deleted successfully!";
                }
                else
                {
                    TempData["Error"] = "Practice not found or you don't have permission to delete it.";
                }

                return RedirectToAction("Best_Practices");
            }
            catch (Exception ex)
            {
                _logger.LogError($"DeletePractice Error: {ex.Message}");
                TempData["Error"] = "An error occurred while deleting the practice.";
                return RedirectToAction("Best_Practices");
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetPractice(int id)
        {
            if (!_session.IsLogin)
            {
                return Json(new { success = false, message = "Not authenticated" });
            }

            try
            {
                var userId = _session.UserId;
                var practice = await _context.Best_Practices
                    .Include(p => p.CreatedBy)
                    .Include(p => p.Bookmark!)
                        .ThenInclude(b => b.Knowledge_Item)
                    .FirstOrDefaultAsync(p => p.practice_id == id && p.created_by_id == userId);

                if (practice != null)
                {
                    return Json(new
                    {
                        success = true,
                        data = new
                        {
                            practice_id = practice.practice_id,
                            title = practice.title,
                            description = practice.description,
                            applicability_level = practice.applicability_level,
                            status = practice.status,
                            bookmark_id = practice.bookmark_id,
                            bookmark_title = practice.Bookmark?.Knowledge_Item?.title,
                            created_by = practice.CreatedBy?.full_name ?? "Unknown"
                        }
                    });
                }

                return Json(new { success = false, message = "Practice not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"GetPractice Error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred" });
            }
        }

        // View Policies (Read-only for students)
        public IActionResult ViewPolicies()
        {
            if (!_session.IsLogin || _session.Role != "Student")
            {
                return RedirectToAction("Index", "Home");
            }

            // Get only active policies for students to view
            var policies = _context.Policies
                .Include(p => p.CreatedBy)
                .Include(p => p.ApprovedBy)
                .Where(p => p.status == "Active")
                .OrderByDescending(p => p.policy_id)
                .ToList();

            return View(policies);
        }

        // View Best Practice Details (Browse mode - read-only for any active practice)
        [HttpGet]
        public async Task<IActionResult> ViewPracticeDetails(int id)
        {
            if (!_session.IsLogin || _session.Role != "Student")
            {
                return Json(new { success = false, message = "Not authenticated" });
            }

            try
            {
                var practice = await _context.Best_Practices
                    .Include(p => p.CreatedBy)
                    .Include(p => p.Bookmark)
                    .FirstOrDefaultAsync(p => p.practice_id == id && p.status == "Active");

                if (practice != null)
                {
                    return Json(new
                    {
                        success = true,
                        data = new
                        {
                            practice_id = practice.practice_id,
                            title = practice.title,
                            description = practice.description,
                            applicability_level = practice.applicability_level,
                            status = practice.status,
                            created_by = practice.CreatedBy?.full_name ?? "Unknown",
                            created_by_email = practice.CreatedBy?.email ?? "N/A"
                        }
                    });
                }

                return Json(new { success = false, message = "Practice not found or not available" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"ViewPracticeDetails Error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred" });
            }
        }

        // View Lesson Learned Details (Browse mode - read-only for any active lesson)
        [HttpGet]
        public async Task<IActionResult> ViewLessonDetails(int id)
        {
            if (!_session.IsLogin || _session.Role != "Student")
            {
                return Json(new { success = false, message = "Not authenticated" });
            }

            try
            {
                var lesson = await _context.Lesson_Learneds
                    .Include(l => l.CreatedBy)
                    .Include(l => l.Bookmark)
                    .FirstOrDefaultAsync(l => l.lesson_id == id && l.status == "Active");

                if (lesson != null)
                {
                    return Json(new
                    {
                        success = true,
                        data = new
                        {
                            lesson_id = lesson.lesson_id,
                            title = lesson.title,
                            description = lesson.description,
                            related_project = lesson.related_project,
                            created_at = lesson.created_at.ToString("MMM dd, yyyy"),
                            status = lesson.status,
                            created_by = lesson.CreatedBy?.full_name ?? "Unknown",
                            created_by_email = lesson.CreatedBy?.email ?? "N/A"
                        }
                    });
                }

                return Json(new { success = false, message = "Lesson not found or not available" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"ViewLessonDetails Error: {ex.Message}");
                return Json(new { success = false, message = "An error occurred" });
            }
        }

        // Notification Methods
        [HttpGet]
        public JsonResult GetNotifications()
        {
            if (!_session.IsLogin || _session.Role != "Student")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            var userId = _session.UserId;

            var notifications = _context.Notifications
                .Where(n => n.user_id == userId)
                .OrderByDescending(n => n.created_at)
                .Select(n => new
                {
                    n.notification_id,
                    n.title,
                    n.message,
                    n.type,
                    n.related_item_type,
                    n.related_item_id,
                    n.is_read,
                    created_at = n.created_at.ToString("MMM dd, yyyy HH:mm")
                })
                .Take(20) // Limit to 20 most recent notifications
                .ToList();

            return Json(new { success = true, notifications });
        }

        [HttpGet]
        public JsonResult GetUnreadCount()
        {
            if (!_session.IsLogin || _session.Role != "Student")
            {
                return Json(new { success = false, count = 0 });
            }

            var userId = _session.UserId;

            var count = _context.Notifications
                .Count(n => n.user_id == userId && !n.is_read);

            return Json(new { success = true, count });
        }

        [HttpPost]
        public async Task<JsonResult> MarkNotificationAsRead(int notificationId)
        {
            if (!_session.IsLogin || _session.Role != "Student")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            var userId = _session.UserId;

            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.notification_id == notificationId && n.user_id == userId);

            if (notification == null)
            {
                return Json(new { success = false, message = "Notification not found" });
            }

            notification.is_read = true;
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Notification marked as read" });
        }

        [HttpPost]
        public async Task<JsonResult> MarkAllNotificationsAsRead()
        {
            if (!_session.IsLogin || _session.Role != "Student")
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            var userId = _session.UserId;

            var unreadNotifications = await _context.Notifications
                .Where(n => n.user_id == userId && !n.is_read)
                .ToListAsync();

            foreach (var notification in unreadNotifications)
            {
                notification.is_read = true;
            }

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "All notifications marked as read" });
        }

        public class SubscriptionRequest
        {
            public int PlanId { get; set; }
            public string PlanName { get; set; } = string.Empty;
            public decimal Amount { get; set; }
            public string Duration { get; set; } = string.Empty;
        }

        // PayMongo API Response Models
        public class PayMongoCheckoutResponse
        {
            public PayMongoCheckoutData? data { get; set; }
        }

        public class PayMongoCheckoutData
        {
            public string? id { get; set; }
            public string? type { get; set; }
            public PayMongoCheckoutAttributes? attributes { get; set; }
        }

        public class PayMongoCheckoutAttributes
        {
            public string? checkout_url { get; set; }
            public string? status { get; set; }
            public PayMongoMetadata? metadata { get; set; }
        }

        public class PayMongoWebhookData
        {
            public PayMongoWebhookEventData? data { get; set; }
        }

        public class PayMongoWebhookEventData
        {
            public string? id { get; set; }
            public PayMongoWebhookAttributes? attributes { get; set; }
        }

        public class PayMongoWebhookAttributes
        {
            public string? type { get; set; }
            public PayMongoWebhookDataAttributes? data { get; set; }
        }

        public class PayMongoWebhookDataAttributes
        {
            public string? id { get; set; }
            public PayMongoWebhookInnerAttributes? attributes { get; set; }
        }

        public class PayMongoWebhookInnerAttributes
        {
            public PayMongoMetadata? metadata { get; set; }
        }

        public class PayMongoMetadata
        {
            public string? user_id { get; set; }
            public string? plan_id { get; set; }
            public string? plan_name { get; set; }
        }
    }
}
