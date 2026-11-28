using Challenges.Util;

// Downloads data.input for every unlocked day that doesn't have one yet.
//
// Usage:
//   FetchInputs                    every year from 2015 to now
//   FetchInputs 2023               just 2023
//   FetchInputs 2015-2018 2022     a range plus a single year
//   FetchInputs --scaffold         also create an empty DayXX.cs for days that don't have one

var scaffold = args.Contains("--scaffold", StringComparer.OrdinalIgnoreCase);
var years = ParseYears(args.Where(a => !a.StartsWith("--")).ToArray());
if (years is null) return 1;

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

foreach (var year in years)
{
    for (var day = 1; day <= InputFetcher.DaysInYear(year); day++)
    {
        if (!InputFetcher.IsUnlocked(year, day)) break;

        var dayDir = Path.Combine(challengeRoot, ChallengeExtensions.WorkingDir(year, day));
        Directory.CreateDirectory(dayDir);

        if (scaffold && Scaffold(dayDir, year, day)) scaffolded++;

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

static int[]? ParseYears(string[] values)
{
    var lastYear = DateTime.Today.Month == 12 ? DateTime.Today.Year : DateTime.Today.Year - 1;
    if (values.Length == 0) return Enumerable.Range(InputFetcher.FirstYear, lastYear - InputFetcher.FirstYear + 1).ToArray();

    var years = new SortedSet<int>();
    foreach (var value in values)
    {
        var parts = value.Split('-');
        if (parts.Length is 1 or 2 && parts.All(p => int.TryParse(p, out _)))
        {
            var from = int.Parse(parts[0]);
            var to = int.Parse(parts[^1]);
            if (from >= InputFetcher.FirstYear && to >= from && to <= lastYear)
            {
                for (var y = from; y <= to; y++) years.Add(y);
                continue;
            }
        }

        Console.Error.WriteLine($"Invalid year or range '{value}'. Use years between {InputFetcher.FirstYear} and {lastYear}, e.g. 2023 or 2015-2018.");
        return null;
    }

    return years.ToArray();
}

static string FindRepoRoot(string start)
{
    for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
        if (dir.GetFiles("*.slnx").Length > 0) return dir.FullName;

    throw new DirectoryNotFoundException($"Couldn't find the repo root (a folder with a .slnx file) above {start}.");
}

static bool Scaffold(string dayDir, int year, int day)
{
    var path = Path.Combine(dayDir, $"Day{day:00}.cs");
    if (File.Exists(path)) return false;

    File.WriteAllText(path, $$"""
        namespace Challenges.Challenge.Y{{year}}.Day{{day:00}};

        [ChallengeName("Day {{day}}: ")]
        public class Day{{day:00}} : IChallenge
        {
            public async Task<object?> TaskPartOne(string input) => null;
            public async Task<object?> TaskPartTwo(string input) => null;
        }

        """);
    return true;
}
