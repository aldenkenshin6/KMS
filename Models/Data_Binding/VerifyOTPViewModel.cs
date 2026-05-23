using System.ComponentModel.DataAnnotations;

namespace KMS_Project.Models.Data_Binding
{
    public class VerifyOTPViewModel
    {
        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Verification Code")]
        public string OTPCode { get; set; } = string.Empty;
    }
}
