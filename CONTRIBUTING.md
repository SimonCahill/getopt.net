# Preamble

I hope for this project to become widespread and community-driven.
Originally started because I wanted getopt-like functionality for one of my C# projects,<br >
and all the previously available options were fairly outdated and didn't support newer language features/weren't being maintained.

In this document, I'd like to outline some of my expectations for contributing to getopt.net.

# Development container

The repository includes an Alpine Linux devcontainer with the .NET 8 SDK, Git, OpenSSH and Zsh.
Oh My Zsh uses the `jispwoso` theme with the `git` and `dotnet` plugins enabled.

Install Docker and the VS Code Dev Containers extension, then run **Dev Containers: Reopen in Container**.
The container restores the solution automatically and runs as the non-root `vscode` user.

The .NET SDK restores the .NET Framework 4.6 reference assemblies through NuGet, allowing both library targets to build on Alpine.
The native .NET Framework runtime requires Windows; application execution and tests in this container use .NET 8.

```sh
dotnet build getopt.net/getopt.net.csproj --configuration Release --framework net46 --no-restore
dotnet build getopt.net/getopt.net.csproj --configuration Release --framework net8.0 --no-restore
dotnet test getopt.net.tests/getopt.net.tests.csproj --configuration Release --framework net8.0 --no-restore
```

The host user's `.ssh` directory is mounted read-only at `/home/vscode/.ssh`, including SSH configuration, keys and known hosts.
Create that directory on the host before opening the container. Add new SSH hosts to the host's `known_hosts` file there as needed.
Use `~/.ssh/...` paths in SSH configuration; absolute host-specific paths need to be adjusted to paths available inside the container.
For encrypted keys, load the key into the host SSH agent before opening VS Code; Dev Containers forwards the running agent automatically.
Git operations can then use the repository's SSH remote with the mounted configuration and available credentials.

Oh My Zsh is pinned through `OH_MY_ZSH_COMMIT` in `.devcontainer/Dockerfile`. Update that revision and rebuild the container to upgrade it.

# Code layout and documentation

The library has one token parser and two typed declaration front ends:

| Area | Responsibility |
| --- | --- |
| `getopt.net/GetOpt.cs` | Stateful token consumption, option conventions, command selection, parameter-file expansion and spelling suggestions. |
| `Option`, `MainCommand`, `ArgumentType` | Legacy declarations consumed by the token parser. Short aliases also serve as return values; long options may use larger integer identifiers. |
| `Extensions.cs`, `HelpTextConfig` | Option lookup, short-option string generation and shared help rendering. Typed help supplies alias metadata to omit synthetic identifiers. |
| `CommandOption`, parser exceptions | Legacy result representation and errors. The typed API reads raw string arguments instead of using legacy type inference. |
| `Typed/ParserBuilder`, `CliAttributes`, `CommandLine` | Fluent property selectors and attribute discovery, both producing the same internal declarations. |
| `Typed/ModelDefinition` | Validates model construction, property access and scope uniqueness, then compiles declarations into a reusable schema. |
| `Typed/OptionBinding` | Converts individual values using invariant culture and assigns scalars or copies and appends collections. |
| `Typed/Parser`, `ParserSettings`, `ParseError` | Creates fresh invocation state, adapts token results, checks required option presence and exposes structured input errors. |
| `getopt.net.tests` | Regression coverage for legacy behavior, protected helpers, command scopes and equivalent typed declarations. Fixture documentation identifies intentionally invalid models. |
| `getopt.net.reference.cs`, `getopt.net.reference.vb` | Small legacy-API applications demonstrating help, version output, file reading and command actions. |

A typed parse flows from declarations to a compiled schema, then to a fresh `GetOpt` engine and fresh model instances.
The engine owns a copy of the argument array. Selecting a command changes the active schema, and only that command's model is constructed.
Conversions happen before property assignment so application setter failures are not mistaken for invalid input.
Required option presence is checked for the root and selected command before the completed model is returned.

Public APIs use XML summaries, parameter descriptions, return values and exception contracts.
Internal members describe ownership, validation and parsing invariants; tests describe their scenario and expected behavior.
Keep comments aligned with the actual implementation, especially the legacy parser's mutable input and sentinel-based results.
When changing behavior, update both the relevant XML documentation and the usage examples in `README.md`.

The library project generates XML documentation alongside each target assembly, and the package includes those XML files.
Run `dotnet build getopt.net.sln --configuration Release -p:GenerateDocumentationFile=true` to check documentation across the library, tests and reference applications.
The existing `Doxyfile` recursively reads library source, includes private and internal implementation details, and writes HTML under the ignored `docs/` directory.
Run `doxygen Doxyfile` when Doxygen is installed to generate that reference locally.

## Development and build configuration

The devcontainer's JSON stays declarative: `build` selects the local Dockerfile and limits its build context to `.devcontainer`;
`remoteUser` and `updateRemoteUserUID` keep editor processes and mounted files under the host user's identity;
`init` enables process reaping; `mounts` exposes the host SSH directory read-only; and `postCreateCommand` restores the mounted solution.
VS Code customizations install C# support and select Zsh for integrated terminals. The Dockerfile and `.zshrc` document the image and shell setup inline.

The existing build workflow first checks that the package version differs from the relevant comparison revision,
then restores, builds and tests on Linux, macOS and Windows. The Linux job creates the package consumed by the NuGet publishing job.
Publishing is restricted to pushes to the upstream repository's `master` branch. CodeQL runs separately for static analysis.
VS Code task and launch files provide local build, pack, documentation and reference-application shortcuts; they do not replace the CI commands.

# Reporting Issues

No piece of software is perfect, much less any software I've written.<br >
Bugs and even poor choices on my end may lead to unexpected behaviour.

If you believe to have found a bug, then please create an [Issue](https://github.com/SimonCahill/getopt.net/issues) here on GitHub.

When you create your issue, please be sure to provide some debugging information.

Your issue should look a little like this:

```
**Brief description** (should also be the title!)

My foo isn't baring. 

**Detailled description**

When I add foo to my bar, I get baz.
This issue happens on any Windows machine running .net6 or higher.

**Expected behaviour**
I expect foo + bar == foobar.

**Actual behaviour**

foo + bar == baz

**Minimal, reproducible example**

\```csharp
var foo = "ba";
var bar = "z";

Console.WriteLine(foo + bar);
\```

**Applies to version(s)**

This problem applies to:
 - all versions?
 - a specific version?
 - a range of versions?

```

# Creating pull requests

If you've found an issue with getopt.net or you have added a feature you find useful, which isn't provided, create a fork of getopt.net and add your changes to a <u >feature branch</u>.

A feature branch should look something like this: `feat/name-of-feature-or-fix`.

Before you create a pull request, please ensure all tests pass and create new tests to test your enhancements.
Pull requests failing tests/lacking new tests for new features will be rejected.

All tests can be found in `getopt.net.tests`.

Your pull request should then look something like this:

```
# Bug fix for XXX
OR
# New feature YYY

<describe your bugfix or addition>

# Proposed new version

I propose this bug fix/feature enhancement get the version X.X.X because:
 - reasons
 - and more
 
# Tests modified or added

<add any tests you have modified (with a reason) or any tests you have added>
```

