namespace Challenges.Util;

public interface IChallenge
{
    public Task<object?> TaskPartOne(string input);

    public Task<object?> TaskPartTwo(string input);

    /// <summary>
    /// Optional: alternative solutions for part one. Each result is checked against <see cref="TaskPartOne"/>'s answer,
    /// e.g. <c>public IEnumerable&lt;object?&gt; TaskPartOneValidate(string input) => [SolveWithLoop(input), SolveWithLinq(input)];</c>
    /// </summary>
    public IEnumerable<object?> TaskPartOneValidate(string input) => [];

    /// <summary>Optional: alternative solutions for part two, checked against <see cref="TaskPartTwo"/>'s answer.</summary>
    public IEnumerable<object?> TaskPartTwoValidate(string input) => [];
}
