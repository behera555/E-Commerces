using System.ComponentModel.DataAnnotations;

namespace E_Commerers.ViewModels
{
    public class UserProfileViewModel
    {
        [Display(Name = "Full Name")]
        [Required]
        public string FullName { get; set; }

        [EmailAddress]
        [Display(Name = "Email Address")]
        public string Email { get; set; } // Read-only typically

        [Phone]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; }

        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        
        [Display(Name = "Pin Code")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Pin Code must be 6 digits")]
        public string PinCode { get; set; }
    }
}
