# Foundation3D repository

These rules are for work on this repository. The guide for games that use the package is
`Packages/Foundation3D/Documentation~/AgentGuide.md`.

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
3. Tag the merge commit on `v0`. The tag name is the version only, with no `v`, and it must be the same as in `package.json`:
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
