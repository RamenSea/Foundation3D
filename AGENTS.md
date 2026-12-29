# Foundation3D repository

These rules are for work on this repository. The guide for games that use the package is
`Packages/Foundation3D/Documentation~/AgentGuide.md`.

## Purpose

This repository is a shared library for Unity games, and part of the setup that lets agents work on those games. It has two products:

- **Common game systems:** code that many games can use, such as contexts, recyclers, saved values, random numbers and test helpers.
  Public code with no use in this repository can be normal, because the games use it.
- **Agent setup for games:** the guides in `Documentation~/` and `Packages/Foundation3D/README.md`, and the menu
  `Install Agent Guide`, which writes `AgentGuide.md` into the `AGENTS.md` of a game and adds a project for tests without Unity.
  Agents in games follow these texts, so a wrong or unclear sentence there is a fault in the product. If a change to a system
  makes a guide wrong, correct the guide in the same pull request.

## Commands

- All checks for the code that needs no Unity: `./DotNet/check.sh`. It checks the format of the C# files, but not inside `#if` parts for
  Unity, builds with the lint and type rules, runs the tests, looks for missing and unused `.meta` files, and runs the test project
  of `Documentation~/` in a temporary game.
  It uses the .NET 10 SDK, or on macOS the one inside an installed Unity 7.
- It does not compile the code that uses Unity. For a change to such code, run the Edit mode and Play mode tests in Unity too.
  If you can not, say in the pull request that they did not run.

## Layout

All in `Packages/Foundation3D`, except the last line:
- `Foundation/`: plain C# with no Unity references, also for servers.
- `Foundation3D/`: the code that uses Unity.
- `Foundation3DTesting/`: helpers for the Play mode tests of games. Games use them, so they are public API.
- `Documentation~/`: files for games. Rules for this repository do not belong there.
- `DotNet/`: builds and tests `Foundation`, and the editor code that has no Unity references, without Unity.
  Put a new test of `Foundation` in `Foundation3DTests/Foundation/`, and a test of this editor code in
  `Foundation3DEditorTests/AgentGuide/`. `DotNet/` does not run a test from another folder.

## Critical behavior

- An update must not break a game with no warning. A change to the public API that breaks code is a breaking change in the changelog.
- Saved data and serialized fields of games stay readable, such as those of `KeyStoreService` and `SerializableUuid`.
- `PredictableRandom` gives the same numbers for the same seed on each platform and in each version.
- A context disposes its services in reverse order, and disposes the others when one throws.
- A recycler never gives out a destroyed object, or one that is in use. An addressable recycler releases each asset that it loaded.
- `Install Agent Guide` does not change the text of a game outside its section, and does not replace files that belong to the game.

## Code structure

- Before you write a helper, a constant or a rule, search the full project for one, because copies of one rule become different.
  Share it only if the copies must change together.
- Put code that does not need Unity in `Foundation`, because servers and the tests without Unity can then use it.
- Split a unit when its parts change for different reasons, not because it is long.
- Keep rules and calculations apart from input and output. Give them the time, random values and loaded data, so that a test can run
  them alone.
- Add an interface only for a second implementation, a stand-in in a test, an outside service that you will probably swap, or a
  border to the engine, a network or a file system. Other layers only make the code more difficult to follow.

## Code style

- Before you write code, read two or three places that do a similar task. Use the same names, helpers and error handling.
  Do not copy a workaround.
- Use the format and the names of `.editorconfig`. Keep the old names of public members, serialized fields and constants, because games
  and saved scenes use them.
- Check data at the border and trust the types inside. Do not hide missing data with a default value, because the error then appears
  far from its cause.
- Do not add an option, a wrapper or a path for old versions that nobody asked for.

## Languages and frameworks

C#
- Before you write or review C#, read `Docs/guides/languages/csharp/README.md`.
- Use C# 14 and .NET 10, the versions of Unity 7. A test compiles in Unity with NUnit 3.5, so do not use newer asserts.
- To mark a reference that can be null, add `#nullable enable` to the file, because Unity compiles without it otherwise.

Unity
- Before you write or review code that uses Unity, read `### Unity rules` in
  `Packages/Foundation3D/Documentation~/AgentGuide.md`, and `UnityTraps.md` next to it. They are for games: use the rules for code, and
  skip the steps for a game and the rules for slow tests. If one of them disagrees with this file, this file wins.
- Compare a Unity object with `== null` as its Unity type. `?.`, `??` and `is null` do not see a destroyed object. Behind an
  interface, `object` or a `T` with no Unity constraint, `== null` does not see it either: use
  `x == null || x is UnityEngine.Object o && o == null`. Use `?.` and `??` for plain C# objects.
- When you rename a serialized field, add `[FormerlySerializedAs]`, because games lose the saved value otherwise. `Foundation` can
  not use it, so do not rename a serialized field there, such as those of `PredictableRandom.State`.
- Move or rename a file together with its `.meta` file, because games lose their references otherwise.

## Tests

- Name the realistic fault that makes a test fail. If you cannot, do not write the test. For example, do not test a constant, a type,
  the framework or only a call to a mock.
- For a bug, first write a test that fails for the correct reason. Otherwise you do not know that the test finds the bug.
- Do not skip or weaken a test, or move it out of `check.sh` or the normal Unity test run, to get a green result,
  because the fault then stays in the product.
- Replace only the border of the system, such as the clock, because a test of replaced code proves nothing about the real code.
- Do not write a slow test, because it delays each later pull request. Slow means more than about 10 seconds, without the build or a
  startup that other tests share. Measure the time, and first try to make the test fast. If all new tests of a change add more than
  about 30 seconds, make them faster or join cases.
- A slow test is a very rare exception: a person asked for it, or no fast test can protect a critical behavior. Give the reason in the
  pull request. Keep the test out of `check.sh` and the normal Unity test run, and write its command under `## Commands`. Move an old
  test out only if a person agrees. Run it when you work on that behavior. A merge does not wait for it, but correct a fault of your
  change that it found. A review does not ask for one.

## Comments

- Write few comments: a short summary of what a class or function does, only if its name and types do not say it, or an overview of a
  complex solution. Do not justify code in a comment, because comments become old.
- Describe only what the code does now. Never refer to old, changed or removed behavior, because the reader sees only the current code.
  When your change makes a comment untrue, first make sure that you intended the new behavior. Then correct or delete the comment.
- Text that a tool needs is permitted. So is a label in a config file for a rule code or a setting whose name does not show what it
  does, and the short reason on a suppression of a lint rule or a compiler check. Before you suppress one, try to correct the code.
  The reason says why the rule is wrong for this line. If the rule is right, `## Workarounds` applies.
- A comment that explains strange code, also as part of a summary, is a very rare exception. Assume that your case is not one, because
  a reason is always easy to find. It is permitted only for a workaround for a fault outside the project, with all that `## Workarounds`
  requires. Name it in the description of the pull request.

## Workarounds

- A workaround is code that hides a problem in place of a correction where the problem starts. Examples are a delay, a retry, a cast, a
  broad `catch` or a condition for one case. A true rule of the product is not a workaround: give it a name, and test it.
- Do not add one, because the next agent copies it. Find where the problem starts, and correct it there, also when it is more work.
  Prefer a design in which the problem cannot occur.
- If your task touches an existing workaround, do not extend it. Find the real problem, and tell the person the better solution.
- If the cause is outside the project, such as a bug in Unity, keep the workaround in one place. Give it a link to the cause, the
  condition to remove it and a test.

## Other rules

- When a person corrects a mistake that can occur again, add a type, a lint rule or a test that finds it, because a check is more
  reliable than a sentence. If that is not small, propose it separately.
- Lint rules are errors in `DotNet/.globalconfig`, and compiler warnings are errors in `DotNet/Directory.Build.props`. Do not put a
  rule with the level error in `.editorconfig`, because it can stop the compile in Unity.
- After a change to a rule, a banned call, `DotNet/Directory.Build.props` or `DotNet/check.sh`, make an error on purpose that the
  changed part must find, and see that `check.sh` fails, because a wrong name gives no message.
- If `.editorconfig` turns a rule off for one file, this hides an old problem, and also each new problem of that rule in that file.
  When you correct the file, delete the line. Do not add a line.

## Definition of done

- `./DotNet/check.sh` passes.
- For a change to code that uses Unity, the tests in Unity pass, and you used the change in a scene.
- The changelog has a line for the change.
- The pull request shows the proof and says what you did not check.

## Versions

Change the version only for a release, not in each pull request. A release can hold many pull requests.

In a normal pull request:
- Do not change the version in `Packages/Foundation3D/package.json` or `README.md`, and do not make a tag.
- Add a line for the change to the `Unreleased` section at the top of `Docs/v0/CHANGELOG.md`. Make the section if it is not there.
  Start a breaking change with "Breaking:".

## Release a version

A game installs the package by a git tag, such as `...Foundation3D.git?path=/Packages/Foundation3D#0.5.0`. A version that has no
tag can not be installed, and the links in the agent guide do not work.

Release only when the user asks for it. Make one pull request for the release:
1. Set the new version in `Packages/Foundation3D/package.json`, and in the two places in `README.md`: the current version and the
   install line.
2. In `Docs/v0/CHANGELOG.md`, rename the `Unreleased` section to `V <version>`.

After the merge of that pull request:
1. Make sure that all pull requests for this version are in `v0` and that the tests pass.
2. Ask the user before you tag, unless they already told you to release this version.
3. Tag the commit of the release pull request on `v0`. The tag name is the version only, with no `v`, and it must be the same as in `package.json`:
   ```
   git fetch origin v0
   git show origin/v0:Packages/Foundation3D/package.json | grep '"version"'
   git tag 0.5.0 origin/v0
   git push origin refs/tags/0.5.0
   ```
4. Check it with `git ls-remote --tags origin 0.5.0`.
5. Make a GitHub release for the tag, with the title `V 0.5.0` and the changelog section as its text.

- Do not move or delete a tag that is pushed. Games can use it already. Make a new version for a fix.
- A cloud agent can not push a tag or make a release, because it gets error 403. Push the tag from the user's computer, if the user
  agrees. For the release, give the user the link `https://github.com/RamenSea/Foundation3D/releases/new?tag=<version>`.

## Pull request policy

When the work on a pull request is done, first do the review policy, and then the merge policy. If the text below does not explain the value of a setting, ask the person, and do not merge without their approval. Only a person changes these settings:

- review-policy: `normal`
- security-review-policy: `required`
- review-again-level: `medium`
- max-reviews: `5`
- merge-policy: `always-human-required`
- merge-method: `squash`
- agent-merge-exceptions: `default`

### Review policy

- **`normal`:** the first round is a `review` of the full pull request. Each later round is a `review` of the changes since the last reviewed commit.
- **`required`:** each round also reviews security. Run `review-deep --only security`, unless a `review-deep` in the same round already contains this pass. The first round looks at the full pull request, and each later round at the changes since the last reviewed commit. This applies to each `review-policy`, also to `none`.

1. Run each round with separate agents that did not write the change. For `review-deep`, use one agent for each pass. For `review`, use the severity table of `review-deep`. Post the report on the pull request, with the commit that it reviewed.
   Tell each review agent, and each agent that judges the issues, to read `## Purpose` first.
   The skills are not in this repository: read `skills/review-deep/SKILL.md` and `skills/review/SKILL.md` of AgentFoundation at the commit in `## AgentFoundation`.
2. Fix all real issues, except old ones that the change did not cause. Report the old ones in the pull request, because they do not block the merge.
3. Do a new round if a pass is INCOMPLETE, or if you fixed an issue of the level in `review-again-level` or higher (critical, high, medium, low, nit). Do one also if a later commit does more than fix issues or merge the main branch without a conflict. In the new round, repeat each INCOMPLETE pass on its full target.
4. The review passes when no new round is necessary and no issue that you must fix is open. If it does not pass within `max-reviews` rounds, with the first round included, stop. Add the label `needs-person` and report what is still open and which fixes nobody reviewed.
5. If you cannot start other agents, do the first round yourself and fix the issues. Then stop, add the label `needs-person` and report that no separate agent reviewed the change.

### Merge policy

A pull request is ready when all of these are true:

- The review passes, or a person accepted its open result, or the settings ask for no review.
- The "Definition of done" is met, and the proof shows the requested behavior.
- All checks pass on the last commit, and no request from a person is open.

Who approves the merge of a ready pull request:

- **`always-human-required`:** a person approves each merge.

If a person must approve, or if a person or the agent that coordinates the work told you not to merge, tell the person that the pull request is ready. Wait for the label `ready-to-merge` or a message, not an approval on the Git host. An agent never adds this label. A yes to start the work is not this approval. After the approval, merge if the pull request is still ready. If a commit after the approval does more than merge the main branch without a conflict, remove the label and ask again.

How to merge a pull request into the main branch:

- **`squash`:** use a squash merge, so that each pull request becomes one commit on the main branch.

### Agent merge exceptions

This list applies only if `merge-policy` lets agents merge. A person still approves the merge if the pull request:

- contains something that "Ask first" lists, or its merge starts it, such as a release.
- changes this policy or "Ask first", or makes a check, a review or the "Definition of done" less strict, because an agent must not extend its own permission.
- is an experiment or has the label `experimental`. Add the label to an experiment. Only a person removes it.
- **`default`:** is one of several iterations on something that a person still judges, changes a rule or a step in an agent file, a skill or a document that they link to, or contains a database migration or a different change to stored data that a revert does not undo.

## Ask first

- A release, a tag or a new version number.
- A change to the public API that breaks games, or to the format of saved data or serialized fields.
- A new dependency of the package, because each game must then install it.

## AgentFoundation

This project uses version 3 of [AgentFoundation](https://github.com/RamenSea/AgentFoundation), commit `c81ff5c0d95b562e46ed373b1d9e41d31b33d668`. When a person asks for an update,
follow `UPDATING.md` in that repository. When they ask for a full review, follow step 4 of its `GETTING_STARTED.md`.
