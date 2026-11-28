using Challenges;
using Newtonsoft.Json;
using System.Diagnostics;

// Usage:
//   RunThisYear              every day of the current year
//   RunThisYear 2015         every day of 2015
//   RunThisYear 2015/3       just 2015 day 3
//   RunThisYear 2015/1-5     2015 days 1 to 5

var (year, fromDay, toDay) = (DateTime.Today.Year, 1, 25);
if (args.Length > 0 && !TryParseSelection(args[0], out year, out fromDay, out toDay))
{
    Console.Error.WriteLine($"Invalid selection '{args[0]}'. Use a year (2015), a day (2015/3) or a range of days (2015/1-5).");
    return 1;
}

var execPath = AppDomain.CurrentDomain.BaseDirectory;

var path = Path.Combine(execPath, @"..\..\..\");

var start = Stopwatch.GetTimestamp();

var runChallenges = new RunChallenges(path);

var result = await runChallenges.RunAoCTask(new DateTime(year, 12, fromDay), new DateTime(year, 12, toDay));

var json = JsonConvert.SerializeObject(result,
    new JsonSerializerSettings { Formatting = Formatting.Indented, NullValueHandling = NullValueHandling.Ignore });

Console.WriteLine(json);

var duration = Stopwatch.GetElapsedTime(start);

Console.WriteLine($"Total Duration: {duration.TotalMilliseconds:N0}ms");
return 0;

// "2015", "2015/3" or "2015/1-5"
static bool TryParseSelection(string value, out int year, out int fromDay, out int toDay)
{
    (fromDay, toDay) = (1, 25);
    var parts = value.Split('/');
    if (parts.Length > 2 || !int.TryParse(parts[0], out year)) { year = 0; return false; }
    if (parts.Length == 1) return true;

    var days = parts[1].Split('-');
    return days.Length <= 2
           && int.TryParse(days[0], out fromDay)
           && int.TryParse(days[^1], out toDay)
           && fromDay >= 1 && toDay <= 25 && fromDay <= toDay;
}