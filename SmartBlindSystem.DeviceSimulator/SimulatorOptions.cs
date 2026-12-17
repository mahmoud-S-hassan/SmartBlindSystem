using System.Globalization;

namespace SmartBlindSystem.DeviceSimulator;

internal sealed class SimulatorOptions
{
  public string Command { get; private init; } = "menu";
  public string? Mode { get; private set; }
  public string BaseUrl { get; private init; } = "http://localhost:8080";
  public string? Email { get; set; }
  public string? Password { get; set; }
  public string? DeviceId { get; private init; }
  public string? ForeignDeviceId { get; private init; }
  public string Name { get; private init; } = "Simulator User";
  public string Description { get; private init; } = "Emergency assistance requested by the simulated bracelet.";
  public double Latitude { get; private init; } = 31.2001;
  public double Longitude { get; private init; } = 29.9187;
  public int? Seed { get; private init; }
  public int Count { get; private init; } = 5;

  public void SetMode(string? mode) => Mode = mode?.ToLowerInvariant();

  public static SimulatorOptions Parse(string[] args) {
    var command = args.Length == 0 ? "menu" : args[0].ToLowerInvariant();
    var mode = command == "negative" && args.Length > 1 && !args[1].StartsWith("--", StringComparison.Ordinal)
      ? args[1].ToLowerInvariant()
      : null;
    var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    for (var index = 1; index < args.Length; index++) {
      if (mode is not null && index == 1) {
        continue;
      }

      var key = args[index];
      if (!key.StartsWith("--", StringComparison.Ordinal)) {
        throw new ArgumentException($"Unexpected argument: {key}");
      }

      if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal)) {
        throw new ArgumentException($"Expected a value after {key}.");
      }

      values[key[2..]] = args[++index];
    }

    var options = new SimulatorOptions {
      Command = command,
      Mode = mode,
      BaseUrl = GetValue(values, "base-url")
                ?? Environment.GetEnvironmentVariable("SMARTBLIND_API_URL")
                ?? "http://localhost:8080",
      Email = GetValue(values, "email") ?? Environment.GetEnvironmentVariable("SMARTBLIND_EMAIL"),
      Password = GetValue(values, "password") ?? Environment.GetEnvironmentVariable("SMARTBLIND_PASSWORD"),
      DeviceId = GetValue(values, "device-id") ?? Environment.GetEnvironmentVariable("SMARTBLIND_DEVICE_ID"),
      ForeignDeviceId = GetValue(values, "foreign-device-id"),
      Name = GetValue(values, "name") ?? "Simulator User",
      Description = GetValue(values, "description")
                    ?? "Emergency assistance requested by the simulated bracelet.",
      Latitude = ParseDouble(GetValue(values, "latitude"), 31.2001, "latitude"),
      Longitude = ParseDouble(GetValue(values, "longitude"), 29.9187, "longitude"),
      Seed = ParseNullableInt(GetValue(values, "seed"), "seed"),
      Count = ParseInt(GetValue(values, "count"), 5, "count")
    };

    if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri)
        || (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps)) {
      throw new ArgumentException("--base-url must be an absolute HTTP or HTTPS URL.");
    }

    if (options.Count is < 1 or > 100) {
      throw new ArgumentException("--count must be between 1 and 100.");
    }

    if (!double.IsFinite(options.Latitude) || options.Latitude is < -90 or > 90) {
      throw new ArgumentException("--latitude must be between -90 and 90.");
    }

    if (!double.IsFinite(options.Longitude) || options.Longitude is < -180 or > 180) {
      throw new ArgumentException("--longitude must be between -180 and 180.");
    }

    return options;
  }

  private static string? GetValue(IReadOnlyDictionary<string, string> values, string key) =>
    values.TryGetValue(key, out var value) ? value : null;

  private static double ParseDouble(string? value, double defaultValue, string name) =>
    value is null
      ? defaultValue
      : double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
        ? parsed
        : throw new ArgumentException($"--{name} must be a number.");

  private static int ParseInt(string? value, int defaultValue, string name) =>
    value is null
      ? defaultValue
      : int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
        ? parsed
        : throw new ArgumentException($"--{name} must be an integer.");

  private static int? ParseNullableInt(string? value, string name) =>
    value is null ? null : ParseInt(value, 0, name);
}