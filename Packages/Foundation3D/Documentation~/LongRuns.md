# Long runs

These rules are for an AI agent.

A run is long if it takes more than about 10 minutes in total. There are two kinds:
- **A study** answers a question about the design or trains an AI, such as bot matches for the balance, or a recorded
  playthrough to improve a level. It can take hours or days. Set its limit yourself, with no permission. It is a task of its
  own, so no pull request waits for it.
- **A search for faults** tries many situations to find unknown faults of a change. It has a strict limit, because it always
  finds one more, rarer fault. Many runs to find out if a change has faults are a search, whatever you call them.

Two cases are neither kind:
- One planned proof of a change, such as a performance measurement, is a part of its pull request.
- If the user asked you to fix a known fault that is hard to repeat, set the limit yourself, as for a study. If it does not
  occur before the limit, say so, and do not call it fixed. This is not for faults that your own search found.

## Each run

1. Write the question, the decision that depends on it, the estimated time and the limit. Look for a cheaper answer first: read
   the code for this kind of fault, or write a test in plain C# for a calculation. If the run compares a value with a limit,
   choose the limit now, from what a player notices. Do not change it later only to make a result pass. If the user can answer
   it with a few minutes of play, ask, but do not wait.
2. Try the setup with one short case. This shows only that the setup works. If a Unity test does the run, set its `Timeout`
   above your limit. For a run of hours, use a copy of the project, so that the user can open the game.
3. Run it in the background. Do not end your turn unless something wakes you for the checks in step 5 and at the end of the run,
   such as a reminder and a background task of your tool. Give it a time limit that stops it, because a run that hangs has no
   end. Run it faster than real time and without rendering, if the result stays the same and you need no video.
4. Save each result, or a checkpoint of the training, when it is ready, so that a stop does not lose the run.
5. Look at the first results after a few minutes, and then from time to time. Stop early if the run is broken or no longer
   improves.
6. Read the results, and write down the numbers and your decision next to the question.

## A search for faults

A serious fault is a crash, a lost or wrong save, a cheat, a security fault such as access to the data or the device of another
person, a player who cannot continue, or two players with different game states that do not correct themselves.

- Most changes need no search, because their fast tests are enough. Do one only if the fault depends on timing, a network or
  many combinations, fast tests cannot cover these, and the fault would be serious for the player.
- If no player can reach the code yet, test only the main cases. Write in the pull request and in the design file that the
  search is still to do. Without a design file, write it in `AGENTS.md`, outside the Foundation3D section. The change that lets
  players reach the code does the search and removes the note.
- The limit for one change is 1 hour by the clock and 2 rounds, with all sessions, pull requests and review agents together,
  unless the user set a different limit in the task or in `AGENTS.md`. Repeats after a fix count too. The time to write a fix
  does not. The code review of the pull request policy is not a search: it has its own limit, and it also reviews the fixes of
  the search. A review agent that runs situations to find faults does a search. A round runs the planned situations one time. If
  the first round found a fault that a player easily notices, do the second.
- Write the time and the rounds that you used in the pull request. Until there is one, write them where other sessions can read
  them, such as the design file. Before you start, read what other sessions and pull requests of this change used.
- Give each repeat its own seed and delay, and save them, so that you can repeat a failure.
- Fix each serious fault of your change, also a rare one, and each other fault that a player can meet in normal play. Judge how
  often the player meets it, not how often the test does. List the others in the pull request. A review does not ask for a fix
  of these others.
- After a fix, repeat the case that failed and the cases that the fix can affect, not all others. For a fault in about 1 of N
  runs, 3 x N clean runs show with good confidence that it is gone. If that takes too long, make the fault occur more often in a
  smaller test, or report how many clean runs you have.
- When the search ends, at the limit or before, tell the user what the last round found. If it still found faults that a player
  easily notices, more of them are probable, so the change is not ready. Give the scene to play. Ask if it is good enough or how
  much more time it is worth. Until the answer, handle it like an open serious fault, as below.
- After the limit, only prove your fixes, in at most 30 more minutes. A serious fault without this proof is still open. Report a
  new fault that you see then, and start no new round for it.
- If a serious fault of your change is still open then, stop. Write it at the top of the pull request with how often it occurs
  and how to repeat it. Do not merge, whatever the merge policy says, until the user accepts it. If the project has the label
  `needs-person`, add it. Go on with other work. Report an old fault separately, because it does not block the merge.
- If people outside the team can read the repository, do not write there how to repeat a security fault or a cheat. Write only that
  a serious fault is open, and give the details to the user directly.
- Add a fast test for each fault, if one can find it.
