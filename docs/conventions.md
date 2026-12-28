# Conventions
This repository follows the shared [conventions](https://github.com/TomMaple/.github/blob/main/conventions.md) of the `Maple.*`
repositories and the [contributing guide](https://github.com/TomMaple/.github/blob/main/CONTRIBUTING.md). This file has only what is specific to this repository,
and wins over both; a shared rule is changed there, not here.

## Git
1. Required checks: `reference` too, which checks the reference pages on every pull request, also on one that changes
   only the documentation.
1. `build` also publishes the Native AOT test application (`tests/Maple.Result.Extensions.HttpClient.Tests.Aot`) and runs
   it: a trim or AOT warning, or a scenario that fails, fails the job.
1. The runtime dependencies are `Maple.Result`, `Maple.Result.Extensions.Resilience.Abstractions` and
   `Microsoft.Extensions.Http`. The major version of the last one is the version of .NET, so Dependabot does not propose it.

## C#
1. Source code
	* Method names are verbs or start with a verb (e.g., `CreateError`, `GetDefaultCategory`, `TryGetHttpStatusCode`);
	  nouns are for constants, fields and properties.
	* `AddMapleResult` is in the namespace `Microsoft.Extensions.DependencyInjection`, the namespace of the other extension
	  methods of `IHttpClientBuilder`; every other public type is in `Maple.Results.Extensions.HttpClient`.
	* A folder of `src/Maple.Result.Extensions.HttpClient` is a namespace of internal types (e.g., `Headers` is
	  `Maple.Results.Extensions.HttpClient.Headers`), except `Options` and `ErrorExtensions`, which only group files: their
	  types are public, so they are in `Maple.Results.Extensions.HttpClient`. The root of the project has the entry points
	  and the types that callers use with them. The tests mirror the folders, and their namespaces follow them.
	* The library has no reflection of its own: problem details are read with `JsonDocument`, and the types of the caller
	  through `JsonSerializerOptions.GetTypeInfo`.
	* A value of a response is untrusted and never throws: what cannot be read is dropped, or stays a raw member of the error
	  when the options name it, and the error keeps what the status code gives it. Only an invalid argument of the caller
	  is rejected with an exception.
1. Tests
	* One unit test project, `tests/Maple.Result.Extensions.HttpClient.Tests.Unit`, and the Native AOT test application,
	  `tests/Maple.Result.Extensions.HttpClient.Tests.Aot`: a console application without a test framework that runs the
	  public API as a published Native AOT binary (CI runs it; `dotnet run` runs it without AOT). A new public member
	  that needs metadata or reflection gets a scenario there.
	* Formatting of tests: a chain of two or more calls goes one call per line, with the receiver on its own line; any
	  other statement stays on one line up to 200 characters (160 in the shared conventions).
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
1. `dotnet pack` will validate the public API against the baseline version once 3.0.0 is published (see
   [Releasing](releasing.md#package-validation)).

## Documentation
1. The migration guide is [Migrating from 0.12 to 3.0](migration-v0.12-to-v3.md).

## Not used, and why
1. A lock file for the Native AOT test application, for the same reason as for the library (see the shared conventions):
   `PublishAot` adds packages in the version of the installed runtime.
