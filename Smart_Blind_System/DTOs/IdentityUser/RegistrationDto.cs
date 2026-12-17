using System.ComponentModel.DataAnnotations;

namespace Smart_Blind_System.API.DTOs.IdentityUser
{
    public class RegistrationDto
    {
        [Required]
        public string FullName { get; set; }
        [Required]
        [EmailAddress]
        public string Email { get; set; }



        [Required]
        [PasswordPolicy]
        public string Password { get; set; }



    }
}
