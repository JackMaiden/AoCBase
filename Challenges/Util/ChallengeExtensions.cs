using System.Diagnostics;
using System.Reflection;

namespace Challenges.Util;

public static partial class ChallengeExtensions
{
    public static async Task<Result> CompleteChallenge(this IChallenge challenge, string input, string example1, string example2)
    {
        var start = Stopwatch.GetTimestamp();
        var (examplePartOneResult, examplePartOneTime) = example1 != "" ? await Timed(() => challenge.TaskPartOne(example1)) : (null, TimeSpan.Zero);
        var (examplePartTwoResult, examplePartTwoTime) = example2 != "" ? await Timed(() => challenge.TaskPartTwo(example2)) : (null, TimeSpan.Zero);
        var (partOneResult, partOneTime) = input != "" ? await Timed(() => challenge.TaskPartOne(input)) : (null, TimeSpan.Zero);
        var (partTwoResult, partTwoTime) = input != "" ? await Timed(() => challenge.TaskPartTwo(input)) : (null, TimeSpan.Zero);
        var delta = Stopwatch.GetElapsedTime(start);

        var name = challenge.GetName();
        var date = $"{Year(challenge)}/{Day(challenge):00}";
        WarnAboutUnusedValidateMethods(challenge);

        // Alternative solutions are checked against the real input, or the example if there's no input yet.
        // They run after the timing, so they don't affect Duration.
        var result = new Result(name, FormatDuration(delta), examplePartOneResult, examplePartTwoResult, partOneResult, partTwoResult, date)
        {
            PartOneValidation = input != ""
                ? Validate($"{date} part 1", partOneResult, partOneTime, challenge.TaskPartOneValidate(input))
                : example1 != "" ? Validate($"{date} part 1 (example)", examplePartOneResult, examplePartOneTime, challenge.TaskPartOneValidate(example1)) : null,
            PartTwoValidation = input != ""
                ? Validate($"{date} part 2", partTwoResult, partTwoTime, challenge.TaskPartTwoValidate(input))
                : example2 != "" ? Validate($"{date} part 2 (example)", examplePartTwoResult, examplePartTwoTime, challenge.TaskPartTwoValidate(example2)) : null,
        };
        return result;
    }

    /// <summary>
    /// A validate method with a different signature (e.g. the old IEnumerable&lt;object?&gt; one) doesn't implement the
    /// interface and would be silently ignored, so point it out.
    /// </summary>
    private static void WarnAboutUnusedValidateMethods(IChallenge challenge)
    {
        foreach (var method in challenge.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        {
            if (method.Name is not (nameof(IChallenge.TaskPartOneValidate) or nameof(IChallenge.TaskPartTwoValidate))) continue;
            if (method.IsPublic && method.ReturnType == typeof(IEnumerable<Func<object?>>)) continue;

            Console.WriteLine($"Warning: {challenge.GetType().FullName}.{method.Name} is ignored. It must be " +
                              $"'public IEnumerable<Func<object?>> {method.Name}(string input) => [() => Solve(input)];'");
        }
    }

    private static async Task<(object? Result, TimeSpan Time)> Timed(Func<Task<object?>> run)
    {
        var start = Stopwatch.GetTimestamp();
        var result = await run();
        return (result, Stopwatch.GetElapsedTime(start));
    }

    /// <summary>
    /// Runs each alternative solution, compares its answer with <paramref name="expected"/>, and prints a timing
    /// comparison against the main solution to the console. Returns null if there are no alternatives.
    /// </summary>
    private static string? Validate(string label, object? expected, TimeSpan expectedTime, IEnumerable<Func<object?>> alternatives)
    {
        var expectedText = AnswerText(expected);
        var rows = new List<(string Name, TimeSpan Time, string Answer, string Status)> { ("main", expectedTime, expectedText, "") };
        var problems = new List<string>();

        foreach (var alternative in alternatives)
        {
            var number = rows.Count;
            var start = Stopwatch.GetTimestamp();
            try
            {
                var actualText = AnswerText(alternative());
                var time = Stopwatch.GetElapsedTime(start);
                var matches = actualText == expectedText;
                if (!matches) problems.Add($"alternative {number} returned {actualText}");
                rows.Add(($"alternative {number}", time, actualText, matches ? "OK" : "MISMATCH"));
            }
            catch (Exception e)
            {
                problems.Add($"alternative {number} threw {e.GetType().Name}: {e.Message}");
                rows.Add(($"alternative {number}", Stopwatch.GetElapsedTime(start), $"threw {e.GetType().Name}", "ERROR"));
            }
        }

        var count = rows.Count - 1;
        if (count == 0) return null;

        PrintComparison(label, rows);

        if (problems.Count == 0) return $"OK: {count} alternative{(count == 1 ? "" : "s")} match{(count == 1 ? "es" : "")}";
        return $"MISMATCH: expected {expectedText}; {string.Join("; ", problems)}";
    }

    // Console only: the timings aren't stored in the Result or result.output.
    private static void PrintComparison(string label, List<(string Name, TimeSpan Time, string Answer, string Status)> rows)
    {
        // Alternatives that threw didn't finish, so they're left out of the speed comparison.
        var fastest = rows.Where(r => r.Status != "ERROR").Min(r => r.Time);
        var answerWidth = rows.Max(r => r.Answer.Length);

        Console.WriteLine($"{label} validation:");
        foreach (var (rowName, time, answer, status) in rows)
        {
            var relative = fastest > TimeSpan.Zero && status != "ERROR" ? $"{time / fastest:N1}x" : "";
            Console.WriteLine($"  {rowName,-14} {FormatDuration(time),10} {relative,7}  {answer.PadRight(answerWidth)}  {status}".TrimEnd());
        }
        Console.WriteLine();
    }

    // Compare answers as text so e.g. an int and a long with the same value count as equal.
    private static string AnswerText(object? answer) =>
        answer is null ? "null" : Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "null";

    private static string FormatDuration(TimeSpan duration) =>
        duration.TotalSeconds >= 1 ? $"{duration.TotalSeconds:N3}s" : $"{duration.TotalMilliseconds:N1}ms";

    public static string GetName(this IChallenge challenge)
    {
        return (
            challenge
                .GetType()
                .GetCustomAttribute(typeof(ChallengeName)) as ChallengeName
        )?.Name ?? "Unknown";
    }

    public static string WorkingDir(int year)
    {
        return Path.Combine($"Y{year}");
    }

    public static string WorkingDir(int year, int day)
    {
        return Path.Combine(WorkingDir(year), $"Day{day:00}");
    }

    public static string WorkingDir(this IChallenge challenge)
    {
        return WorkingDir(challenge.Year(), challenge.Day());
    }

    public static int Year(Type t)
    {
        return int.Parse((t.FullName?.Split('.')[2])?[1..]!);
    }

    public static int Year(this IChallenge challenge)
    {
        return Year(challenge.GetType());
    }

    public static int Day(Type t)
    {
        return int.Parse((t.FullName?.Split('.')[3])?[3..]!);
    }

    public static int Day(this IChallenge challenge)
    {
        return Day(challenge.GetType());
    }

    public static bool IsChallenge(Type challenge, DateTime startDateTime, DateTime? endDateTime)
    {
        var date = new DateTime(Year(challenge), 12, Day(challenge));
        return date >= startDateTime && (
            (endDateTime is null)
            || (date <= endDateTime));

    }
}
