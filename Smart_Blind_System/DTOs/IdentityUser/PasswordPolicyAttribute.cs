using System.ComponentModel.DataAnnotations;

namespace Smart_Blind_System.API.DTOs.IdentityUser
{
    public static class PasswordPolicy
    {
        public const int MinimumLength = 8;
        public const string Pattern = @"\A(?=.{8,20}\z)(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]+\z";
        public const string ErrorMessage =
            "Password must be between 8 and 20 characters and contain at least one uppercase letter, one number, and one special character (@$!%*?&).";
    }

    public sealed class PasswordPolicyAttribute : RegularExpressionAttribute
    {
        public PasswordPolicyAttribute() : base(PasswordPolicy.Pattern)
        {
            ErrorMessage = PasswordPolicy.ErrorMessage;
        }
    }
}
