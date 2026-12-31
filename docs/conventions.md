# Conventions
This repository follows the shared [conventions](https://github.com/TomMaple/.github/blob/main/conventions.md) of the `Maple.*`
repositories and the [contributing guide](https://github.com/TomMaple/.github/blob/main/CONTRIBUTING.md). This file has only what is specific to this repository,
and wins over both; a shared rule is changed there, not here.

## Git
1. Required checks: `native-aot`, `newer-sdk` and `reference` too. On a pull request without code changes (e.g., only
   `docs/`) the first two are skipped, which counts as passed. `reference` checks the reference pages on every pull request, also on
   one that changes only the documentation.
1. `build`, `native-aot`, *Draft release* and *Publish* build with the latest .NET 10 SDK, installed in a folder of its own, so that a
   newer SDK of the runner does not build instead. An older one can report more: 10.0.115 gives a warning (CS1734) for
   each `<paramref>` that names the receiver of an extension block, and 10.0.405 does not.
1. `newer-sdk` builds and tests with the .NET SDK after the one of `build` (now .NET 11), because consumers may compile
   against the package with a newer compiler.
1. `native-aot` publishes the Native AOT test application (`tests/Maple.Result.Extensions.HttpClient.Tests.Aot`) and runs
   it: a trim or AOT warning, or a scenario that fails, fails the job.
1. The runtime dependencies are `Maple.Result`, `Maple.Result.Extensions.Resilience.Abstractions` and
   `Microsoft.Extensions.Http`. The major version of the last one is the version of .NET, so Dependabot does not propose it.

## C#
1. Source code
	* Method names are verbs or start with a verb (e.g., `CreateError`, `GetDefaultCategory`, `TryGetHttpStatusCode`);
	  nouns are for constants, fields and properties.
	* A folder of `src/Maple.Result.Extensions.HttpClient` is a namespace (e.g., `Options` is
	  `Maple.Results.Extensions.HttpClient.Options`), and the tests mirror both. The root has the extension methods and the types
	  that callers use with them. The public types are only in the root, in `Options` (the settings) and in
	  `ErrorExtensions` (the extension items); the types of the other folders are internal.
	* `AddMapleResult` is in the namespace `Microsoft.Extensions.DependencyInjection`, the namespace of the other extension
	  methods of `IHttpClientBuilder`.
	* The library has no reflection of its own: problem details are read with `JsonDocument`, and the types of the caller
	  through `JsonSerializerOptions.GetTypeInfo`.
	* A value of a response is untrusted and never throws: what cannot be read is dropped, or stays a raw member of the error
	  when the options name it, and the error keeps what the status code gives it. Only an invalid argument of the caller
	  is rejected with an exception.
	* Formatting: the rules are in `.editorconfig` and in the shared conventions. The job `build` checks them in three steps,
	  which also run before opening a pull request:

	  | Command | Checks |
	  | --- | --- |
	  | `dotnet format --verify-no-changes` | Indentation, spaces, `using` directives and the code style rules of .NET |
	  | `python .github/scripts/check_formatting.py` | What no tool knows: lines up to 160 characters; `&&`, `\|\|`, a `??` chain and `?? throw` at the start of a line; the `=>` of a method on a new line; no empty line before the `return` of a block of two one-line statements; no `(await …).Member`; in `src`, simple arguments and initializer values |
	  | `dotnet jb cleanupcode` (see below) | What ReSharper applies: the wrapping (e.g., one operand of `?:` per line), and the empty line after a statement that spans several lines |

	  ReSharper reformats the files, so commit first and look at the difference. Its version is in `.config/dotnet-tools.json`;
	  `dotnet tool restore` installs it:

	  ```shell
	  dotnet jb cleanupcode Maple.Result.Extensions.HttpClient.slnx --profile="Built-in: Reformat Code" --include="**/*.cs"
	  ```

	  The profile is *Reformat Code*, not *Full Cleanup*, which reorders the members against the shared conventions.
	* Left to the review, as no step checks them: the chained calls in `src`, the empty line before the control-flow statement
	  of a longer block and after the guards, and the regions with the order of the members.
1. Tests
	* One unit test project, `tests/Maple.Result.Extensions.HttpClient.Tests.Unit`, and the Native AOT test application,
	  `tests/Maple.Result.Extensions.HttpClient.Tests.Aot`: a console application without a test framework that runs the
	  public API as a published Native AOT binary (CI runs it; `dotnet run` runs it without AOT). A new public member
	  that needs metadata or reflection gets a scenario there.
	* Each step is asserted explicitly, without the null-forgiving operator `!`: e.g., `result.Error.ShouldNotBeNull()`
	  before `result.Error.Category.ShouldBe(…)`.
	* The `TimeProvider` of a test that depends on the time is `FakeTimeProvider`, which a test moves.

## Compatibility
1. These are a contract with other packages and with other .NET processes that read a serialized error, and never change:
	* the types and titles of the errors of `HttpClientErrors`;
	* the extension items `HttpResponseStatus`, `HttpRequestFailure` and `ExceptionInfo`: the full names of their types, which a
	  serializer writes, and the texts that their `Write` returns. A new member of a text is an addition, and `TryRead` ignores
	  one that it does not know.
1. The status mapping and the reading of problem details follow the
   [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md) of the core; a
   change of the format is made there first.
1. `dotnet pack` validates the package, and once 3.0.0 is published, also its public API against the baseline version (see
   [Releasing](releasing.md#package-validation)).

## Documentation
1. The migration guide is [Migrating from 0.12 to 3.0](migration-v0.12-to-v3.md).

## Not used, and why
1. A lock file for the Native AOT test application, for the same reason as for the library (see the shared conventions):
   `PublishAot` adds packages in the version of the installed runtime.
