namespace Challenges.Util
{
    public class Result(
        string challengeName,
        string? duration = null,
        object? examplePartOne = null,
        object? examplePartTwo = null,
        object? partOne = null,
        object? partTwo = null,
        string date = "")
    {
        public static implicit operator Result(string result) => new(result);

        // Copy for result.output: timings (Duration and the validation durations) are left out, so the file only
        // changes when the answers do.
        public Result(Result result) : this(result.ChallengeName, null, result.ExamplePartOne, result.ExamplePartTwo, result.PartOne, result.PartTwo, result.Date)
        {
            PartOneValidation = result.PartOneValidation;
            PartTwoValidation = result.PartTwoValidation;
        }

        public string ChallengeName { get; set; } = challengeName;
        public object? ExamplePartOne { get; set; } = examplePartOne;
        public object? ExamplePartTwo { get; set; } = examplePartTwo;
        public object? PartOne { get; set; } = partOne;
        public object? PartTwo { get; set; } = partTwo;
        /// <summary>Outcome of TaskPartOneValidate, or null if the challenge has no alternative solutions.</summary>
        public string? PartOneValidation { get; set; }
        /// <summary>How long the main solution and each part one alternative took.</summary>
        public string? PartOneValidationDuration { get; set; }
        /// <summary>Outcome of TaskPartTwoValidate, or null if the challenge has no alternative solutions.</summary>
        public string? PartTwoValidation { get; set; }
        /// <summary>How long the main solution and each part two alternative took.</summary>
        public string? PartTwoValidationDuration { get; set; }
        public string Date { get; set; } = date;
        public string? Duration { get; set; } = duration;
    }
}