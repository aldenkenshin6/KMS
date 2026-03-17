using Ixnas.AltchaNet;
using KMS_Project.Services;
using KMS_Project.Services.Sessions;
using Microsoft.AspNetCore.Mvc;

namespace KMS_Project.Controllers
{
        [Route("api/[controller]")]
        [ApiController]
        public class AltchaController : ControllerBase
        {
            private readonly KmsAltchaService _altcha;

            public AltchaController(KmsAltchaService altcha)
            {
                _altcha = altcha;
            }

            [HttpGet("challenge")]
            public IActionResult GetChallenge()
            {
                var challenge = _altcha.CreateChallenge();
                return Ok(challenge);
            }
        }
    }
