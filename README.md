# AoC C# Challenge runner

This project is a C# Runner for AoC Challenges see: https://adventofcode.com/

How do you run this project?

Start by creating a Y20XX folder (in \Challenges\Challenge copy Y0 for ease) for the Adevent of Code challenges you would like to attempt. 

Adevnt Of Code is 2014 (the start of AoC) and after is supported, by default you can run the specific day (Today) or All challenges by running either of the Command Line projects, these can easily be amended to run other challenges if you desire.

For Each Day, Create a DayXX folder, a DayXX.cs, data.input files.

See Y2010 as an example of the format.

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
