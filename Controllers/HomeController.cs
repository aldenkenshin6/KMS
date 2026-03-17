using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using KMS_Project.Models;
using KMS_Project.Services.Sessions;
using KMS_Project.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KMS_Project.Controllers
{
    public class HomeController : BaseController
    {

        public HomeController(ILogger<BaseController> logger, Session session, KMS_Context context)
            : base (logger, session, context)
        {

        }

        public IActionResult Index()
        {
            var redirect = Check_Session();
            if (redirect != null)
            {
                return redirect;
            }
            return View();
        }

        public IActionResult Contact()
        {
            var redirect = Check_Session();
            if (redirect != null)
            {
                return redirect;
            }
            return View();
        }

        public IActionResult About()
        {
            var redirect = Check_Session();
            if (redirect != null)
            {
                return redirect;
            }
            return View();
        }

        public IActionResult Browse_Knowledge(string? category, string? search)
        {
            var redirect = Check_Session();
            if (redirect != null){
                return redirect;
            }
            var query = _context.Knowledge_Items
                .Include(k => k.Category)
                .Include(k => k.Users)
                .Where(k => k.status == "Active")
                .AsQueryable();

            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(k => k.Category != null && k.Category.category_name == category);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(k => k.title!.Contains(search) || k.description!.Contains(search));
            }

            var knowledgeItems = query.OrderByDescending(k => k.created_at).ToList();
            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.SelectedCategory = category;
            ViewBag.SearchQuery = search;

            return View(knowledgeItems);
        }

        public IActionResult ViewDetails(int id)
        {
            var redirect = Check_Session();
            if (redirect != null){
                return redirect;
            }
            var knowledgeItem = _context.Knowledge_Items
                .Include(k => k.Category)
                .Include(k => k.Users)
                .FirstOrDefault(k => k.knowledge_id == id);

            if (knowledgeItem == null)
            {
                return NotFound();
            }

            ViewBag.IsLoggedIn = _session.IsLogin;
            return View(knowledgeItem);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
