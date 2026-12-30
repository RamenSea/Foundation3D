# Copies of the project

Only one Unity can open a project folder at a time. To work on two branches at once, or to run tests while the user has the
project open, use a second copy of the project folder.

A Git worktree is a good copy for Unity, with two additions:
- A new worktree has no `Library`, because Git ignores it. Without it, Unity imports all assets again, which can take very long.
  Copy it from the main project.
- Some tools put worktrees inside the project, such as Claude Code in `.claude/worktrees/`. Unity lists all files below the project
  folder, also in hidden and ignored folders and behind links, so copies there can make each script reload take minutes.

Do not share one `Library` between copies with a link, because two Unity processes then write to the same files.

## The folder for copies

Put all copies in one folder beside the project, with the name of the project and `Workspace`:

```
Games/
  MyGame/                the main project, which the user opens
  MyGameWorkspace/
    fix-jump/            one branch, with the name of the branch
    tmp-fix-jump/        a copy for one test run
```

- Do not put a copy inside a Unity project, directly beside other projects, or in a folder that a cloud service syncs.
- Write the path of the folder in `AGENTS.md`, outside the Foundation3D section, so that each agent uses the same one.
- If your tool makes the worktrees, set its folder to this one. In the Claude desktop app, the user sets it in Settings > Claude Code >
  Worktree location. For another tool without such a setting, make the worktree with Git and start the agent in it.
- A local package with a relative path in `Packages/manifest.json`, such as `file:../../MyPackage`, does not resolve in a copy, because
  the copy is one folder deeper. Use a Git URL with a tag, or put the package inside the repository.

## Make a copy for a branch

First look in the folder for a copy of the branch, and use it if it is there. Otherwise, run this in the main project, with the name
of the main branch in place of `main`:

```
name=fix-jump
copy="../$(basename "$PWD")Workspace/$name"
git fetch origin
git worktree add --no-track -b "$name" "$copy" origin/main
cp -Rc Library "$copy/Library"
(cd "$copy/Library" && rm -rf Bee BurstCache BuildCache ScriptAssemblies)
```

- `cp -Rc` is for macOS. It takes seconds and almost no space, because both copies share the data on the disk until one changes
  it. This needs an APFS disk, and both folders on the same volume. On Linux, use `cp -R --reflink=auto`. On Windows, use
  `robocopy Library <copy>\Library /E`, which makes a full copy.
- Close Unity in the main project before you copy its `Library`, because a file can otherwise be half written. If the user has it
  open, do not close it: ask, or copy the `Library` of a different copy that is closed.
- The four deleted folders contain results for the path of the old project. Unity makes them again when it compiles.
- Copy ignored files that the game needs, such as a local settings file, by hand.
- If the Unity project is in a subfolder of the repository, `Library` is in that subfolder in both places.
- If the repository has submodules, make a full clone from the remote in place of the worktree, because Git does not fully support
  worktrees with submodules. Then copy `Library` in the same way.
- Two worktrees cannot have the same branch. They share the stash, so do not use `git stash` in one: commit on the branch.

## Run tests while a copy is open

If Unity is open in the copy, or a failed run must not damage its `Library`, make a copy for one run and delete it after the run. In
the main project:

```
cp -Rc ../MyGameWorkspace/fix-jump ../MyGameWorkspace/tmp-fix-jump
rm -rf ../MyGameWorkspace/tmp-fix-jump/.git ../MyGameWorkspace/tmp-fix-jump/Temp
```

To test the main project while the user has it open, use `cp -Rc . ../MyGameWorkspace/tmp-main` in the same way.

- Always delete `.git` in this copy. In a worktree it is a file that points to the original, so a Git command in the copy
  changes the index of the original.
- Do not edit code there. If Unity makes a `.meta` file for a new file, copy it back to the branch, because the file otherwise gets a
  different GUID.
- If Unity reports a damaged `Library` in a copy, delete the `Library` of that copy, and let Unity import again.

## Limits on one computer

- Each Unity needs memory for a full project. If the user or the project has no limit or queue, run one batch Unity at a time.
- All copies have the same company and product name, so they share `PlayerPrefs` and `Application.persistentDataPath`. Two that play at the
  same time can change each other's saves. A test that saves must use its own folder and keys.
- Do not change the same scene or prefab in two copies, because Git cannot merge them reliably.
- For the players of one multiplayer game, use the package Multiplayer Play Mode of Unity, not copies of the project.

## Delete a copy

The agent that made a copy deletes it when its branch is merged or given up. Delete a copy for one run directly after the run.

1. Make sure that no Unity has the copy open.
2. In the copy, make sure that `git status` shows no changes and that all commits are on the remote.
3. Look for ignored files that somebody needs, such as builds or local settings, because `git worktree remove` deletes them without a
   warning.
4. In the main project, run `git worktree remove <copy>`, and then `git branch -D <branch>`. Do not use `--force` or `rm -rf`. Delete a full
   clone as a folder, after you also looked for a stash in it.

Do not delete a copy that you did not make. If old copies are left, list them for the user with the results of these checks, and ask.
On macOS, `du` shows more space than a deletion frees, because copies share data.
