# Security review
The review of this package against the common lists of weaknesses, before version 3.0.0 (December 2026). To report a vulnerability, follow the [security policy](https://github.com/TomMaple/.github/blob/main/SECURITY.md).

Each entry is **not applicable** (why), **covered** (how) or a **finding**.

## Contents
* [What the package does with input](#what-the-package-does-with-input)
* [Findings](#findings)
* [CWE Top 25](#cwe-top-25)
* [Weaknesses in the use of resources](#weaknesses-in-the-use-of-resources)
* [OWASP Top 10](#owasp-top-10)
* [OWASP API Security Top 10](#owasp-api-security-top-10)
* [OWASP Top 10 CI/CD Security Risks](#owasp-top-10-cicd-security-risks)
* [The standards](#the-standards)
* [System.Text.Json](#systemtextjson)
* [.NET rules and guidelines](#net-rules-and-guidelines)
* [Accepted risks](#accepted-risks)

## What the package does with input
The package maps the response that `HttpClient` received. It sends no requests, opens no files or processes, has no native code and does not log. Input from outside the process reaches it here:

| Input | Read by | Trust |
| --- | --- | --- |
| The body of an error, and problem details of a success | The reader of problem details, or the *JSON* reader for the `TError` of the application | None: any service, or a proxy on the way, can send it |
| The value of a success | *System.Text.Json*, for the `T` of the application | None |
| The headers of the retry hint, and those that the options name | The readers of the headers | None |
| The *URI* of the request | The reader of a relative `type` or `instance` | Written by the application, but it can hold credentials |
| The exception of a failed request | The methods on the task of a request | Its message can name a host or a port |
| The text of an item from another .NET process | `TryRead` of the extension items | Written by this package, but it may be damaged |

The rule for all of it: what is not valid is left out or becomes an error, and [a body of another service never throws](design-decisions.md#a-body-of-another-service-never-throws). What still throws is in the list of [exceptions](guides/mapping-responses.md#exceptions).

## Findings
| # | Finding | Severity | Status |
| --- | --- | --- | --- |
| 1 | [A small body made a huge error](#1-a-small-body-made-a-huge-error) | High | Fixed in [#162](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/pull/162) |
| 2 | [Credentials of the request in the error](#2-credentials-of-the-request-in-the-error) | Medium | Fixed in [#163](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/pull/163) |
| 3 | [An instance of about:blank threw](#3-an-instance-of-aboutblank-threw) | Medium | Fixed in [#165](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/pull/165) |
| 4 | [The character set UTF-7 threw](#4-the-character-set-utf-7-threw) | Low | Fixed in [#157](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/pull/157) |
| 5 | [A corrupt compressed body threw](#5-a-corrupt-compressed-body-threw) | Low | Fixed in [#164](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/pull/164), except for a body that `HttpClient` buffers |
| 6 | [The packages of the tests run where the release is packed](#6-the-packages-of-the-tests-run-where-the-release-is-packed) | Low | Fixed with [#160](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/160) |
| 7 | [The prefix of the package is not reserved](#7-the-prefix-of-the-package-is-not-reserved) | Low | Open: [Maple.Result#453](https://github.com/TomMaple/Maple.Result/issues/453) |

Findings 1–5 were found in the code of 3.0 and fixed before its release. The latest published version, 0.12.11, does not have findings 1–4. It has finding 5 for the value of a success, and the fix comes with 3.0.0, as [only the latest major version is supported](https://github.com/TomMaple/.github/blob/main/SECURITY.md).

### 1. A small body made a huge error
The `errors` object of ASP.NET Core has a key once for all its messages, and the error has the pointer of the key once for each message. So a body with one long key and many messages was multiplied ([CWE-400](https://cwe.mitre.org/data/definitions/400.html), [CWE-770](https://cwe.mitre.org/data/definitions/770.html)): 40 KB became an error of 100 million characters when it was written, and the worst body of 1 MiB took 12 seconds to read.

Now the pointers of an error have a total length, [`MaxErrorPointersLength`](guides/mapping-responses.md#the-length-of-the-pointers), 1,048,576 characters by default. The same 40 KB give 1.1 million characters, and the worst body takes less than 0.1 seconds.

### 2. Credentials of the request in the error
A relative `type` or `instance` was resolved against the whole *URI* of the request. For a reference such as `#x`, the result kept its query, and for any relative reference its user information, so an API key or a password became a part of the error, which is logged and sent on ([CWE-200](https://cwe.mitre.org/data/definitions/200.html), [CWE-532](https://cwe.mitre.org/data/definitions/532.html)). The other service only had to send such a reference, and whoever reads the logs or the responses of the application could see the credentials.

Now the base has no username, password or query. The host and the path stay, as the reference has no meaning without them; for a request where they are secret, `MapBaseUri` chooses [another base](guides/mapping-responses.md#the-base-of-a-relative-uri).

### 3. An instance of about:blank threw
The core refuses `about:blank` as an `instance`, and the reader passed it on without a check, so `{"instance":"about:blank"}` made the call throw an `ArgumentException` that nobody expects ([CWE-248](https://cwe.mitre.org/data/definitions/248.html)). Now such an `instance` is `null`. The first run of the fuzzer had missed it, as it had no *URI*s among its values; with them, it finds the exception in the old code.

### 4. The character set UTF-7 threw
.NET knows *UTF-7* and refuses to decode it, so `charset=utf-7` made the call throw a `NotSupportedException`. Now it counts as a character set that is not known, and the body is read as *UTF-8*.

### 5. A corrupt compressed body threw
With `AutomaticDecompression`, a body that is not in the format of its `Content-Encoding` threw an `InvalidDataException`, or an `InvalidOperationException` for *Brotli*. Now it is the error `UnreadableContent` when the package reads the body (`ResponseHeadersRead`). By default `HttpClient` reads it, and throws before there is a response; the guide says so ([A compressed body that is corrupt](guides/requests-without-a-response.md#a-compressed-body-that-is-corrupt)).

### 6. The packages of the tests run where the release is packed
The job that packed a release restored the packages of the tests and ran them first, so a compromised one could change the library before it was packed. The symbol package had no provenance attestation. Now a job of its own packs, with only the packages of the library, and *Publish* continues only when the package has the same files as the tested one ([Releasing](releasing.md#steps)). It attests both packages. The first release with it is the next one.

### 7. The prefix of the package is not reserved
Anyone can publish a package whose name starts with `Maple.` on nuget.org, so a name does not show who owns a package. Only the owner of the account can request a [reservation](https://learn.microsoft.com/nuget/nuget-org/id-prefix-reservation), and the core decides it for all the packages. Until then, the owner on the page of the package is what to check: [Tom.Maple](https://www.nuget.org/profiles/Tom.Maple).

## CWE Top 25
The [2026 edition](https://cwe.mitre.org/top25/archive/2026/2026_cwe_top25.html).

| Weakness | Result |
| --- | --- |
| [CWE-20](https://cwe.mitre.org/data/definitions/20.html) Improper input validation | **Finding 3**, fixed. Otherwise covered: the form of every member, *URI*, pointer, date and number is checked before it is used, and what is not valid is left out. |
| [CWE-200](https://cwe.mitre.org/data/definitions/200.html) Exposure of sensitive information | **Finding 2**, fixed. Otherwise covered: only the [members](design-decisions.md#only-the-members-that-the-options-name-are-kept) and the [headers](design-decisions.md#only-the-headers-that-the-options-name-are-stored) that the options name are kept, besides `traceId`; a header with credentials is [refused](design-decisions.md#credentials-are-never-stored); and the message of an exception is [left out](design-decisions.md#no-message-of-an-exception-in-the-error-unless-asked-for) unless it is asked for. |
| [CWE-502](https://cwe.mitre.org/data/definitions/502.html) Deserialization of untrusted data | **Covered:** a value is read only as a type that the application names in the call or in its options, never as one that the input names. |
| [CWE-79](https://cwe.mitre.org/data/definitions/79.html) Cross-site scripting | **Covered:** the package writes no HTML. The texts and the *URI*s of an error come from another service; the core says what to check before they are shown ([Errors of other services](https://github.com/TomMaple/Maple.Result/blob/main/docs/guides/errors.md#errors-of-other-services)). |
| [CWE-918](https://cwe.mitre.org/data/definitions/918.html) Server-side request forgery | **Covered:** the package sends no requests. A *URI* of a body is resolved, stored and compared, never opened. |
| [CWE-77](https://cwe.mitre.org/data/definitions/77.html), [CWE-78](https://cwe.mitre.org/data/definitions/78.html), [CWE-89](https://cwe.mitre.org/data/definitions/89.html), [CWE-94](https://cwe.mitre.org/data/definitions/94.html) Injection of commands, SQL or code | **Not applicable** to the library, which builds none of them. For the workflows, see [CICD-SEC-4](#owasp-top-10-cicd-security-risks). |
| [CWE-121](https://cwe.mitre.org/data/definitions/121.html), [CWE-122](https://cwe.mitre.org/data/definitions/122.html), [CWE-125](https://cwe.mitre.org/data/definitions/125.html), [CWE-416](https://cwe.mitre.org/data/definitions/416.html), [CWE-787](https://cwe.mitre.org/data/definitions/787.html) Memory safety | **Not applicable:** managed code, without `unsafe` and without native calls. |
| [CWE-22](https://cwe.mitre.org/data/definitions/22.html), [CWE-98](https://cwe.mitre.org/data/definitions/98.html), [CWE-434](https://cwe.mitre.org/data/definitions/434.html) Paths, file inclusion, uploads | **Not applicable:** no files. |
| [CWE-269](https://cwe.mitre.org/data/definitions/269.html), [CWE-284](https://cwe.mitre.org/data/definitions/284.html), [CWE-287](https://cwe.mitre.org/data/definitions/287.html), [CWE-288](https://cwe.mitre.org/data/definitions/288.html), [CWE-306](https://cwe.mitre.org/data/definitions/306.html), [CWE-693](https://cwe.mitre.org/data/definitions/693.html), [CWE-862](https://cwe.mitre.org/data/definitions/862.html), [CWE-863](https://cwe.mitre.org/data/definitions/863.html) Authentication, authorization and protection mechanisms | **Not applicable:** the package knows no users, permissions or protected resources. |

## Weaknesses in the use of resources
Most of these are not in the Top 25, but they are the usual ones of a library that reads input. Measured with about 25 kinds of hostile error bodies of 256 KiB, 512 KiB and 1 MiB, the default limit (e.g., many or repeated names, long keys, numbers and *URI*s, deep nesting): the time does not grow faster than the size, and a body of 1 MiB takes at most about 75 ms and allocates at most about 50 MB.

| Weakness | Result |
| --- | --- |
| [CWE-400](https://cwe.mitre.org/data/definitions/400.html) Uncontrolled resource consumption | **Finding 1**, fixed. Otherwise covered: an error body is read up to [`MaxErrorContentSize`](guides/mapping-responses.md#the-size-of-an-error-body), and its texts are cut to `MaxErrorTextLength`. For the body of a success, see the [accepted risks](#accepted-risks). |
| [CWE-407](https://cwe.mitre.org/data/definitions/407.html) Inefficient algorithmic complexity | **Finding 1**, fixed. Otherwise covered: 8,192 names with the same simple hash code are read about as fast as others, as the dictionaries of .NET change to a randomized hash code. |
| [CWE-409](https://cwe.mitre.org/data/definitions/409.html) Highly compressed data | **Covered:** `MaxErrorContentSize` counts the bytes after the decompression. When `HttpClient` buffers the body, its own limit comes first ([The limit of HttpClient](guides/mapping-responses.md#the-limit-of-httpclient)). |
| [CWE-674](https://cwe.mitre.org/data/definitions/674.html) Uncontrolled recursion | **Covered:** a body that is nested deeper than 64 levels is not read; for the value of a success, this is the limit of the `JsonSerializerOptions`. |
| [CWE-770](https://cwe.mitre.org/data/definitions/770.html) Allocation of resources without limits | **Finding 1**, fixed. Otherwise covered: the memory follows the bytes that arrive, never `Content-Length` or a number in the body. |
| [CWE-1333](https://cwe.mitre.org/data/definitions/1333.html) Inefficient regular expression complexity | **Not applicable:** the package has no regular expressions. Those of the core do not backtrack. |

## OWASP Top 10
The [2025 edition](https://owasp.org/Top10/2025/).

| Risk | Result |
| --- | --- |
| A01 Broken Access Control | **Not applicable:** no access decisions. For server-side requests, see CWE-918 above. |
| A02 Security Misconfiguration | **Covered:** the limits are on and the message of an exception is off by default, and the options become [read-only once used](design-decisions.md#the-options-become-read-only-once-used). For the repository, see [CICD-SEC-7](#owasp-top-10-cicd-security-risks). |
| A03 Software Supply Chain Failures | **Finding 6**, fixed, and **finding 7**, open. Otherwise covered: three dependencies, two of them of the same maintainer and one of Microsoft; see [CICD-SEC-3](#owasp-top-10-cicd-security-risks). |
| A04 Cryptographic Failures | **Not applicable:** no cryptography; TLS is a matter of `HttpClient`. |
| A05 Injection | **Covered:** see CWE-79 and CWE-94 above. |
| A06 Insecure Design | **Covered:** what a body says is not trusted: its `status` [does not decide the category](design-decisions.md#the-status-code-decides-the-category-not-the-body), a member that nobody named is dropped, and the advice for the retry hint includes [a limit for the wait](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/guides/retry-hint.md#limiting-the-wait). |
| A07 Authentication Failures | **Not applicable:** no authentication. |
| A08 Software or Data Integrity Failures | **Finding 6**, fixed. Otherwise covered: see CWE-502 above and [CICD-SEC-9](#owasp-top-10-cicd-security-risks). |
| A09 Security Logging and Alerting Failures | **Covered:** the package does not log. A text of a body can have line breaks, which the guide says with what to do in a log ([The length of a text](guides/mapping-responses.md#the-length-of-a-text), [CWE-117](https://cwe.mitre.org/data/definitions/117.html)); control characters in a header are removed. |
| A10 Mishandling of Exceptional Conditions | **Findings 3, 4 and 5**, fixed. Otherwise covered: only the exceptions that mean a failure of the content or of the request are caught, and a bug in a function of the application is not hidden. A fuzzer with 15.8 million responses found no exception. |

## OWASP API Security Top 10
The [2023 edition](https://owasp.org/API-Security/editions/2023/en/0x11-t10/). The package has no endpoint, but it consumes the APIs of others.

| Risk | Result |
| --- | --- |
| API3 Broken Object Property Level Authorization | **Covered:** a member of another service is kept only when the options name it, and what the package itself stores about an exception or the status code is in [internal items](design-decisions.md#what-the-package-stores-is-in-items-not-in-metadata), which are not written to a response. |
| API4 Unrestricted Resource Consumption | **Finding 1**, fixed. Otherwise covered; see [Weaknesses in the use of resources](#weaknesses-in-the-use-of-resources). |
| API10 Unsafe Consumption of APIs | **Findings 1–5**, fixed. Otherwise covered by the validation and the limits above. The timeouts and the redirects are those of `HttpClient`; the guide says that its timeout does not cover a body that is read later ([RequestTimedOut](guides/requests-without-a-response.md#requesttimedout)). |
| API1, API2, API5 Authorization and authentication | **Not applicable:** no users and no objects of users. |
| API6, API7, API8, API9 Business flows, server-side requests, configuration, inventory | **Not applicable:** the package has no endpoint and sends no requests. |

## OWASP Top 10 CI/CD Security Risks
The [list](https://owasp.org/www-project-top-10-ci-cd-security-risks/), checked against the workflows and the settings of the repository. OpenSSF Scorecard and *zizmor* check the workflows continuously.

| Risk | Result |
| --- | --- |
| CICD-SEC-1 Insufficient flow control | **Covered:** `main` takes only pull requests with signed commits and the required checks, without a bypass; only an administrator creates a `v*` tag. See the [accepted risks](#accepted-risks) for the approvals. |
| CICD-SEC-2 Identity and access management | **Covered:** one maintainer, no other collaborator, no deploy key and no webhook. |
| CICD-SEC-3 Dependency chain abuse | **Finding 6**, fixed, and **finding 7**, open. Otherwise covered: actions are pinned to a commit SHA, which the repository enforces; packages are restored in locked mode; Dependabot waits 7 days before it proposes a version. The library has no lock file, but the one of the unit tests has the hashes of its packages. |
| CICD-SEC-4 Poisoned pipeline execution | **Covered:** no `pull_request_target`; a pull request of a fork gets a read-only token and no secret; values from outside reach a script as environment variables, never as part of its text. |
| CICD-SEC-5 Pipeline-based access controls | **Covered:** each job names its own permissions, and gets none, or only reading in the workflow of Scorecard, by default. Only the job `publish` can publish, in an environment that is limited to `v*` tags, and it builds nothing. |
| CICD-SEC-6 Credential hygiene | **Covered:** NuGet trusted publishing, so no API key is stored; the token is not left in the checkout; push protection for secrets is on. |
| CICD-SEC-7 System configuration | **Covered:** the default token is read-only, and only the listed actions may run. |
| CICD-SEC-8 Third-party services | **Covered:** five actions that are not of GitHub are allowed, none of them in a job that can publish the package, except the login of NuGet itself. |
| CICD-SEC-9 Artifact integrity | **Finding 6**, fixed. Otherwise covered: the packages have a signed provenance attestation, a build of the same commit in another folder gives the same files, and a run that is repeated never replaces a published package. |
| CICD-SEC-10 Logging and visibility | **Covered** by the logs of GitHub Actions and the audit log of GitHub. |

## The standards
The *Security Considerations* of the standards that the package follows, where they apply to it.

| Standard | Result |
| --- | --- |
| [RFC 9110](https://www.rfc-editor.org/rfc/rfc9110#section-17) (HTTP) | **Finding 2**, fixed: it warns of sensitive information in *URI*s (section 17.9). Otherwise covered: for elements of any length (section 17.5), see the resources above, and the value of a header is cut to `MaxHeaderMetadataLength`. |
| [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457#section-5) (problem details) | **Covered:** it warns of details that help an attacker, and of a `status` that differs from the code of the response. The members that carry such details are dropped unless they are named, and the `status` is not read, except for problem details of a success. |
| [RFC 3986](https://www.rfc-editor.org/rfc/rfc3986#section-7) (*URI*s) | **Finding 2**, fixed: it warns of passwords in a *URI* (section 7.5). |
| [RFC 8259](https://www.rfc-editor.org/rfc/rfc8259#section-12) (*JSON*) | **Covered:** no text is evaluated. It leaves two cases to each reader: for a repeated name (section 4), the last value counts; a text that is not valid Unicode (section 8.2) [is not read](design-decisions.md#a-lone-surrogate-is-a-value-that-is-not-valid), and throws nothing. |
| [RFC 6901](https://www.rfc-editor.org/rfc/rfc6901#section-8) (JSON Pointer) | **Covered:** a pointer is checked and stored, never followed. |
| [RFC 4151](https://www.rfc-editor.org/rfc/rfc4151#section-3) (*tag* URIs) | **Covered:** any service can send any type, also one of this package, so a type says what an error means, not who created it. |

## System.Text.Json
The [threat model](https://github.com/dotnet/runtime/blob/main/src/libraries/System.Text.Json/docs/ThreatModel.md) of the library that reads and writes the JSON says what it leaves to its callers.

* **Reading:** problem details are read by `JsonDocument` with its default options, so comments and trailing commas are refused. The message of a `JsonException`, which can hold a part of the input, is not in the error unless `IncludeExceptionMessage` is set.
* **Types of the application:** a value, a `TError`, and a member that the options read as a type are deserialized with the `JsonSerializerOptions` of the application. Their constructors and converters are its own, and so are the limits that it changes there.
* **Writing:** the package uses the encoder `UnsafeRelaxedJsonEscaping` for the text of an item. The threat model warns of it for output that goes into HTML. That text is a value of its own for another .NET process or a log, and never goes into HTML by this package.

## .NET rules and guidelines
* **Analyzers:** the build with every rule of the categories *Security*, *Reliability* and *Usage* (`CA2xxx`, `CA3xxx`, `CA5xxx`) reports nothing on the library. CodeQL runs its `security-and-quality` queries on every change of the code, without two queries about style.
* **[Secure coding guidelines](https://learn.microsoft.com/dotnet/standard/security/secure-coding-guidelines):** none of the technologies that they advise against is used (e.g., binary formatters). Numbers and dates are read and written with the invariant culture, names are compared ordinally, and the errors and the options in use are immutable, so they are safe to share between threads.
* **Packages:** none of the projects uses a package with a known vulnerability.

## Accepted risks
* **The body of a success has no limit of this package:** its size is a matter of the application, which knows the size of its `T` ([design decisions](design-decisions.md#the-body-of-an-error-is-limited-by-default-the-body-of-a-success-is-not)). `HttpClient.MaxResponseContentBufferSize` bounds it, except with `ResponseHeadersRead`.
* **A corrupt compressed body that `HttpClient` buffers** throws, as its exception cannot be told from the one of a bug (finding 5).
* **The host and the path of the request** become a part of an error with a relative `type` or `instance`, unless `MapBaseUri` is set (finding 2).
* **Two reads of the same response at the same time** are a bug in the calling code, but can give the error `UnreadableContent` rather than an exception, as .NET reports them like a corrupt *Brotli* body.
* **No required approval of a pull request:** there is one maintainer; see the [shared conventions](https://github.com/TomMaple/.github/blob/main/conventions.md).
* **Minor and patch updates of Dependabot merge automatically**, also of `Maple.Result`, after the required checks. Nothing is published by a merge: a release is a manual step.
* **The .NET SDK and the packages of the library** run in the job that builds the published package. The lock file of the unit tests has the hashes of these packages, except of the one that the SDK adds.
* **ReSharper and ReportGenerator** are installed by version, without a hash, in a job with a read-only token whose package is not published.
