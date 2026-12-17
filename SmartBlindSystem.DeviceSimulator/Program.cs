using System.Globalization;
using System.Net;

namespace SmartBlindSystem.DeviceSimulator;

internal static class Program
{
  private static async Task<int> Main(string[] args) {
    SimulatorOptions options;
    try {
      options = SimulatorOptions.Parse(args);
    }
    catch (ArgumentException exception) {
      Console.Error.WriteLine(exception.Message);
      PrintUsage();
      return 2;
    }

    if (options.Command is "help" or "--help" or "-h") {
      PrintUsage();
      return 0;
    }

    using var httpClient = new HttpClient {
      BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/", UriKind.Absolute),
      Timeout = TimeSpan.FromSeconds(20)
    };
    var api = new DeviceSimulatorApiClient(httpClient, options);

    try {
      return options.Command switch {
        "menu" => await RunMenuAsync(api, options),
        "register" => await RegisterAsync(api, options),
        "signin" => await SignInAsync(api, options),
        "setup" => ShowDeviceSetup(options),
        "sos" => await SendSosAsync(api, options),
        "negative" => await RunNegativeTestAsync(api, options),
        "location" => ShowUnsupported("location updates"),
        "status" or "heartbeat" => ShowUnsupported("heartbeat or device status"),
        _ => UnknownCommand(options.Command)
      };
    }
    catch (ApiRequestException exception) {
      PrintResponse(exception.Operation, exception.Response);
      return 1;
    }
    catch (HttpRequestException exception) {
      Console.Error.WriteLine($"API request failed: {exception.Message}");
      return 1;
    }
    catch (TaskCanceledException) {
      Console.Error.WriteLine("API request timed out.");
      return 1;
    }
    catch (InvalidOperationException exception) {
      Console.Error.WriteLine(exception.Message);
      return 2;
    }
    catch (InvalidDataException exception) {
      Console.Error.WriteLine(exception.Message);
      return 1;
    }
  }

  private static async Task<int> RunMenuAsync(DeviceSimulatorApiClient api, SimulatorOptions options) {
    while (true) {
      Console.WriteLine();
      Console.WriteLine("SmartBlindSystem device simulator");
      Console.WriteLine("1) Register test user");
      Console.WriteLine("2) Sign in");
      Console.WriteLine("3) Device setup (existing ID only)");
      Console.WriteLine("4) Press SOS");
      Console.WriteLine("5) Negative test");
      Console.WriteLine("6) Location stream");
      Console.WriteLine("7) Heartbeat/status");
      Console.WriteLine("Q) Quit");
      Console.Write("> ");

      var choice = Console.ReadLine()?.Trim();
      switch (choice?.ToLowerInvariant()) {
        case "1":
          ReadCredentials(options);
          await RegisterAsync(api, options);
          break;
        case "2":
          ReadCredentials(options);
          await SignInAsync(api, options);
          break;
        case "3":
          ShowDeviceSetup(options);
          break;
        case "4":
          ReadCredentials(options);
          await SendSosAsync(api, options);
          break;
        case "5":
          Console.Write(
            "Mode (missing-token, foreign-device, malformed-guid, out-of-range-coordinates, empty-description, rapid-repeat): ");
          options.SetMode(Console.ReadLine()?.Trim());
          if (options.Mode != "missing-token") {
            ReadCredentials(options);
          }

          await RunNegativeTestAsync(api, options);
          break;
        case "6":
          ShowUnsupported("location updates");
          break;
        case "7":
          ShowUnsupported("heartbeat or device status");
          break;
        case "q":
          return 0;
        default:
          Console.WriteLine("Choose one of the listed options.");
          break;
      }
    }
  }

  private static async Task<int> RegisterAsync(DeviceSimulatorApiClient api, SimulatorOptions options) {
    ReadCredentials(options);
    var response = await api.RegisterAsync();
    PrintAuthenticationResponse("Register", response, api);
    return response.IsSuccess ? 0 : 1;
  }

  private static async Task<int> SignInAsync(DeviceSimulatorApiClient api, SimulatorOptions options) {
    ReadCredentials(options);
    var response = await api.SignInAsync();
    PrintAuthenticationResponse("Sign-in", response, api);
    return response.IsSuccess ? 0 : 1;
  }

  private static async Task<int> SendSosAsync(DeviceSimulatorApiClient api, SimulatorOptions options) {
    var deviceId = options.DeviceId
                   ?? throw new InvalidOperationException(
                     "Set --device-id or SMARTBLIND_DEVICE_ID to an already-provisioned device GUID.");
    if (!Guid.TryParse(deviceId, out _)) {
      throw new InvalidOperationException("--device-id must be a GUID.");
    }

    var (latitude, longitude) = Drift(options.Latitude, options.Longitude, CreateRandom(options));
    var response = await api.SendSosAsync(deviceId, options.Description, latitude, longitude);
    Console.WriteLine(
      $"SOS sent: device={deviceId}, location={latitude.ToString("F6", CultureInfo.InvariantCulture)},{longitude.ToString("F6", CultureInfo.InvariantCulture)}");
    PrintResponse("SOS", response);
    return response.IsSuccess ? 0 : 1;
  }

  private static async Task<int> RunNegativeTestAsync(DeviceSimulatorApiClient api, SimulatorOptions options) {
    var mode = options.Mode
               ?? throw new InvalidOperationException(
                 "Choose a negative mode. Run `help` to see the available options.");
    var deviceId = options.DeviceId ?? Guid.NewGuid().ToString();
    var description = options.Description;
    var latitude = options.Latitude;
    var longitude = options.Longitude;
    var includeToken = true;
    var expectedStatus = HttpStatusCode.BadRequest;

    switch (mode) {
      case "missing-token":
        includeToken = false;
        expectedStatus = HttpStatusCode.Unauthorized;
        break;
      case "foreign-device":
        deviceId = options.ForeignDeviceId
                   ?? throw new InvalidOperationException(
                     "Set --foreign-device-id to a real device owned by another user.");
        if (!Guid.TryParse(deviceId, out _)) {
          throw new InvalidOperationException("--foreign-device-id must be a GUID.");
        }

        expectedStatus = HttpStatusCode.NotFound;
        break;
      case "malformed-guid":
        deviceId = "not-a-guid";
        break;
      case "out-of-range-coordinates":
        latitude = 91;
        break;
      case "empty-description":
        description = string.Empty;
        break;
      case "rapid-repeat":
        return await RunRapidRepeatAsync(api, options);
      default:
        throw new InvalidOperationException($"Unknown negative mode: {mode}");
    }

    var response = await api.SendSosAsync(deviceId, description, latitude, longitude, includeToken);
    PrintExpectedResponse(mode, expectedStatus, response);
    return response.StatusCode == expectedStatus ? 0 : 1;
  }

  private static async Task<int> RunRapidRepeatAsync(DeviceSimulatorApiClient api, SimulatorOptions options) {
    var deviceId = options.DeviceId
                   ?? throw new InvalidOperationException("Set --device-id to an already-provisioned device GUID.");
    if (!Guid.TryParse(deviceId, out _)) {
      throw new InvalidOperationException("--device-id must be a GUID.");
    }

    var random = CreateRandom(options);
    var latitude = options.Latitude;
    var longitude = options.Longitude;
    var allAccepted = true;

    for (var index = 1; index <= options.Count; index++) {
      (latitude, longitude) = Drift(latitude, longitude, random);
      var response = await api.SendSosAsync(deviceId, options.Description, latitude, longitude);
      Console.WriteLine($"SOS press {index}/{options.Count}");
      PrintExpectedResponse("rapid-repeat", HttpStatusCode.Accepted, response);
      allAccepted &= response.StatusCode == HttpStatusCode.Accepted;
    }

    return allAccepted ? 0 : 1;
  }

  private static int ShowDeviceSetup(SimulatorOptions options) {
    Console.WriteLine("The API has no device registration or lookup endpoint.");
    Console.WriteLine(options.DeviceId is null
      ? "Configure --device-id with a bracelet already provisioned for this user's account."
      : $"Configured existing device ID: {options.DeviceId}");
    return 0;
  }

  private static int ShowUnsupported(string capability) {
    Console.WriteLine($"Not sent: the API has no {capability} endpoint.");
    return 0;
  }

  private static int UnknownCommand(string command) {
    Console.Error.WriteLine($"Unknown command: {command}");
    PrintUsage();
    return 2;
  }

  private static void PrintAuthenticationResponse(
    string operation,
    ApiResponse response,
    DeviceSimulatorApiClient api) {
    Console.WriteLine($"{operation}: HTTP {(int)response.StatusCode} {response.StatusCode}");
    if (response.IsSuccess) {
      Console.WriteLine("JWT received and kept in memory; token value is not displayed.");
      if (api.AuthenticatedUserId is Guid userId) {
        Console.WriteLine($"Authenticated user ID: {userId}");
      }
    }
    else {
      PrintBody(response);
    }
  }

  private static void PrintExpectedResponse(string operation, HttpStatusCode expected, ApiResponse response) {
    Console.WriteLine(
      $"{operation}: expected {(int)expected} {expected}, actual {(int)response.StatusCode} {response.StatusCode}");
    if (!response.IsSuccess) {
      PrintBody(response);
    }
  }

  private static void PrintResponse(string operation, ApiResponse response) {
    Console.WriteLine($"{operation}: HTTP {(int)response.StatusCode} {response.StatusCode}");
    if (!response.IsSuccess || response.StatusCode == HttpStatusCode.Accepted) {
      PrintBody(response);
    }
  }

  private static void PrintBody(ApiResponse response) {
    if (!string.IsNullOrWhiteSpace(response.Body)) {
      Console.WriteLine(response.Body);
    }
  }

  private static void ReadCredentials(SimulatorOptions options) {
    if (string.IsNullOrWhiteSpace(options.Email)) {
      Console.Write("Email: ");
      options.Email = Console.ReadLine();
    }

    if (string.IsNullOrWhiteSpace(options.Password)) {
      Console.Write("Password: ");
      options.Password = Console.ReadLine();
    }
  }

  private static Random CreateRandom(SimulatorOptions options) =>
    options.Seed is int seed ? new Random(seed) : Random.Shared;

  private static (double Latitude, double Longitude) Drift(double latitude, double longitude, Random random) =>
    (Math.Clamp(latitude + random.NextDouble() * 0.0001 - 0.00005, -90, 90),
      Math.Clamp(longitude + random.NextDouble() * 0.0001 - 0.00005, -180, 180));

  private static void PrintUsage() {
    Console.WriteLine("""
                      Usage: dotnet run --project .\SmartBlindSystem.DeviceSimulator -- <command> [options]

                      Commands: menu, register, signin, setup, sos, negative <mode>, location, status
                      Negative modes: missing-token, foreign-device, malformed-guid,
                        out-of-range-coordinates, empty-description, rapid-repeat
                      Options: --base-url URL --email EMAIL --password PASSWORD --device-id GUID
                        --foreign-device-id GUID --name NAME --description TEXT --latitude LAT
                        --longitude LON --seed INT --count N

                      Defaults to http://localhost:8080 (the API's PORT default). Account credentials
                      may also come from SMARTBLIND_EMAIL and SMARTBLIND_PASSWORD.
                      """);
  }
}