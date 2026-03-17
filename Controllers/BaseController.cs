using Microsoft.AspNetCore.Mvc;
using KMS_Project.Services.Sessions;
using KMS_Project.Services;
using Microsoft.AspNetCore.Identity;
using KMS_Project.Models;

namespace KMS_Project.Controllers
{
    public class BaseController : Controller
    {
        protected readonly Session _session;
        protected readonly KMS_Context _context;
        protected readonly ILogger _logger;
        public BaseController(ILogger<BaseController> logger, Session session, KMS_Context context)
        {
            _logger = logger;
            _session = session;
            _context = context;
        }

        protected IActionResult? Check_Session()
        {
            if (_session.IsLogin)
            {
                if (_session.Role == "Admin")
                {
                    return RedirectToAction("Index", "Home");
                }
                else if (_session.Role == "Student")
                {
                    return RedirectToAction("Index", "Student");
                }
                else if (_session.Role == "Content Manager")
                {
                    return RedirectToAction("Index", "ContentManager");               
                }
            }
            return null;
        }
        
    }
}
