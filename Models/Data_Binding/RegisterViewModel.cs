using System.ComponentModel.DataAnnotations;

namespace KMS_Project.Models.Data_Binding
{
    public class RegisterViewModel
    {
        [Required]

        public string? FirstName { get; set; }

        [Required]
        public string? LastName { get; set; }

        public string? MiddleInitial { get; set; }

        [Required]
        public string? Email { get; set; }

        [Required]
        [Display(Name = "Phone Number (Ex. +639...)")]
        public string? PhoneNumber { get; set; }

        public bool EnableMFA { get; set; }

        [Required]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).{8,}$",
            ErrorMessage = "Password must be at least 8 characters and include uppercase, lowercase, number, and special character.")]
        public string? Password { get; set; }

        [Required]
        public string? ConfirmPassword { get; set; }
    }
}
