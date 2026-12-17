using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SmartBlindSystem.DeviceSimulator;

internal sealed class DeviceSimulatorApiClient(HttpClient httpClient, SimulatorOptions options)
{
  private string? _token;
  private DateTimeOffset _tokenExpiresAt;

  public Guid? AuthenticatedUserId { get; private set; }

  public async Task<ApiResponse> RegisterAsync() {
    var response = await httpClient.PostAsJsonAsync(
      "api/Account/CreateNewAccount",
      new {
        FullName = options.Name,
        Email = RequireEmail(),
        Password = RequirePassword()
      });

    return await ReadAuthenticationResponseAsync(response);
  }

  public async Task<ApiResponse> SignInAsync() {
    var response = await httpClient.PostAsJsonAsync(
      "api/Account/signin",
      new {
        Email = RequireEmail(),
        Password = RequirePassword()
      });

    return await ReadAuthenticationResponseAsync(response);
  }

  public async Task<ApiResponse> SendSosAsync(
    string deviceId,
    string description,
    double latitude,
    double longitude,
    bool includeToken = true) {
    if (includeToken) {
      await EnsureAuthenticatedAsync();
    }

    var response = await SendSosRequestAsync(deviceId, description, latitude, longitude, includeToken);
    if (includeToken && response.StatusCode == HttpStatusCode.Unauthorized) {
      var signInResponse = await SignInAsync();
      if (signInResponse.IsSuccess) {
        response = await SendSosRequestAsync(deviceId, description, latitude, longitude, includeToken: true);
      }
    }

    return response;
  }

  private async Task EnsureAuthenticatedAsync() {
    if (_token is not null && _tokenExpiresAt > DateTimeOffset.UtcNow.AddMinutes(1)) {
      return;
    }

    var response = await SignInAsync();
    if (!response.IsSuccess) {
      throw new ApiRequestException("Sign-in failed", response);
    }
  }

  private async Task<ApiResponse> SendSosRequestAsync(
    string deviceId,
    string description,
    double latitude,
    double longitude,
    bool includeToken) {
    using var request = new HttpRequestMessage(HttpMethod.Post, "api/Alerts/send-sos") {
      Content = new FormUrlEncodedContent(
      [
        new KeyValuePair<string, string>("DeviceId", deviceId),
        new KeyValuePair<string, string>("Description", description),
        new KeyValuePair<string, string>("Latitude", latitude.ToString("R", CultureInfo.InvariantCulture)),
        new KeyValuePair<string, string>("Longitude", longitude.ToString("R", CultureInfo.InvariantCulture)),
        new KeyValuePair<string, string>("AlertType", "SOS")
      ])
    };

    if (includeToken && _token is not null) {
      request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
    }

    using var response = await httpClient.SendAsync(request);
    return new ApiResponse(response.StatusCode, await response.Content.ReadAsStringAsync());
  }

  private async Task<ApiResponse> ReadAuthenticationResponseAsync(HttpResponseMessage response) {
    using (response) {
      var result = new ApiResponse(response.StatusCode, await response.Content.ReadAsStringAsync());
      if (!result.IsSuccess) {
        return result;
      }

      using var json = JsonDocument.Parse(result.Body);
      var token = FindStringProperty(json.RootElement, "token");
      if (string.IsNullOrWhiteSpace(token)) {
        throw new InvalidDataException("The authentication response did not contain a JWT.");
      }

      (_tokenExpiresAt, AuthenticatedUserId) = ReadTokenClaims(token);
      _token = token;
      return result;
    }
  }

  private static (DateTimeOffset ExpiresAt, Guid? UserId) ReadTokenClaims(string token) {
    var segments = token.Split('.');
    if (segments.Length != 3) {
      throw new InvalidDataException("The authentication response contained an invalid JWT.");
    }

    var payload = segments[1].Replace('-', '+').Replace('_', '/');
    payload = payload.PadRight(payload.Length + ((4 - payload.Length % 4) % 4), '=');
    using var json = JsonDocument.Parse(Convert.FromBase64String(payload));

    if (!json.RootElement.TryGetProperty("exp", out var expiration)
        || !expiration.TryGetInt64(out var expirationSeconds)) {
      throw new InvalidDataException("The JWT did not contain an expiration claim.");
    }

    Guid? userId = null;
    foreach (var claimName in new[]
               { "nameid", "sub", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier" }) {
      if (json.RootElement.TryGetProperty(claimName, out var claim)
          && Guid.TryParse(claim.GetString(), out var parsedUserId)) {
        userId = parsedUserId;
        break;
      }
    }

    return (DateTimeOffset.FromUnixTimeSeconds(expirationSeconds), userId);
  }

  private static string? FindStringProperty(JsonElement element, string propertyName) {
    foreach (var property in element.EnumerateObject()) {
      if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase)) {
        return property.Value.GetString();
      }
    }

    return null;
  }

  private string RequireEmail() =>
    !string.IsNullOrWhiteSpace(options.Email)
      ? options.Email
      : throw new InvalidOperationException("Set --email or SMARTBLIND_EMAIL before calling an account endpoint.");

  private string RequirePassword() =>
    !string.IsNullOrWhiteSpace(options.Password)
      ? options.Password
      : throw new InvalidOperationException(
        "Set --password or SMARTBLIND_PASSWORD before calling an account endpoint.");
}

internal sealed record ApiResponse(HttpStatusCode StatusCode, string Body)
{
  public bool IsSuccess => (int)StatusCode is >= 200 and < 300;
}

internal sealed class ApiRequestException : Exception
{
  public ApiRequestException(string operation, ApiResponse response)
    : base($"{operation} returned HTTP {(int)response.StatusCode} {response.StatusCode}.") {
    Operation = operation;
    Response = response;
  }

  public string Operation { get; }
  public ApiResponse Response { get; }
}