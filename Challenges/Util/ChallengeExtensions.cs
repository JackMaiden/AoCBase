using System.Diagnostics;
using System.Reflection;

namespace Challenges.Util;

public static partial class ChallengeExtensions
{
    public static async Task<Result> CompleteChallenge(this IChallenge challenge, string input, string example1, string example2)
    {
        var start = Stopwatch.GetTimestamp();
        var examplePartOneResult = example1 != "" ? await challenge.TaskPartOne(example1) : null;
        var examplePartTwoResult = example2 != "" ? await challenge.TaskPartTwo(example2) : null;
        var partOneResult = input != "" ? await challenge.TaskPartOne(input) : null;
        var partTwoResult = input != "" ? await challenge.TaskPartTwo(input) : null;
        var delta = Stopwatch.GetElapsedTime(start);

        var name = challenge.GetName();

        var result = new Result(name, FormatDuration(delta), examplePartOneResult, examplePartTwoResult, partOneResult, partTwoResult, $"{Year(challenge)}/{Day(challenge):00}")
        {
            // Alternative solutions are checked against the real input, or the example if there's no input yet.
            // They run after the timing, so they don't affect Duration.
            PartOneValidation = input != ""
                ? Validate(partOneResult, () => challenge.TaskPartOneValidate(input))
                : example1 != "" ? Validate(examplePartOneResult, () => challenge.TaskPartOneValidate(example1)) : null,
            PartTwoValidation = input != ""
                ? Validate(partTwoResult, () => challenge.TaskPartTwoValidate(input))
                : example2 != "" ? Validate(examplePartTwoResult, () => challenge.TaskPartTwoValidate(example2)) : null,
        };
        return result;
    }

    /// <summary>
    /// Runs the alternative solutions and compares each one's answer with <paramref name="expected"/>.
    /// Returns null if there are no alternatives.
    /// </summary>
    private static string? Validate(object? expected, Func<IEnumerable<object?>> alternatives)
    {
        var expectedText = AnswerText(expected);
        var problems = new List<string>();
        var count = 0;

        try
        {
            using var enumerator = alternatives().GetEnumerator();
            while (true)
            {
                object? actual;
                try
                {
                    if (!enumerator.MoveNext()) break;
                    actual = enumerator.Current;
                }
                catch (Exception e)
                {
                    problems.Add($"alternative {count + 1} threw {e.GetType().Name}: {e.Message}");
                    break; // An enumerator that threw can't be resumed.
                }

                count++;
                var actualText = AnswerText(actual);
                if (actualText != expectedText) problems.Add($"alternative {count} returned {actualText}");
            }
        }
        catch (Exception e)
        {
            // A collection expression ([A(input), B(input)]) runs every alternative up front, so we can't tell which one threw.
            problems.Add($"an alternative threw {e.GetType().Name}: {e.Message}");
        }

        if (count == 0 && problems.Count == 0) return null;
        if (problems.Count == 0) return $"OK: {count} alternative{(count == 1 ? "" : "s")} match{(count == 1 ? "es" : "")}";
        return $"MISMATCH: expected {expectedText}; {string.Join("; ", problems)}";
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
