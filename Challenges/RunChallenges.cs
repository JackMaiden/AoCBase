using System.Reflection;
using Newtonsoft.Json;
using static System.IO.File;

namespace Challenges
{
    public class RunChallenges(string environmentPath)
    {
        public async Task<IEnumerable<Result>> RunAoCTask(DateTime? startDateTime, DateTime? endDateTime = null)
        {
            startDateTime ??= DateTime.Today;
            if (startDateTime.Value.Month != 12 || startDateTime.Value.Day > 25)
                return ["You can only play this between 1-25th December"];
            if (startDateTime.Value.Year < 2015 || startDateTime.Value > DateTime.Today)
                return ["This project does not support this challenge"];

            var implementedChallengeTypes = Assembly.GetExecutingAssembly().GetTypes()
                .Where(t => t.GetTypeInfo().IsClass && typeof(IChallenge).IsAssignableFrom(t))
                .OrderBy(t => t.FullName)
                .ToArray();
            var implementedChallenges = GetChallenges(implementedChallengeTypes);

            var results = new List<Result>();

            foreach (var challenge in implementedChallenges.Where(c => ChallengeExtensions.IsChallenge(c!.GetType(), startDateTime.Value, endDateTime)))
            {
                var result = await Process(challenge);

                results.Add(result);
            }

            if (results.Count == 0) results.Add(new Result("Challenge Not Implemented Yet"));

            return results;
        }

        private async Task<Result> Process(IChallenge? challenge)
        {
            if (challenge == null) return "Challenge Not Implemented Yet";

            var challengePath = Path.Combine(environmentPath, "..\\Challenges", "Challenge", challenge.WorkingDir());

            // A single example.input is used for both parts; otherwise example.input.1 / example.input.2 per part.
            var exampleInput = await ReadResource(challenge, "example.input");
            var exampleInput1 = exampleInput;
            var exampleInput2 = exampleInput;
            if (string.IsNullOrEmpty(exampleInput))
            {
                exampleInput1 = await ReadResource(challenge, "example.input.1");
                exampleInput2 = await ReadResource(challenge, "example.input.2");
            }

            var input = await ReadResource(challenge, "data.input");

            // data.input is embedded at build time; if it's missing/empty, pull it from adventofcode.com
            // and save it to disk so the next build embeds it.
            if (InputFetcher.IsBlank(input))
            {
                var repoRoot = Path.GetFullPath(Path.Combine(environmentPath, ".."));
                input = await InputFetcher.GetInputAsync(challenge.Year(), challenge.Day(), Path.Combine(challengePath, "data.input"), repoRoot);
            }

            var result = await challenge.CompleteChallenge(input, exampleInput1, exampleInput2);
            
            var savedResult = new Result(result);
            await WriteAllLinesAsync(Path.Combine(challengePath, "result.output"),
            [
                JsonConvert.SerializeObject(savedResult, new JsonSerializerSettings { Formatting = Formatting.Indented, NullValueHandling = NullValueHandling.Ignore})
            ]);

            return result;
        }

        private static async Task<string> ReadResource(IChallenge challenge, string fileName)
        {
            await using var stream = typeof(RunChallenges).Assembly.GetManifestResourceStream(
                $"Challenges.Challenge.{challenge.WorkingDir().Replace("\\", ".")}.{fileName}");
            if (stream is null) return "";
            using var reader = new StreamReader(stream);
            return await reader.ReadToEndAsync();
        }

        private static IEnumerable<IChallenge?> GetChallenges(IEnumerable<Type> challenges)
        {
            return challenges.Select(c => Activator.CreateInstance(c) as IChallenge).ToArray();
        }
    }
}