# Long runs

A long run takes more than about 10 minutes in total, with its repeats.
- **A study** answers a question about the design or trains an AI, such as bot matches for the balance, or playthroughs whose
  logs you review. It can take hours or days. Set its limit yourself, without permission. No pull request waits for it.
- **A search for faults** tries many situations to find unknown faults of a change. It always finds one more, rarer fault, so it
  has the limit below. Tests that attack your change, and agents that run situations for you, are a search too. The code review
  of the pull request policy is not: it has its own limit, and it also reviews the fixes of a search.

For one planned measurement, or to repeat a known fault that the user asked you to fix, set a limit yourself. If you
cannot make the fault occur before the limit, do not call it fixed.

## Each run

1. Write down the question, what you will do for each answer, and the limit. If you can answer it by reading the code or with a
   test in plain C#, do that in place of the run. If you compare a value with a limit, choose that limit now, and do not move it
   later to make a result pass.
2. Try one short case up to its saved result. In a Unity test, set `Timeout` above your limit, because Unity stops a test after
   180 seconds without it. For a run of hours, use a copy of the project, as `ProjectCopies.md` says, so
   that the user can open the game.
3. Run it in the background, with a time limit that stops it. Run it faster than real time and without rendering, if the result
   stays the same.
4. Save each result or checkpoint when it is ready, with its seed, so that a stop does not lose the run.
5. Read the first results after a few minutes, and stop if the run is broken or no longer improves. Do not end your turn unless
   you are sure that something wakes you for this and at the end.
6. Write the numbers and your decision next to the question.

## A search for faults

A serious fault is a crash, a lost or wrong save, a cheat, access to the data or the device of another person, a player who
cannot continue, or two players whose game states stay different.

- Most changes need no search. Do one only if players can reach the code, and a serious fault can depend on timing, a network or
  many combinations that fast tests cannot cover. If players cannot reach the code yet, test its main cases, and write in the
  pull request that the search is not done. The change that lets players reach the code does it.
- The limit for one change is 1 hour of run time and 2 rounds, with repeats after fixes, unless the user set a different one. A
  round is one pass over all situations that you planned. Do the second round only if the first found a fault that you fixed.
  Give each agent that you start its part of the limit, and write the time that you used in the pull request.
- Fix the serious faults of your change, and the faults that a player meets in normal play. List the others in the pull request
  as not fixed, with the reason.
- After a fix, repeat only the case that failed and the cases that the fix can affect. These repeats are not a round. A fault in
  about 1 of N runs needs about 3 x N clean runs. If that takes too long, report how many you have. To prove the fix of a
  serious fault, you can go over the limit by at most 30 minutes, but not over a limit that the user set.
- At the limit, stop, and tell the user what the last round found. Do not start one more round to confirm that nothing is left.
- If a serious fault of your change is open or its fix is not proven, do not merge, whatever the merge policy says, until the
  user accepts it. Write it at the top of the pull request. For a security fault or a cheat in a repository that people outside
  the team can read, write there only that a serious fault is open, and give the details only to the user.
