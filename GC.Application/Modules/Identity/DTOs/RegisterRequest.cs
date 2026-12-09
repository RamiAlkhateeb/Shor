using System.ComponentModel.DataAnnotations;

namespace GlobalConnect.Application.Modules.Identity.DTOs
{
    public class RegisterRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [MinLength(6)]
        public string Password { get; set; }

        // Patients are the default. Only this explicit value creates a provider account.
        public bool IsProvider { get; set; }

        [Required]
        public string Name { get; set; } // e.g., "en", "de"

        
    }
}
