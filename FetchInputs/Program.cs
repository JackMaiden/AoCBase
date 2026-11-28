using Challenges.Util;

// Downloads data.input for every unlocked day that doesn't have one yet.
//
// Usage:
//   FetchInputs                    every year from 2015 to now
//   FetchInputs 2023               just 2023
//   FetchInputs 2015-2018 2022     a range plus a single year
//   FetchInputs 2023/5             just 2023 day 5
//   FetchInputs 2023/1-5 2024/10   a range of days plus a single day
//   FetchInputs --scaffold         also create an empty DayXX.cs (named after the puzzle) for days that don't have one

var scaffold = args.Contains("--scaffold", StringComparer.OrdinalIgnoreCase);
var selection = ParseSelection(args.Where(a => !a.StartsWith("--")).ToArray());
if (selection is null) return 1;

var repoRoot = FindRepoRoot(AppContext.BaseDirectory);
var challengeRoot = Path.Combine(repoRoot, "Challenges", "Challenge");

if (!InputFetcher.HasSession(repoRoot))
{
    Console.Error.WriteLine($"No session token. Set {InputFetcher.SessionEnvVar} or create {Path.Combine(repoRoot, InputFetcher.SessionFileName)} (see README).");
    return 1;
}

// Be polite to adventofcode.com: one request at a time, with a pause between them.
var delay = TimeSpan.FromSeconds(1);
const int maxConsecutiveFailures = 3;

int downloaded = 0, skipped = 0, scaffolded = 0, failures = 0;

foreach (var (year, days) in selection)
{
    foreach (var day in days)
    {
        if (!InputFetcher.IsUnlocked(year, day)) break;

        var dayDir = Path.Combine(challengeRoot, ChallengeExtensions.WorkingDir(year, day));
        Directory.CreateDirectory(dayDir);

        if (scaffold && await Scaffold(dayDir, year, day, repoRoot))
        {
            scaffolded++;
            await Task.Delay(delay); // Scaffolding fetched the puzzle page for its title.
        }

        var inputPath = Path.Combine(dayDir, "data.input");
        if (File.Exists(inputPath) && !InputFetcher.IsBlank(File.ReadAllText(inputPath)))
        {
            skipped++;
            continue;
        }

        var input = await InputFetcher.GetInputAsync(year, day, inputPath, repoRoot);
        if (InputFetcher.IsBlank(input))
        {
            if (++failures >= maxConsecutiveFailures)
            {
                Console.Error.WriteLine($"Stopping after {failures} failures in a row - check your session token.");
                return 1;
            }
        }
        else
        {
            failures = 0;
            downloaded++;
        }

        await Task.Delay(delay);
    }
}

Console.WriteLine($"Done: {downloaded} downloaded, {skipped} already present{(scaffold ? $", {scaffolded} DayXX.cs created" : "")}.");
if (downloaded > 0) Console.WriteLine("Rebuild so the new inputs are embedded in the Challenges assembly.");
return 0;

static SortedDictionary<int, SortedSet<int>>? ParseSelection(string[] values)
{
    var lastYear = DateTime.Today.Month == 12 ? DateTime.Today.Year : DateTime.Today.Year - 1;
    var selection = new SortedDictionary<int, SortedSet<int>>();

    void Add(int year, int fromDay, int toDay)
    {
        if (!selection.TryGetValue(year, out var days)) selection[year] = days = [];
        for (var d = fromDay; d <= toDay; d++) days.Add(d);
    }

    if (values.Length == 0)
    {
        for (var y = InputFetcher.FirstYear; y <= lastYear; y++) Add(y, 1, InputFetcher.DaysInYear(y));
        return selection;
    }

    foreach (var value in values)
    {
        // "2023", "2015-2018", "2023/5" or "2023/1-5"
        var parts = value.Split('/');
        if (parts.Length is 1 or 2
            && TryParseRange(parts[0], out var fromYear, out var toYear)
            && fromYear >= InputFetcher.FirstYear && toYear <= lastYear
            && (parts.Length == 1 || fromYear == toYear))
        {
            if (parts.Length == 1)
            {
                for (var y = fromYear; y <= toYear; y++) Add(y, 1, InputFetcher.DaysInYear(y));
                continue;
            }

            if (TryParseRange(parts[1], out var fromDay, out var toDay)
                && fromDay >= 1 && toDay <= InputFetcher.DaysInYear(fromYear))
            {
                Add(fromYear, fromDay, toDay);
                continue;
            }
        }

        Console.Error.WriteLine($"Invalid selection '{value}'. Use a year ({InputFetcher.FirstYear}-{lastYear}), a range of years (2015-2018), " +
                                "a day (2023/5) or a range of days (2023/1-5). 2015-2024 have 25 days; 2025 onwards have 12.");
        return null;
    }

    return selection;
}

static bool TryParseRange(string value, out int from, out int to)
{
    from = to = 0;
    var parts = value.Split('-');
    if (parts.Length is not (1 or 2) || !int.TryParse(parts[0], out from) || !int.TryParse(parts[^1], out to)) return false;
    return to >= from;
}

static string FindRepoRoot(string start)
{
    for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
        if (dir.GetFiles("*.slnx").Length > 0) return dir.FullName;

    throw new DirectoryNotFoundException($"Couldn't find the repo root (a folder with a .slnx file) above {start}.");
}

static async Task<bool> Scaffold(string dayDir, int year, int day, string repoRoot)
{
    var path = Path.Combine(dayDir, $"Day{day:00}.cs");
    if (File.Exists(path)) return false;

    // Falls back to "Day N: " if the title can't be fetched; escape it for a C# string literal.
    var title = (await InputFetcher.GetPuzzleTitleAsync(year, day, repoRoot) ?? "")
        .Replace("\\", "\\\\").Replace("\"", "\\\"");

    await File.WriteAllTextAsync(path, $$"""
        namespace Challenges.Challenge.Y{{year}}.Day{{day:00}};

        [ChallengeName("Day {{day}}: {{title}}")]
        public class Day{{day:00}} : IChallenge
        {
            public async Task<object?> TaskPartOne(string input) => null;
            public async Task<object?> TaskPartTwo(string input) => null;
        }

        """);
    return true;
}
