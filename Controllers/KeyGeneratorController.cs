using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Cryptography;

namespace KMS_Project.Controllers
{
    [Route("dev/[controller]")]
    public class KeyGeneratorController : Controller
    {
        [HttpGet("altcha-key")]
        public IActionResult GenerateAltchaKey()
        {
            var key = new byte[64];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(key);
            }

            var base64Key = Convert.ToBase64String(key);
            return Content(base64Key);
        }
    }
}