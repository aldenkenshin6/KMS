using Microsoft.Identity.Client;
using System.ComponentModel.DataAnnotations;

namespace KMS_Project.Models.Data_Binding
{
    public class LoginViewModel
    {
        [Required]
        public string? Email { get; set; }

        [Required]
        public string? Password { get; set; }

        [Required]
        public string? AltchaPayLoad { get; set; }

    }
}
