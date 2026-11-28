namespace Challenges.Util;

public interface IChallenge
{
    public Task<object?> TaskPartOne(string input);

    public Task<object?> TaskPartTwo(string input);

    /// <summary>
    /// Optional: alternative solutions for part one. Each is run and timed separately, and its answer is checked
    /// against <see cref="TaskPartOne"/>'s, e.g.
    /// <c>public IEnumerable&lt;Func&lt;object?&gt;&gt; TaskPartOneValidate(string input) => [() => SolveWithLoop(input), () => SolveWithLinq(input)];</c>
    /// </summary>
    public IEnumerable<Func<object?>> TaskPartOneValidate(string input) => [];

    /// <summary>Optional: alternative solutions for part two, checked against <see cref="TaskPartTwo"/>'s answer.</summary>
    public IEnumerable<Func<object?>> TaskPartTwoValidate(string input) => [];
}
