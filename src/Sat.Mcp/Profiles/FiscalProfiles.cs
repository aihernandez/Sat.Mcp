using System.Runtime.Versioning;
using System.Security.Principal;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;

namespace Sat.Mcp.Profiles;

internal sealed record FiscalProfile(string Alias, string OperatorSid, string SignerSid, string PipeName);

internal sealed partial class FiscalProfiles(IEnumerable<FiscalProfile> profiles, Func<string?> currentSid)
{
    private readonly Dictionary<string, FiscalProfile> entries = profiles.ToDictionary(
        profile => profile.Alias,
        StringComparer.OrdinalIgnoreCase);

    public FiscalProfile? FindAuthorized(string? alias)
    {
        return alias is not null && entries.TryGetValue(alias, out var found)
            && string.Equals(currentSid(), found.OperatorSid, StringComparison.OrdinalIgnoreCase)
                ? found
                : null;
    }

    public string? CurrentSid()
    {
        return currentSid();
    }

    public string? KnownAlias(string alias)
    {
        return entries.GetValueOrDefault(alias)?.Alias;
    }

    public IEnumerable<FiscalProfile> AuthorizedProfiles()
    {
        return entries.Values.Where(profile => FindAuthorized(profile.Alias) is not null);
    }

    public static FiscalProfiles Load(IConfiguration configuration)
    {
        var entries = configuration.GetSection("SatMcp:Profiles").GetChildren()
            .Select(section => new FiscalProfile(
                section.Key,
                section["OperatorSid"] ?? "",
                section["SignerSid"] ?? "",
                section["PipeName"] ?? ""))
            .Where(profile => Identifier().IsMatch(profile.Alias)
                && Identifier().IsMatch(profile.PipeName)
                && Sid().IsMatch(profile.OperatorSid)
                && Sid().IsMatch(profile.SignerSid))
            .ToArray();

        return new FiscalProfiles(entries, () => OperatingSystem.IsWindows() ? WindowsSid() : null);
    }

    [SupportedOSPlatform("windows")]
    private static string? WindowsSid()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return identity.User?.Value;
    }

    [GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9_-]{0,63}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Identifier();

    [GeneratedRegex(@"\AS-1-\d+(?:-\d+){1,14}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Sid();
}
