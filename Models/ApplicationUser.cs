using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace E_Commerers.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        public string? Address { get; set; }
        
        public string? City { get; set; }
        
        public string? State { get; set; }

        [Required]
        [Display(Name = "Pin Code")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Invalid Pin Code")]
        public string PinCode { get; set; } = string.Empty;
    }
}
