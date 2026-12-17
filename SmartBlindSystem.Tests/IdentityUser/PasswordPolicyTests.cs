using System.ComponentModel.DataAnnotations;
using Smart_Blind_System.API.DTOs.IdentityUser;
using Xunit;

namespace SmartBlindSystem.Tests.IdentityUser;

public class PasswordPolicyTests
{
    [Theory]
    [InlineData("PASSWORD1!", true)]
    [InlineData("short1!", false)]
    [InlineData("password1!", false)]
    [InlineData("PASSWORD!", false)]
    [InlineData("PASSWORD1", false)]
    [InlineData("PASSWORD1!PASSWORD1!X", false)]
    [InlineData("PASS word1!", false)]
    public void PasswordRequests_UseTheSamePolicy(string password, bool expectedValid)
    {
        var requests = new object[]
        {
            new RegistrationDto
            {
                FullName = "Test User",
                Email = "test@example.com",
                Password = password
            },
            new SignInDto
            {
                Email = "test@example.com",
                Password = password
            },
            new ResetPasswordDto
            {
                Email = "test@example.com",
                Token = "123456",
                NewPassword = password,
                ConfirmPassword = password
            },
            new ChangePasswordDto
            {
                CurrentPassword = "OLDPASS1!",
                NewPassword = password,
                ConfirmNewPassword = password
            }
        };

        foreach (var request in requests)
        {
            var results = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(
                request,
                new ValidationContext(request),
                results,
                validateAllProperties: true);

            Assert.Equal(expectedValid, isValid);
        }
    }
}
