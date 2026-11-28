using System.Net;

namespace Challenges.Util;

/// <summary>
/// Downloads puzzle inputs from adventofcode.com using your session cookie.
/// The session token is read from the AOC_SESSION environment variable, or from a
/// ".aoc-session" file in the repository root (git-ignored). The User-Agent works the same way,
/// via AOC_USER_AGENT or ".aoc-user-agent".
/// Inputs are cached to the day's data.input file so each one is only downloaded once.
/// </summary>
public static partial class InputFetcher
{
    public const string SessionEnvVar = "AOC_SESSION";
    public const string SessionFileName = ".aoc-session";
    public const string UserAgentEnvVar = "AOC_USER_AGENT";
    public const string UserAgentFileName = ".aoc-user-agent";

    // AoC asks automated tools to identify themselves; set AOC_USER_AGENT or .aoc-user-agent to add your own contact details.
    private const string DefaultUserAgent = "AoCBase C# runner (input fetcher; caches inputs locally)";

    // Puzzles unlock at midnight US Eastern (UTC-5).
    private static readonly TimeSpan UnlockOffset = TimeSpan.FromHours(-5);

    private static readonly Lazy<HttpClient> Client = new(() =>
    {
        var client = new HttpClient(new HttpClientHandler { UseCookies = false })
        {
            BaseAddress = new Uri("https://adventofcode.com/"),
            Timeout = TimeSpan.FromSeconds(30)
        };
        return client;
    });

    /// <summary>The first year of Advent of Code.</summary>
    public const int FirstYear = 2015;

    /// <summary>Events had 25 puzzles up to 2024; from 2025 there are 12.</summary>
    public static int DaysInYear(int year) => year < 2025 ? 25 : 12;

    public static DateTimeOffset UnlocksAt(int year, int day) => new(year, 12, day, 0, 0, 0, UnlockOffset);

    public static bool IsUnlocked(int year, int day) => DateTimeOffset.UtcNow >= UnlocksAt(year, day);

    public static bool HasSession(string repoRoot) => GetSession(repoRoot) is not null;

    public static bool IsBlank(string? input) => string.IsNullOrWhiteSpace(input?.Trim('﻿'));

    /// <summary>
    /// Returns the input for the given puzzle, downloading it and writing it to <paramref name="inputFilePath"/>
    /// if it is not already there. Returns an empty string (and logs why) if it can't be fetched.
    /// </summary>
    public static async Task<string> GetInputAsync(int year, int day, string inputFilePath, string repoRoot)
    {
        if (File.Exists(inputFilePath))
        {
            var existing = await File.ReadAllTextAsync(inputFilePath);
            if (!IsBlank(existing)) return existing;
        }

        if (!IsUnlocked(year, day))
        {
            Console.Error.WriteLine($"[InputFetcher] {year} day {day} unlocks at {UnlocksAt(year, day).ToLocalTime():g}; not fetching yet.");
            return "";
        }

        var session = GetSession(repoRoot);
        if (session is null)
        {
            Console.Error.WriteLine($"[InputFetcher] No session token. Set {SessionEnvVar} or create {Path.Combine(repoRoot, SessionFileName)} to auto-download inputs.");
            return "";
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"{year}/day/{day}/input");
        request.Headers.Add("Cookie", $"session={session}");
        // Free-form text (e.g. an email address) isn't a valid product token, so skip header validation.
        request.Headers.TryAddWithoutValidation("User-Agent", ReadSetting(UserAgentEnvVar, UserAgentFileName, repoRoot) ?? DefaultUserAgent);

        try
        {
            using var response = await Client.Value.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                var hint = response.StatusCode switch
                {
                    HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.InternalServerError
                        => " (your session token is probably missing or expired)",
                    HttpStatusCode.NotFound => " (puzzle not available yet?)",
                    _ => ""
                };
                Console.Error.WriteLine($"[InputFetcher] Failed to fetch {year} day {day}: {(int)response.StatusCode} {response.StatusCode}{hint}");
                return "";
            }

            var input = await response.Content.ReadAsStringAsync();
            Directory.CreateDirectory(Path.GetDirectoryName(inputFilePath)!);
            await File.WriteAllTextAsync(inputFilePath, input);
            Console.Error.WriteLine($"[InputFetcher] Downloaded {year} day {day} input to {inputFilePath}");
            return input;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            Console.Error.WriteLine($"[InputFetcher] Failed to fetch {year} day {day}: {e.Message}");
            return "";
        }
    }

    /// <summary>
    /// Returns the puzzle's title (e.g. "Not Quite Lisp") from its page on adventofcode.com,
    /// or null if it can't be fetched. Puzzle pages are public, so no session token is needed.
    /// </summary>
    public static async Task<string?> GetPuzzleTitleAsync(int year, int day, string repoRoot)
    {
        if (!IsUnlocked(year, day)) return null;

        using var request = new HttpRequestMessage(HttpMethod.Get, $"{year}/day/{day}");
        request.Headers.TryAddWithoutValidation("User-Agent", ReadSetting(UserAgentEnvVar, UserAgentFileName, repoRoot) ?? DefaultUserAgent);

        try
        {
            using var response = await Client.Value.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                Console.Error.WriteLine($"[InputFetcher] Couldn't fetch the title for {year} day {day}: {(int)response.StatusCode} {response.StatusCode}");
                return null;
            }

            // The page heading looks like: <h2>--- Day 1: Not Quite Lisp ---</h2>
            var match = PuzzleTitleRegex().Match(await response.Content.ReadAsStringAsync());
            return match.Success ? WebUtility.HtmlDecode(match.Groups["title"].Value).Trim() : null;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            Console.Error.WriteLine($"[InputFetcher] Couldn't fetch the title for {year} day {day}: {e.Message}");
            return null;
        }
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"<h2>--- Day \d+: (?<title>.+?) ---</h2>")]
    private static partial System.Text.RegularExpressions.Regex PuzzleTitleRegex();

    private static string? GetSession(string repoRoot)
    {
        var session = ReadSetting(SessionEnvVar, SessionFileName, repoRoot);
        if (session?.StartsWith("session=", StringComparison.OrdinalIgnoreCase) == true) session = session["session=".Length..].Trim();
        return string.IsNullOrWhiteSpace(session) ? null : session;
    }

    /// <summary>Reads a setting from its environment variable, falling back to a file in the repo root.</summary>
    private static string? ReadSetting(string envVar, string fileName, string repoRoot)
    {
        var value = Environment.GetEnvironmentVariable(envVar);
        if (string.IsNullOrWhiteSpace(value))
        {
            var file = Path.Combine(repoRoot, fileName);
            if (File.Exists(file)) value = File.ReadAllText(file);
        }

        value = value?.Trim().Trim('﻿').Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
