# Conventions
These conventions add to the shared [contributing guide](https://github.com/TomMaple/.github/blob/main/CONTRIBUTING.md) and win
over it. They follow the [conventions of the core](https://github.com/TomMaple/Maple.Result/blob/main/docs/conventions.md),
`Maple.Result`, adapted to this repository; a change of a shared rule is made in both.

## Git
1. Workflow: [GitHub flow](https://docs.github.com/en/get-started/using-github/github-flow)
1. Branch naming:
	* `main`,
	* `feature/{issue_id}-{kebab-case-name}`
	* `bugfix/{issue_id}-{kebab-case-name}`
1. Branches:
	* Create a branch from an up-to-date `main`, after the previous pull request is merged.
	* Delete a branch once its pull request is merged.
1. Commit messages:
	* [Conventional commits](https://www.conventionalcommits.org/)
	* Past tense
	* The issue number at the end of the subject, e.g., `feat: Added IHttpClientBuilder.AddMapleResult (#30)`.
	* A breaking change is marked with `!` (e.g., `feat!:`) or a `BREAKING CHANGE:` footer; it drives the version bump
	  (see [Releasing](releasing.md)).
1. Commits:
	* The changes of a pull request are grouped into one commit per type (e.g., `build:`, `feat:`, `test:`, `ci:`).
	* Changes in the `docs` folder and of the READMEs go in a separate `docs:` commit, made after all the other changes
	  (code and tests) are committed.
1. Signing:
	* Commits are signed (SSH signing, `commit.gpgsign = true`); `main` accepts only signed commits.
	* A contributor’s unsigned commits are fine: the pull request is squashed, and GitHub signs the squash commit.
	* Before merging your own branch with a merge commit, check that every commit is signed
	  (`git log --format='%h %G? %s' main..`, all `G`); re-sign with `git rebase --force-rebase --gpg-sign main`.
1. Before opening a pull request, all of these pass:
	* `dotnet build -c Release`: no warnings (CI treats them as errors; this includes the code style, naming, trim and AOT
	  rules),
	* `dotnet test`,
	* `dotnet format --verify-no-changes`,
	* `python .github/scripts/check_reference_docs.py`: the reference pages agree with the code (see *Documentation*).

	The required checks are `build`, `reference`, `pr-title`, `Analyze (csharp)` and `Analyze (actions)`. On a pull
	request without code changes (e.g., only `docs/`), `build` and `Analyze (csharp)` are skipped, which counts as
	passed. `reference` checks the reference pages on every pull request, also on one that changes only the
	documentation.

	`build` also restores in locked mode (`packages.lock.json`), checks the formatting and the coverage, packs the
	library, and publishes the Native AOT test application (`tests/Maple.Result.Extensions.HttpClient.Tests.Aot`) and
	runs it: a trim or AOT warning, or a scenario that fails, fails the job.
1. Pull requests:
	* The title follows the commit message rules: a squash merge turns the title into the subject of the commit on
	  `main` and the description into its body, so the release notes and the version bump come from them.
	* A breaking change is marked with `!` in the title (e.g., `feat!: …`) or a `BREAKING CHANGE:` footer at the end of
	  the description; a `!` on a branch commit alone is lost in a squash merge.
	* The description links the issue with `Closes #…`.
	* Every review thread is resolved before the merge, also the notes of CodeQL.
1. Merging:
	* Squash and merge by default, including contributor and Dependabot pull requests.
	* Create a merge commit only for your own branch whose every commit is a signed conventional commit; the commits
	  then reach `main` unchanged.
	* Rebase merging is disabled.
	* Dependabot pull requests for NuGet minor and patch updates merge automatically once the required checks pass,
	  also those of the runtime dependencies (`Maple.Result`, `Maple.Result.Extensions.Resilience.Abstractions` and
	  `Microsoft.Extensions.Http`): such an update raises the minimum version of the package, so the notes of the next
	  release mention it. NuGet majors and GitHub Actions updates are reviewed and merged by hand.
	* Dependabot does not propose the majors of the packages versioned with .NET (`Microsoft.Extensions.*` and
	  `Microsoft.AspNetCore.*`, in `.github/dependabot.yml`), e.g., `Microsoft.Extensions.Http`: their major version is
	  the version of .NET, so such an update comes by hand, with the change of the target framework.
1. Workflows:
	* Every action is pinned to a full commit SHA with the version in a comment (`uses: owner/action@<sha> # vX.Y.Z`);
	  the repository rejects unpinned actions.
	* A new third-party action must be added to the allowlist (Settings → Actions → General) first.
	* A workflow that provides a required check has no `paths` filter; its jobs are skipped instead
	  (`.github/scripts/changes.py`).

## C#
1. Source code
	* [Framework design guidelines](https://learn.microsoft.com/dotnet/standard/design-guidelines/) (public API) and
	  [C# coding conventions](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/coding-conventions)
	  (code style); where they differ from the rules below or from `.editorconfig`, the rules here win.
	* Indent character: *space*.
	* Constant naming style: *PascalCase*.
	* Formatting: `.editorconfig`; lines up to 160 characters.
	* Every source file starts with the SPDX license identifier and the copyright header.
	* A file has a `#region consts` at the top and a `#region helper methods` at the bottom where it needs them; members
	  are ordered alphabetically within each `#region`. The `#region consts` holds every `const` and every
	  `static readonly` field of the type, whatever its access (e.g., also a `public const`), also in the tests: first
	  the constants, then the static fields (with or without an empty line between the two blocks). A static field whose
	  initializer reads another static field comes after it, as static fields are initialized in the order of the code.
	  A type that holds only constants and static readonly fields, or whose methods only build some of its values (e.g.,
	  `HttpClientErrors`, whose methods create the errors), has no `#region consts`.
	* The instance `readonly` fields are in a `#region read-only fields`, after the `#region consts`, also in the tests.
	  A type whose only members are read-only fields has no `#region read-only fields`.
	* The constructors are in a `#region constructors`, after the fields, also in the tests: the `#region consts`, the
	  `#region read-only fields`, the other fields, the `#region constructors`, the other members, the
	  `#region helper methods`, then the `#region nested types`. This includes an empty constructor that only restricts
	  access (e.g., `internal BodyMetadataFilter() { }`), a static constructor and the constructor of a test class. A
	  primary constructor, which is part of the type declaration, and a type whose only members are constructors (e.g.,
	  an exception type whose constructors call `base(…)`) have no `#region constructors`.
	* The `#region helper methods` holds the private, protected and private protected methods that no other region
	  holds, also in the tests. An `internal` method is the API of its type in the assembly, never a helper, and neither
	  is a method that a base type, an interface, the compiler or a generator binds: an override, an abstract or virtual
	  method, an explicit interface implementation, a partial or extern method, and the `PrintMembers` of a record. The
	  protected methods of an abstract class that its subclasses call are not helper methods either: they are the API of
	  the class for its subclasses (e.g., `ErrorMapper.ReadBody`). A region that groups the private methods of a topic
	  (e.g., `the recipes` of `HttpResponseMessageExtensionsCategoryRecipesUnitTests`) stays.
	* The nested types are in a `#region nested types`, at the end of the type, also in the tests. A type used as a
	  namespace, whose members are public nested types and the helper methods for them (e.g., `HttpClientErrors`), has
	  no `#region nested types`; an `extension` block is not a nested type.
	* Method names are verbs or start with a verb (e.g., `CreateError`, `GetDefaultCategory`, `TryGetHttpStatusCode`);
	  nouns are for constants, fields and properties.
	* Extension members are declared in C# 14 extension blocks, one block per receiver (e.g.,
	  `extension(HttpResponseMessage response)`), with a `<summary>` and a `<param>` for the receiver. They compile to
	  static extension methods, which every C# version and other .NET languages can call. `AddMapleResult` is in the
	  namespace `Microsoft.Extensions.DependencyInjection`, the namespace of the other extension methods of
	  `IHttpClientBuilder`; every other public type is in `Maple.Results.Extensions.HttpClient`. The reference pages
	  show the members of extension blocks as those static extension methods (see *Documentation*).
	* In `src`, chained calls go one per line, even when the whole statement fits on one line. These stay on one line when
	  they fit: a chain of two calls that starts with `AsSpan()` or ends in `ToString()` or `ConfigureAwait(false)`, and a
	  chain in an arm of a `switch` expression. In the tests and the samples, chained calls go one per line unless the whole
	  statement fits on one line; those of an `ErrorBuilder` always do.
	* An expression-bodied method or local function is never written on one line: the `=>` starts the next line, indented
	  once. Any other `=>` that is followed by a line break (a lambda, a property, a switch expression arm) starts the next
	  line too, unless it opens a block (`{`).
	* An `if` whose condition spans several lines has braces (IDE0011).
	* Empty lines:
		* before a control-flow statement (`return`, `throw`, `break`, `continue`, `goto`, `yield return`, `yield break`),
		  except:
			* when it directly follows the line that opens it (e.g., the body of an `if` without braces, or the first
			  statement after `{`);
			* when the block has only two one-line statements, the control-flow statement being the second (e.g.,
			  `var builder = …;` and then `return builder.Build();`, or `count++;` and then `continue;`), unless the first
			  one is a guard (see the next rule);
			* in a `switch` section (no empty line before its `break`);
		* after the guards at the start of a block, also when the block has only two one-line statements otherwise (e.g.,
		  `ArgumentNullException.ThrowIfNull(response);`, an empty line, and then `return …;`). A guard is a statement whose
		  only job is to throw on an invalid argument or state: a throw helper (e.g., `ArgumentNullException.ThrowIfNull(…)`),
		  a validation method (e.g., `EnsureMutable()`), or an `if` whose body is only a `throw` (`if (…)` and, on the next
		  line, `throw new …;`). Guards that follow each other stay together, with no empty line between them;
		* after each section of a `switch` statement that spans several lines (after its `break` or `return`), except the
		  last one; a comment that belongs to a section goes right above its label, after the empty line, and labels that
		  share a section stay together;
		* after a statement that spans several lines, unless the next line closes the block (`}`);
		* after `#region` and before `#endregion`, so that the region’s content is set off from both.
	* Conditional expressions (`?:`) go one operand per line, with `?` and `:` at the start of the line.
	* Logical expressions (`&&`, `||`) go one operand per line, with the operator at the start of the line, aligned with
	  the first operand, even when short. A chain of `??` with three operands or more is split the same way. A short
	  group in parentheses may stay on one line (e.g., `&& (decimalValue != 0 || isZero)`).
	* In `src`, an argument or an initializer value is a simple expression: a variable, a constant or a literal, a member
	  access, `nameof`, a lambda, a `??` (but not `?? throw …`), a simple arithmetic expression (e.g., `count + 1`), or a
	  string built for an exception message. Anything else is assigned to a well-named local variable first: to make it
	  readable, to give it a meaning, and to make a failure easy to locate. The exceptions are a `this(…)` or `base(…)`
	  constructor initializer and a field initializer, which no statement can precede. Tests may pass calls and other
	  expressions as arguments where it keeps them readable.
	* Exceptions name the caller’s parameter (e.g., `mapError` rather than the parameter of an internal helper).
	* The library has no reflection of its own: problem details are read with `JsonDocument`, and the types of the caller
	  through `JsonSerializerOptions.GetTypeInfo`. An argument of the caller that is invalid is rejected with an
	  exception; a value of a response is untrusted and never throws: what cannot be read is dropped, and the error keeps
	  what the status code gives it.
1. XML documentation
	* Every public member is documented (`GenerateDocumentationFile` is on).
	* Documentation shared by several members is written once and inherited with `<inheritdoc cref="…" />`; the local
	  tags (e.g., `<summary>`, `<returns>`) go before it.
1. Tests
	* One unit test project, `tests/Maple.Result.Extensions.HttpClient.Tests.Unit`, and the Native AOT test application,
	  `tests/Maple.Result.Extensions.HttpClient.Tests.Aot`: a console application without a test framework that runs the
	  public API as a published Native AOT binary (CI runs it; `dotnet run` runs it without AOT). A new public member
	  that needs metadata or reflection gets a scenario there.
	* Layout: the folders mirror the tested project; namespaces follow the folders, under the root namespace
	  `Maple.Results.Extensions.HttpClient.Tests.Unit` (the project and folder names keep the package name
	  `Maple.Result`; the namespaces use `Maple.Results`, like the library).
	* Test class: `<TestedType><TestType>Tests` (e.g., `MapleResultHttpClientOptionsUnitTests`), one file per type with a
	  `#region` per tested member. Only a type with a great amount of tests gets a folder
	  `<TestedType>Tests` with a file per aspect (e.g., `HttpResponseMessageExtensionsTests/HttpResponseMessageExtensionsRetryAfterUnitTests.cs`).
	* Test method: `<Member>_<Scenario>_<ExpectedBehavior>`
	  ([naming convention](https://learn.microsoft.com/dotnet/core/testing/unit-testing-best-practices#follow-test-naming-standards)),
	  e.g., `ToResultAsync_DelayOnARetryStatus_StoresTheDelayAndWhenTheWaitEnds`; a constructor is `Ctor_…`, and the
	  object being tested is named `sut`.
	* Every class that is not a test class goes under `TestingInfrastructure/`, by kind: `Fakes/` (test doubles, e.g.,
	  `FakeTimeProvider`, `StaticResponseHandler`), `Helpers/` (e.g., `ResponseFactory`) and `TestData/`; test data used
	  by one test class stays in that class.
	* Each test is split into `// Arrange`, `// Act` and `// Assert` sections (`// Act & Assert` when they cannot be
	  separated).
	* Assertions use [Shouldly](https://docs.shouldly.org/); exceptions are captured with `Record.Exception(…)` and
	  then asserted. Each step is asserted explicitly, without the null-forgiving operator `!`: e.g.,
	  `result.Error.ShouldNotBeNull()` before `result.Error.Category.ShouldBe(…)`.
	* No loops in assertions: one case per test, or per `[InlineData]` / `[MemberData]` row of a `[Theory]`.
	* Formatting of tests: a chain of two or more calls goes one call per line, with the receiver on its own line; any
	  other statement stays on one line up to 200 characters; an empty line follows a statement that spans several lines.
	* A test that depends on the time uses a `TimeProvider` that a test moves (`FakeTimeProvider`), never the system
	  clock, unless it tests the default of a missing time provider.
	* Every bug fix comes with a test that fails without the fix.
	* Code coverage: CI collects it with `tests/CodeCoverage.config`, which leaves nothing out, and shows the summary in the
	  job summary. The `build` job fails when the line or the branch coverage is below 90% (`MINIMUM_COVERAGE` in
	  `ci.yml`). Every line of the code that runs is covered; a branch that cannot be reached is explained in the pull
	  request that leaves it. To measure it locally, pass the settings file with an absolute path (a relative one is
	  resolved against the output folder of the tests):
	  `dotnet test -c Release --coverage --coverage-output-format cobertura --coverage-settings "$PWD/tests/CodeCoverage.config"`.
	* Code written with an AI assistant is developed test-first
	  ([TDD](https://martinfowler.com/bliki/TestDrivenDevelopment.html)): first the tests that describe the change are
	  written and seen to fail, then the implementation makes them pass, then the code is refactored while they stay
	  green. The tests are reviewed before the implementation, so they state the intended behaviour rather than repeat
	  what the code happens to do.

## Compatibility
1. The metadata keys that the package sets (those of `HttpErrorMetadataKeys` and the HTTP keys of the core,
   `HttpMetadataKeys`), the types of their values, and the types and titles of the errors of
   `HttpClientErrors` are a contract with other packages and with non-.NET clients that read a serialized error: they
   never change. A new key is an addition.
1. The status mapping and the reading of problem details follow the
   [problem details format](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md) of the core; a
   change of the format is made there first.
1. `dotnet pack` will validate the public API against the baseline version once 3.0.0 is published (see
   [Releasing](releasing.md#package-validation)).

## Documentation
1. Typography: all texts (XML documentation, exception messages, Markdown documentation) use typographic characters:
   quotes (‘…’, “…”), apostrophes (’), em dashes (—), en dashes for ranges (e.g., 2–32) and the ellipsis (…).
   Code, identifiers, code spans and string values that are part of an API or a format (e.g., JSON) keep the ASCII
   characters.
1. The `README.md` of the repository is an overview for GitHub (relative links, GitHub alerts); the guides are in
   `docs/guides`. The package README, `src/Maple.Result.Extensions.HttpClient/README.md`, is shown on nuget.org, which
   renders CommonMark: it uses absolute links only, no GitHub alerts, and images only from the hosts that nuget.org
   allows. Keep the quick start of both in sync.
1. The reference pages in `docs/Reference` are written by hand, in the layout of the
   [.NET API reference](https://learn.microsoft.com/dotnet/api/) of Microsoft:
	* Every public member has a page, or a section of the page of its overloads; a constant or a property of a class of
	  constants (e.g., `HttpErrorMetadataKeys`, `HttpClientErrors.UnreadableContent`) is a row of the table of its type,
	  with a source link.
	* A type page links to the file of its type, without a line. Its declaration is the one of the code; a nested type
	  is named with the type that contains it, in its title and its declaration
	  (`public static class HttpClientErrors.UnreadableContent`). Its member tables (*Constructors*, *Fields*,
	  *Properties*, *Methods*, *Operators*) are in alphabetical order, static and instance members together.
	* Every member has a `Source:` link that opens the line of its declaration (`…/blob/main/src/….cs#L<line>`) and is
	  labelled with the file name. A source link opens `main` or the tag of a release (`…/blob/v3.0.0/src/…`): the
	  pull request that prepares a release pins every link to its tag (see [Releasing](releasing.md)), and between
	  releases a link keeps that tag while the declaration that it opens stays the same.
	* The `csharp` block under the link is that declaration, with neither `async` nor `partial`. A member of an extension
	  block is shown as the static extension method that consumers see, with `static` and the receiver as the first
	  parameter: `public static bool TryGetHttpStatusCode(this Error error, out HttpStatusCode statusCode);` for
	  `TryGetHttpStatusCode(out HttpStatusCode statusCode)` in `extension(Error error)`. The block shows the attributes
	  of the code, except those that the .NET API reference leaves out: the attributes of the nullable analysis (e.g.,
	  `[NotNullWhen]`) and those for the debugger. The prose of the page says when a value is `null`.
	* A heading names a member with its type parameters and the types of its parameters, the receiver included, e.g.,
	  `ToResultFromJsonAsync<T>(HttpResponseMessage, MapleResultHttpClientOptions, CancellationToken)`. Types are written with
	  their .NET names (`String`, `Boolean`), a nullable value type as `Nullable<T>` (e.g., `Nullable<ErrorCategory>`
	  for `ErrorCategory?`), and a nullable reference type without the `?`. The *Type Parameters*, *Parameters*,
	  *Returns* and *Property Value* sections follow the same rules, and a link that names a member with its parameters
	  is written as the heading that it opens.
	* A type of the core (e.g., `Error`, `ErrorBuilder`) links to its page in the core’s reference, and a type of
	  `Maple.Result.Extensions.Resilience.Abstractions` to its page in that reference, on GitHub.
	* A link to learn.microsoft.com has no locale (`/dotnet/api/…`, not `/en-us/dotnet/api/…`).
1. After a code change, update the pages of the changed members, and link each of them to `main` with the line of its
   declaration. A link to `main` below the change gets its new line; a link to a release keeps its tag and line, as
   it opens the code of that release. `python .github/scripts/check_reference_docs.py` checks the rules above: a
   link to a release against the code at its tag (a declaration that changed since is reported, so that the member is
   linked to `main`), and that every relative link and anchor of `README.md` and `docs/` resolves. It needs the tags
   of the repository (`git fetch --tags`). The script is a port of the one of the Resilience abstractions, itself a
   port of the core’s; a fix of a shared rule is made in all three.
1. Every breaking change is documented in the migration guide of the major version it is released in, with what
   changed, why, and how to update the calling code ([Migrating from 0.12 to 3.0](migration-v0.12-to-v3.md)).

## Not used, and why
Tools and settings that were considered for this repository and left out. A change of the situation (e.g., a second
maintainer) is a reason to revisit them.

1. The CodeQL queries `cs/linq/missed-where` and `cs/linq/missed-select` (#76; excluded with `query-filters` in
   `codeql.yml`, as in the core): the code keeps `foreach` loops that skip an item with `continue` or map the
   iteration variable, as a check often deconstructs the item for the code below it, which a `Where` would repeat.
   Every alert of them was dismissed by hand. The rest of `security-and-quality` runs.
1. A lock file for the library and the Native AOT test application: `IsAotCompatible` makes the SDK add
   `Microsoft.NET.ILLink.Tasks` in the version of the installed runtime, so the lock file would break on every patch of
   the SDK. `Directory.Build.props` turns `RestorePackagesWithLockFile` off for both; the unit tests have one.
1. Required approvals on `main`: 0 while there is a single maintainer. GitHub does not let authors approve their own
   pull requests, and an approval by a second account or a bot would only rubber-stamp them; the required checks are
   the gate. Set it to 1 once a regular reviewer with write access exists.
1. “Require branches to be up to date before merging”: too much rebasing for a single maintainer and Dependabot.
1. Immutable releases: *Publish* attaches the packages after the release is published, which an immutable release does
   not allow. The `release-tags` ruleset protects the tags instead.
1. A required reviewer on the `nuget` environment: *Publish release* is already a manual step.
1. An operating system matrix in CI: the library is managed code without platform-specific code.
1. A DCO or a CLA: the MIT license and the GitHub Terms of Service (inbound = outbound) are enough.
1. A maintenance branch for an earlier major version: only the latest major version is supported.
