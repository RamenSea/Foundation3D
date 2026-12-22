# Foundation3D repository

These rules are for work on this repository. The guide for games that use the package is
`Packages/Foundation3D/Documentation~/AgentGuide.md`.

## Release a version

A game installs the package by a git tag, such as `...Foundation3D.git?path=/Packages/Foundation3D#0.5.0`. A version that has no
tag can not be installed, and the links in the agent guide do not work.

Before the merge, in the pull request that has the change:
1. Set the new version in `Packages/Foundation3D/package.json`, and in the two places in `README.md`: the current version and the
   install line.
2. Add a `V <version>` section at the top of `Docs/v0/CHANGELOG.md`. Start a breaking change with "Breaking:".

After the merge:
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
