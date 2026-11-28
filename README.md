# AoC C# Challenge runner

This project is a C# Runner for AoC Challenges see: https://adventofcode.com/

How do you run this project?

The quickest way to set up a day is `dotnet run --project FetchInputs -- 2023/5 --scaffold`, which creates `\Challenges\Challenge\Y2023\Day05` with a `Day05.cs` (named after the puzzle) and its `data.input` (see [Downloading every input at once](#downloading-every-input-at-once)).

To set one up by hand, create a `Y20XX\DayXX` folder in `\Challenges\Challenge` containing a `DayXX.cs` and a `data.input` file. See Y2010 as an example of the format.

Advent of Code 2015 (the first year) onwards is supported. By default you can run the specific day (RunToday), this year (RunThisYear) or all challenges (RunAll) by running one of the command line projects; these can easily be amended to run other challenges if you desire.

Implement your challenge and run, then submit the result.

<hr/>

## Migrating from my fork?

start by merging migration-start into your repo. This is most likely able to keep your side.

After you can pull any changes from main. This repo only changes core functionality so unless you change that it should work as expected.
<hr/>

## Auto-downloading puzzle inputs

If a day's `data.input` is missing or empty, the runner downloads it from adventofcode.com and saves it to `Challenges\Challenge\Y20XX\DayXX\data.input` (so it's only fetched once, and gets embedded on the next build).

It needs your AoC session cookie:

1. Log in to https://adventofcode.com, open dev tools → Application/Storage → Cookies, and copy the `session` value.
2. Either set the `AOC_SESSION` environment variable, or paste it into a `.aoc-session` file in the repo root (this file is git-ignored).

Optionally include your contact details (e.g. your repo URL or email) in the User-Agent, as AoC asks automated tools to do: set `AOC_USER_AGENT`, or put the text in a `.aoc-user-agent` file in the repo root (also git-ignored). Inputs aren't requested before a puzzle unlocks (midnight US Eastern).

Note: the AoC author asks that puzzle inputs aren't committed to public repositories.

### Downloading every input at once

The runner only fetches inputs for days that have a `DayXX.cs`. To grab inputs for days you haven't started, run the `FetchInputs` project:

```
dotnet run --project FetchInputs                       # every year from 2015 to now
dotnet run --project FetchInputs -- 2023               # one year
dotnet run --project FetchInputs -- 2015-2018 2022     # a range plus a year
dotnet run --project FetchInputs -- 2023/5             # one day
dotnet run --project FetchInputs -- 2023/1-5 2024/10   # a range of days plus a day
dotnet run --project FetchInputs -- --scaffold         # also create an empty DayXX.cs (named after the puzzle) for each day
dotnet run --project FetchInputs -- 2023/5 --scaffold  # set up a single day
```

It skips days that already have an input, waits a second between requests, and stops if several downloads fail in a row (usually an expired session token). Rebuild afterwards so the new inputs are embedded.
