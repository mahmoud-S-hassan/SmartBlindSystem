using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BlindSystem.Domain.Entities.ActionEntity;
using BlindSystem.Domain.Entities.DevicesEntities;
using BlindSystem.Domain.Entities.Enums;
using BlindSystem.Infrastructure.Data.DBContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Smart_Blind_System.API.DTOs.IdentityUser;
using Smart_Blind_System.API.DTOs.MedicalModuleDtos.MedicalProfileDtos;
using Smart_Blind_System.API.DTOs.MedicalProfileDtos;
using Xunit;

namespace SmartBlindSystem.Tests.Integration;

public class ApiIntegrationTests
{
    private const string ValidPassword = "ValidPass1!";

    [Fact]
    public async Task AccountRegistrationAndSignIn_ProtectProfileEndpoint_AndSwaggerDefinesBearer()
    {
        using var factory = await CreateFactoryAsync();
        using var anonymousClient = factory.CreateClient();

        using var unauthorized = await anonymousClient.GetAsync("/api/Account/profile");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        var user = await RegisterAndSignInAsync(factory);
        using var authenticatedClient = user.Client;
        using var profile = await authenticatedClient.GetAsync("/api/Account/profile");
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);

        using var swagger = await anonymousClient.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
        using var document = JsonDocument.Parse(await swagger.Content.ReadAsStringAsync());
        var bearer = document.RootElement
            .GetProperty("components")
            .GetProperty("securitySchemes")
            .GetProperty("Bearer");
        Assert.Equal("apiKey", bearer.GetProperty("type").GetString());
        Assert.Equal("Authorization", bearer.GetProperty("name").GetString());
        Assert.True(document.RootElement.GetProperty("security")[0].TryGetProperty("Bearer", out _));
    }

    [Fact]
    public async Task MedicalProfile_CanBeCreatedUpdatedAndReadWithMedications()
    {
        using var factory = await CreateFactoryAsync();
        var user = await RegisterAndSignInAsync(factory);
        using var client = user.Client;

        using var createProfile = await CreateMedicalProfileAsync(client, "Initial notes");
        Assert.Equal(HttpStatusCode.OK, createProfile.StatusCode);

        using var createMedication = await client.PostAsJsonAsync("/api/Medications/medications", new CreateMedicationDto
        {
            Name = "Daily medication",
            Dosage = "10 mg",
            Schedule = [DateTime.UtcNow.Date.AddHours(8)]
        });
        Assert.Equal(HttpStatusCode.OK, createMedication.StatusCode);

        using var updateProfile = await client.PutAsync(
            "/api/MedicalProfile/update-profile",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["BloodType"] = "2",
                ["Gender"] = "1",
                ["Height"] = "171",
                ["Weight"] = "68",
                ["Notes"] = "Updated notes",
                ["DrPhone"] = "+1-555-0100"
            }));
        Assert.Equal(HttpStatusCode.OK, updateProfile.StatusCode);

        using var readProfile = await client.GetAsync("/api/MedicalProfile/get-profile");
        Assert.Equal(HttpStatusCode.OK, readProfile.StatusCode);
        var profile = await readProfile.Content.ReadFromJsonAsync<MedicalProfileDto>();
        Assert.NotNull(profile);
        Assert.Equal("Updated notes", profile.MedicalNotes);
        Assert.Equal("+1-555-0100", profile.DoctorPhone);
        Assert.Contains(profile.Medications, medication => medication.Name == "Daily medication");
    }

    [Fact]
    public async Task UserCannotReadOrChangeAnotherUsersMedicalData()
    {
        using var factory = await CreateFactoryAsync();
        var userA = await RegisterAndSignInAsync(factory);
        var userB = await RegisterAndSignInAsync(factory);
        using var clientA = userA.Client;
        using var clientB = userB.Client;

        using var createBProfile = await CreateMedicalProfileAsync(clientB, "User B private notes");
        Assert.Equal(HttpStatusCode.OK, createBProfile.StatusCode);
        using var createBMedication = await clientB.PostAsJsonAsync("/api/Medications/medications", new CreateMedicationDto
        {
            Name = "User B medication",
            Dosage = "5 mg",
            Schedule = [DateTime.UtcNow.Date.AddHours(9)]
        });
        Assert.Equal(HttpStatusCode.OK, createBMedication.StatusCode);
        var medication = await createBMedication.Content.ReadFromJsonAsync<MedicationDto>();
        Assert.NotNull(medication);

        using var createAProfile = await CreateMedicalProfileAsync(clientA, "User A private notes");
        Assert.Equal(HttpStatusCode.OK, createAProfile.StatusCode);
        using var aProfileResponse = await clientA.GetAsync("/api/MedicalProfile/get-profile");
        Assert.Equal(HttpStatusCode.OK, aProfileResponse.StatusCode);
        var aProfile = await aProfileResponse.Content.ReadFromJsonAsync<MedicalProfileDto>();
        Assert.NotNull(aProfile);
        Assert.Equal("User A private notes", aProfile.MedicalNotes);
        Assert.DoesNotContain(aProfile.Medications, item => item.Name == "User B medication");

        using var cannotChangeBMedication = await clientA.PutAsJsonAsync(
            $"/api/Medications/medications/{medication.Id}",
            new UpdateMedicationDto { Name = "Changed by user A", Dosage = "99 mg" });
        Assert.Equal(HttpStatusCode.NotFound, cannotChangeBMedication.StatusCode);

        using var updateAProfile = await clientA.PutAsync(
            "/api/MedicalProfile/update-profile",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["BloodType"] = "2",
                ["Gender"] = "1",
                ["Height"] = "171",
                ["Weight"] = "68",
                ["Notes"] = "Updated by user A",
                ["DrPhone"] = "+1-555-0100"
            }));
        Assert.Equal(HttpStatusCode.OK, updateAProfile.StatusCode);

        using var bProfile = await clientB.GetAsync("/api/MedicalProfile/get-profile");
        Assert.Equal(HttpStatusCode.OK, bProfile.StatusCode);
        var savedProfile = await bProfile.Content.ReadFromJsonAsync<MedicalProfileDto>();
        Assert.NotNull(savedProfile);
        Assert.Equal("User B private notes", savedProfile.MedicalNotes);
        Assert.Contains(savedProfile.Medications, item => item.Name == "User B medication");
    }

    [Fact]
    public async Task Sos_RecordsAlertAndPendingOutbox_AndRejectsInvalidRequests()
    {
        using var factory = await CreateFactoryAsync();
        var user = await RegisterAndSignInAsync(factory);
        var otherUser = await RegisterAndSignInAsync(factory);
        using var client = user.Client;
        using var anonymousClient = factory.CreateClient();
        var ownedDeviceId = await SeedDeviceAsync(factory, user.UserId);
        var otherDeviceId = await SeedDeviceAsync(factory, otherUser.UserId);

        using var validResponse = await SendSosAsync(client, ownedDeviceId.ToString());
        Assert.Equal(HttpStatusCode.Accepted, validResponse.StatusCode);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<BlindSystemDbContext>();
            var alert = await dbContext.Alerts.SingleAsync(item => item.UserId == user.UserId);
            Assert.Equal(ownedDeviceId, alert.DeviceId);
            Assert.Equal("Emergency assistance requested.", alert.Description);
            var outbox = await dbContext.AlertNotificationOutbox.SingleAsync(item => item.AlertId == alert.Id);
            Assert.Equal("Pending", outbox.Status);
        }

        using var missingToken = await SendSosAsync(anonymousClient, ownedDeviceId.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, missingToken.StatusCode);

        using var foreignDevice = await SendSosAsync(client, otherDeviceId.ToString());
        Assert.Equal(HttpStatusCode.NotFound, foreignDevice.StatusCode);

        using var malformedGuid = await SendSosAsync(client, "not-a-guid");
        Assert.Equal(HttpStatusCode.BadRequest, malformedGuid.StatusCode);

        using var invalidLatitude = await SendSosAsync(client, ownedDeviceId.ToString(), latitude: "95");
        Assert.Equal(HttpStatusCode.BadRequest, invalidLatitude.StatusCode);

        using var emptyDescription = await SendSosAsync(client, ownedDeviceId.ToString(), description: "");
        Assert.Equal(HttpStatusCode.BadRequest, emptyDescription.StatusCode);
    }

    [Theory]
    [InlineData("short1!")]
    [InlineData("lowercase1!")]
    [InlineData("NoDigit!!")]
    [InlineData("NoSpecial1")]
    [InlineData("PasswordTooLongForPolicy1!")]
    public async Task SignInAndResetPassword_RejectTheSameInvalidPassword(string password)
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        using var signIn = await client.PostAsJsonAsync("/api/Account/signin", new SignInDto
        {
            Email = "test@example.test",
            Password = password
        });
        using var reset = await client.PostAsJsonAsync("/api/Account/reset-password", new ResetPasswordDto
        {
            Email = "test@example.test",
            Token = "test-token",
            NewPassword = password,
            ConfirmPassword = password
        });

        Assert.Equal(HttpStatusCode.BadRequest, signIn.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, reset.StatusCode);
    }

    private static async Task<IntegrationTestApplicationFactory> CreateFactoryAsync()
    {
        var factory = new IntegrationTestApplicationFactory();
        try
        {
            await factory.InitializeDatabaseAsync();
            return factory;
        }
        catch
        {
            factory.Dispose();
            throw;
        }
    }

    private static async Task<(HttpClient Client, Guid UserId)> RegisterAndSignInAsync(
        IntegrationTestApplicationFactory factory)
    {
        var client = factory.CreateClient();
        var email = $"integration-{Guid.NewGuid():N}@example.test";
        using var registration = await client.PostAsJsonAsync("/api/Account/CreateNewAccount", new RegistrationDto
        {
            FullName = "Integration Test User",
            Email = email,
            Password = ValidPassword
        });
        Assert.Equal(HttpStatusCode.OK, registration.StatusCode);

        using var signIn = await client.PostAsJsonAsync("/api/Account/signin", new SignInDto
        {
            Email = email,
            Password = ValidPassword
        });
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);
        var userDto = await signIn.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(userDto);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", userDto.Token);

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BlindSystemDbContext>();
        var user = await dbContext.Users.SingleAsync(item => item.Email == email);
        return (client, user.Id);
    }

    private static Task<HttpResponseMessage> CreateMedicalProfileAsync(HttpClient client, string notes) =>
        client.PostAsync("/api/MedicalProfile/Create_MedicalProfile", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["BloodType"] = "1",
                ["Gender"] = "1",
                ["Height"] = "170",
                ["Weight"] = "70",
                ["MedicalNotes"] = notes,
                ["DoctorPhone"] = "+1-555-0101"
            }));

    private static async Task<Guid> SeedDeviceAsync(IntegrationTestApplicationFactory factory, Guid ownerUserId)
    {
        var deviceId = Guid.NewGuid();
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BlindSystemDbContext>();
        dbContext.Devices.Add(new Device
        {
            Id = deviceId,
            Type = DeviceType.SmartBracelet,
            DeviceName = "Integration test bracelet",
            SerialNumber = deviceId.ToString(),
            BatteryLevel = 100,
            LastSync = DateTime.UtcNow,
            FrimWareVersion = "test",
            OwnerUserId = ownerUserId
        });
        await dbContext.SaveChangesAsync();
        return deviceId;
    }

    private static Task<HttpResponseMessage> SendSosAsync(
        HttpClient client,
        string deviceId,
        string description = "Emergency assistance requested.",
        string latitude = "31.2001",
        string longitude = "29.9187") =>
        client.PostAsync("/api/Alerts/send-sos", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["DeviceId"] = deviceId,
            ["Description"] = description,
            ["Latitude"] = latitude,
            ["Longitude"] = longitude,
            ["AlertType"] = "SOS"
        }));
}
