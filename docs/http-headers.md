# HTTP Headers

A survey of the HTTP header fields, made on 2026-12-01: every field of the IANA registry and the common ones outside it, what each one is for, and whether this package must, should or could support it by default. The result is compared with the open issues of the repository, and with what ASP.NET Core and Azure Functions already do with the correlation and trace headers.

> [!NOTE]
> This page is an investigation, not a description of the package. Nothing here is decided: a verdict is a recommendation, and the questions stay open in the issues that the tables name.

## Contents
* [Result in short](#result-in-short)
* [How to read the tables](#how-to-read-the-tables)
* [Table 1: headers defined by an RFC](#table-1-headers-defined-by-an-rfc)
  * [1.1 Headers with a role for the package](#11-headers-with-a-role-for-the-package)
  * [1.2 Headers without a role](#12-headers-without-a-role)
* [Table 2: headers that no RFC defines](#table-2-headers-that-no-rfc-defines)
  * [2.1 Headers with a role for the package](#21-headers-with-a-role-for-the-package)
  * [2.2 Other headers in use](#22-other-headers-in-use)
  * [2.3 Registered standards without a role](#23-registered-standards-without-a-role)
* [Correlation and trace headers in the frameworks](#correlation-and-trace-headers-in-the-frameworks)
  * [What is built in](#what-is-built-in)
  * [Forwarding a header: `Microsoft.AspNetCore.HeaderPropagation`](#forwarding-a-header-microsoftaspnetcoreheaderpropagation)
  * [What is left for the package](#what-is-left-for-the-package)
* [Comparison with the issues](#comparison-with-the-issues)
* [Issues opened from the survey](#issues-opened-from-the-survey)
* [Decisions of 2026-12-01](#decisions-of-2026-12-01)
* [Changes of 2026-12-02](#changes-of-2026-12-02)
* [Changes of 2026-12-15](#changes-of-2026-12-15)
* [Changes of 2026-12-16](#changes-of-2026-12-16)
* [Notes for the design](#notes-for-the-design)
* [Sources](#sources)

## Result in short
The package maps a response that the caller already has, and it sends nothing. So “supported by default” means, with one exception, *read from the response into the error*.

* **Done:** three headers are read today: `Content-Type`, `Content-Length` and `Retry-After`, and with a `Retry-After` that is a date, `Date` and `Age` too ([#64]); [Response Headers](guides/response-headers.md) lists what each of them decides or stores. Since [#58], an application can name more headers of the response to store (`MetadataFromHeaders`).
* **Must:** no header is missing. The requirements of the RFCs about most headers are for servers, caches and browsers; a client that maps a response has to get the status code and the content right, and the package does. The two Musts were rules for work that was planned, and both are done with [#58]: the credential headers (`Authorization`, `Proxy-Authorization`, `Cookie`, `Set-Cookie`) are never stored as metadata, and only the headers that the options name are stored, because credentials also travel under names that no list knows (e.g., `X-Api-Key`).
* **Should:** three things, each with an issue:
  * `WWW-Authenticate` on 401 and 403, with the reason why a token failed ([#71]);
  * a correlation identifier (`X-Request-ID`, `X-Correlation-ID`, `Request-Id`) of the response as metadata ([#44]); no framework reads it, and forwarding one is the work of *Microsoft.AspNetCore.HeaderPropagation*, not of this package. Decided since, and done with [#58]: it is not read by default, only when the application configures it;
  * the trace of the current `Activity` as metadata; `traceparent` itself is read by ASP.NET Core and sent by `HttpClient` ([#83]; split from [#45], which was closed on 2026-12-02).
* **Could:**
  * the headers that RFC 9110 ties to the status code of an error: `Allow` (405), `Location` (3xx), `Content-Range` (416), `Proxy-Authenticate` (407), `Upgrade` (426) and the `Accept…` headers (415), as one rule and not as a list ([#72]; see [Notes for the design](#notes-for-the-design));
  * rate limits and retries: `retry-after-ms` and `x-ms-retry-after-ms` ([#60], done), and the `X-RateLimit-…` headers per client ([#120], done since 2026-12-16); the `RateLimit` fields once they are an RFC ([#82]);
  * any header that an application names, as a metadata entry under a key that it chooses ([#58], done);
  * with other features: `ETag` and `Last-Modified` ([#59]), `Content-Disposition` ([#57]), `Preference-Applied` ([#53]);
  * six findings that no issue covered, each with an issue of its own now: `Proxy-Status` ([#63], skipped for now since 2026-12-15), `Date` against the difference of the clocks ([#64], done since 2026-12-15), an option that sends `Accept` ([#65], not planned since 2026-12-16), `Content-Language` ([#66]), a `Content-Encoding` that is still there ([#67]), and `Deprecation` with `Sunset` ([#68]); see [Issues opened from the survey](#issues-opened-from-the-survey).
* **No:** every other header. They are the work of `HttpClient` and its handlers, of the application, of a browser, or of another protocol. Nothing about the request is stored either, as [#58] decided: not its method, not its URI, and not `Idempotency-Key`, the `Repeatability-…` headers or `X-HTTP-Method-Override`.
* **Headers outside the RFCs:** yes, and they are the ones that matter most here. Three kinds exist: standards of other organizations (W3C, WHATWG, OASIS), Internet-Drafts that are not RFCs yet (`RateLimit`, `Idempotency-Key`), and names that are a standard only by use (`X-Request-ID`, `X-RateLimit-…`, `X-Forwarded-For`, the headers of the cloud providers). Two of the three Shoulds are in this group.
* **In the frameworks:** the trace context is built in, from the incoming request to the outgoing one; a correlation ID header is not, and nothing reads a header of a response. See [Correlation and trace headers in the frameworks](#correlation-and-trace-headers-in-the-frameworks).
* **Against the issues:** the plans cover the headers well. The survey corrected two facts ([#60]: the draft is at revision 12 and changed again; [#45]: `traceresponse` is gone), confirmed one that [#45] left open (.NET sends the trace headers, and .NET 10 also `baggage`), added headers that [#58] and [#60] did not name, and found the six gaps above. All of it was written into the issues on 2026-12-01, and the plan of [#58] was decided the same day; see [Decisions of 2026-12-01](#decisions-of-2026-12-01). The list of the headers by verdict, with their issues, is [#70]. Some issues were closed, split or added on 2026-12-02; see [Changes of 2026-12-02](#changes-of-2026-12-02). [#63] was skipped for now on 2026-12-15; see [Changes of 2026-12-15](#changes-of-2026-12-15). [#65] was not planned and [#120] was done on 2026-12-16; see [Changes of 2026-12-16](#changes-of-2026-12-16).

## How to read the tables
**Source of the names.** The [HTTP Field Name Registry](https://www.iana.org/assignments/http-fields/http-fields.xhtml) of IANA, in its state of 2026-11-02: 259 names, of which 173 are defined by an RFC (table 1) and 86 by another organization (table 2). Every name of the registry is in exactly one table. Table 2 adds the headers that are in no registry. An RFC that was approved but is not published yet counts as an RFC and is marked.

**Verdicts.** What the package does with a header by default:

| Verdict | Meaning |
| --- | --- |
| **Done** | The package reads it today. |
| **Must** | Without it, a result can be wrong or unsafe. |
| **Should** | It has one clear meaning for an error, and reading it is cheap and safe: on by default. |
| **Could** | It helps some callers: behind an option, together with another feature, or as a recipe in the guides. |
| **No** | Not the work of this package. |

**Columns.** *In* says where the header appears: in a request, in a response, or in both. *Issue* names the open issues that plan the header.

**Order.** By relevance to the package, not by the alphabet or by the number of the RFC: the verdicts from Done to No, and inside a verdict what the package mainly does first. The tables of the headers without a role follow the order of the registry.

**Names.** A header name ignores case. The tables write a name as its specification does, and the names of the registry as the registry does (e.g., `Traceparent`, which the specification writes `traceparent`).

## Table 1: headers defined by an RFC
The 173 names of the registry whose reference is an RFC: 29 with a role for the package, and 144 without one.

### 1.1 Headers with a role for the package
| Header | In | Usage | RFC | By default | Issue |
| --- | --- | --- | --- | --- | --- |
| `Content-Type` | response | The media type and the character set of the content. | [RFC 9110, section 8.3](https://www.rfc-editor.org/rfc/rfc9110#section-8.3) | **Done.** Decides whether the body of an error is read as problem details (`application/json` or a `+json` suffix; without the header, a body that is a JSON object), and the character set that the content is read in. | [#56], [#57] |
| `Retry-After` | response | How long to wait before the next request: a delay in seconds or an HTTP-date. | [RFC 9110, section 10.2.3](https://www.rfc-editor.org/rfc/rfc9110#section-10.2.3); [RFC 6585, section 4](https://www.rfc-editor.org/rfc/rfc6585#section-4) | **Done.** The retry hint of the error on every 4xx and 5xx, as the `RetryAfter` item of the Resilience abstractions; see [Retry Hint](guides/retry-hint.md). | [#31] (closed), [#80], [#60] |
| `Content-Length` | response | The length of the content in bytes. | [RFC 9110, section 8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | **Done.** A success with a length of zero is a response without content: the error `InvalidSuccessContent`, without a read. A response without the header (e.g., a chunked one) is read to find out. | [#53], [#54] |
| `Date` | response | When the server created the message, by its own clock. | [RFC 9110, section 6.6.1](https://www.rfc-editor.org/rfc/rfc9110#section-6.6.1) | **Done.** Corrects a `Retry-After` that is a date for the difference between the two clocks: the wait is that date minus `Date`, counted from when the response was received, and stored as a date on the clock of this machine; see [A date and the clock of the server](guides/retry-hint.md#a-date-and-the-clock-of-the-server). The same is planned for a reset time of the rate-limit headers ([#120]). | [#64], [#120] |
| `Age` | response | The seconds since the response was created or checked at the origin: a response with it came from a cache. | [RFC 9111, section 5.1](https://www.rfc-editor.org/rfc/rfc9111#section-5.1) | **Done.** Its `Date` is that of the origin, not of when the response was sent: with an `Age`, a `Retry-After` that is a date is stored as it is, without the correction by `Date`. | [#64] |
| `Authorization`, `Proxy-Authorization` | request | The credentials of the client for the server, and for a proxy. | [RFC 9110, section 11.6.2](https://www.rfc-editor.org/rfc/rfc9110#section-11.6.2); [RFC 9110, section 11.7.2](https://www.rfc-editor.org/rfc/rfc9110#section-11.7.2) | **Must.** Never stored: metadata is logged, and it is written into the problem details that other services read. Done with [#58]: naming one of them among the headers to store throws an `ArgumentException`, as do `Authentication-Info` and `Proxy-Authentication-Info`, and the headers of a request are never read. | [#58] |
| `Cookie`, `Set-Cookie` | both | `Cookie` sends the stored cookies with a request; `Set-Cookie` stores one. Both hold session identifiers. | [RFC 6265, section 4.2](https://www.rfc-editor.org/rfc/rfc6265#section-4.2); [RFC 6265, section 4.1](https://www.rfc-editor.org/rfc/rfc6265#section-4.1); to be replaced by [draft-ietf-httpbis-rfc6265bis-22](https://datatracker.ietf.org/doc/draft-ietf-httpbis-rfc6265bis/) (approved, not published yet) | **Must.** Never stored, as the credentials above. | [#58] |
| `WWW-Authenticate` | response | The challenges of a 401, which must have one. A Bearer challenge says why the token failed: `error` (`invalid_token`, `insufficient_scope`), `error_description` and `scope`. | [RFC 9110, section 11.6.1](https://www.rfc-editor.org/rfc/rfc9110#section-11.6.1); [RFC 6750, section 3](https://www.rfc-editor.org/rfc/rfc6750#section-3); [RFC 9470, section 3](https://www.rfc-editor.org/rfc/rfc9470#section-3); [RFC 9728, section 5.1](https://www.rfc-editor.org/rfc/rfc9728#section-5.1) | **Should.** On 401, and on 403 (where a Bearer challenge reports `insufficient_scope`): the scheme and the `error`, `error_description` and `scope` parameters as metadata. The caller can then tell a token that expired (get a new one, repeat the request) from a request that no new token fixes. The newer parameters (`acr_values` and `max_age` of the step-up challenge, `resource_metadata`) show that the reader has to keep the parameters that it does not know. | [#71] |
| `Allow` | response | The methods that the resource supports. A 405 must have it. | [RFC 9110, section 10.2.1](https://www.rfc-editor.org/rfc/rfc9110#section-10.2.1) | **Could.** On 405, as metadata. In .NET it is a header of the content (`response.Content.Headers.Allow`). | [#72] |
| `Location` | response | The target of a redirect (3xx), or the URI of the resource that a 201 created. | [RFC 9110, section 10.2.2](https://www.rfc-editor.org/rfc/rfc9110#section-10.2.2) | **Could.** On a 3xx that reaches the caller, as metadata, resolved against the URI of the request. A redirect reaches the caller when `AllowAutoRedirect` is off, when the limit of the redirects is used up, and always from HTTPS to HTTP, which `HttpClient` does not follow. | [#72], [#59] |
| `Content-Range` | response | The range in the content. On 416: the current length of the representation (`bytes */1234`). | [RFC 9110, section 14.4](https://www.rfc-editor.org/rfc/rfc9110#section-14.4) | **Could.** On 416, as metadata. A header of the content in .NET. | [#72] |
| `Proxy-Authenticate` | response | The challenges of a proxy. A 407 must have it. | [RFC 9110, section 11.7.1](https://www.rfc-editor.org/rfc/rfc9110#section-11.7.1) | **Could.** On 407, with the reader of `WWW-Authenticate`. | [#72], [#71] |
| `Upgrade` | both | The protocols to switch to. A 426 must say which protocol the server requires. In a request, the handler sets it. | [RFC 9110, section 7.8](https://www.rfc-editor.org/rfc/rfc9110#section-7.8) | **Could.** On 426, as metadata. | [#72] |
| `Accept` | both | In a request: the media types that the client prefers. In a 415 response: the media types that the server accepts (RFC 9110, section 15.5.16). | [RFC 9110, section 12.5.1](https://www.rfc-editor.org/rfc/rfc9110#section-12.5.1) | **Could,** for reading: on 415, as metadata. **Sending is not planned** (2026-12-16): the application sets `Accept` itself; see [Changes of 2026-12-16](#changes-of-2026-12-16). | [#72]; [#65] for sending |
| `Accept-Encoding` | both | In a request: the content codings that the client accepts (the handler sets it when it decompresses). In a 415 response: the codings that the server accepts in a request. | [RFC 9110, section 12.5.3](https://www.rfc-editor.org/rfc/rfc9110#section-12.5.3) | **Could.** On 415, as metadata. | [#72] |
| `Accept-Patch` | response | The formats of a patch document that the resource accepts. A 415 answer to a `PATCH` should have it. | [RFC 5789, section 3.1](https://www.rfc-editor.org/rfc/rfc5789#section-3.1) | **Could.** On 415, as metadata. | [#72] |
| `Accept-Query` | response | The formats of a query that the resource accepts for the `QUERY` method. | [RFC 10008, section 3](https://www.rfc-editor.org/rfc/rfc10008#section-3) | **Could.** On 415, as metadata. | [#72] |
| `Proxy-Status` | response | What each intermediary on the path did, and why a proxy or a gateway wrote the response itself: `error` (e.g., `connection_timeout`, `dns_error`, `destination_unavailable`), `received-status`, `details`. | [RFC 9209, section 2](https://www.rfc-editor.org/rfc/rfc9209#section-2) | **Could.** On any error, most useful on 502, 503 and 504: the name of the intermediary and its `error` as metadata. It is the standard answer to “did the gateway fail, or the service behind it?”. It needs a parser of structured fields ([RFC 9651](https://www.rfc-editor.org/rfc/rfc9651)); see [Notes for the design](#notes-for-the-design). **Skipped for now (2026-12-15):** rare in practice; see [Changes of 2026-12-15](#changes-of-2026-12-15). | [#63] |
| `Content-Language` | response | The language of the content. | [RFC 9110, section 8.5](https://www.rfc-editor.org/rfc/rfc9110#section-8.5) | **Could.** As metadata: the language of the `title` and the `detail` of problem details, which a server can localize ([RFC 9457, section 3.1.3](https://www.rfc-editor.org/rfc/rfc9457#section-3.1.3)). | [#66], [#58] |
| `Content-Encoding` | response | The content codings of the content (e.g., `gzip`, `br`, `zstd`). | [RFC 9110, section 8.4](https://www.rfc-editor.org/rfc/rfc9110#section-8.4) | **Could.** No decoding: that is the work of the handler, which removes a coding from the header when it has decoded it. A header that is still there means that the content is still encoded (`AutomaticDecompression` is off, or the coding is unknown), so the error could say that, where it reports invalid JSON today. | [#67], [#54], [#57] |
| `ETag` | response | The entity tag of the selected representation, the validator of conditional requests. | [RFC 9110, section 8.8.3](https://www.rfc-editor.org/rfc/rfc9110#section-8.8.3) | **Could.** With the status codes of conditional requests (304, 412): the current tag for the caller. | [#59], [#58] |
| `Last-Modified` | response | When the selected representation was last changed; the weaker validator. | [RFC 9110, section 8.8.2](https://www.rfc-editor.org/rfc/rfc9110#section-8.8.2) | **Could.** As `ETag`. | [#59] |
| `Content-Disposition` | response | Whether the content is shown or saved, and the name of the file. | [RFC 6266, section 4](https://www.rfc-editor.org/rfc/rfc6266#section-4) | **Could.** With the raw content of a success: the file name of a download. | [#57] |
| `Prefer`, `Preference-Applied` | both | `Prefer` asks for optional behaviour, e.g., `return=minimal` (no body) or `return=representation`; `Preference-Applied` says what the server did. | [RFC 7240, section 2](https://www.rfc-editor.org/rfc/rfc7240#section-2); [RFC 7240, section 3](https://www.rfc-editor.org/rfc/rfc7240#section-3) | **Could.** With the absent value: `Preference-Applied: return=minimal` on a success means that a missing body was asked for, not that the content is invalid. | [#53] |
| `Deprecation` | response | The resource is deprecated, or will be from the given date. | [RFC 9745, section 2](https://www.rfc-editor.org/rfc/rfc9745#section-2) | **Could.** It comes mostly with a success, and a successful result has no metadata to carry it. A place for it is an event of the current activity or a log entry, not the result. The package has no telemetry of its own ([#45], closed), so the channel is a question of [#84]. | [#68], [#84] |
| `Sunset` | response | The date after which the resource is expected to stop answering. | [RFC 8594, section 3](https://www.rfc-editor.org/rfc/rfc8594#section-3) | **Could.** As `Deprecation`. | [#68], [#84] |

### 1.2 Headers without a role
The verdict of every header in this section is **No**. Each group says why.

#### Handled by `HttpClient` and its handlers
The connection, the framing of a message and the transfer of its content. `SocketsHttpHandler` reads and writes these; the package gets the response when that work is done.

| Header | In | Usage | RFC |
| --- | --- | --- | --- |
| `ALPN` | request | The application protocols that will be used inside a `CONNECT` tunnel. | [RFC 7639, section 2](https://www.rfc-editor.org/rfc/rfc7639#section-2) |
| `Alt-Svc` | response | Another server or protocol for the same origin (e.g., HTTP/3). `SocketsHttpHandler` reads it. | [RFC 7838, section 3](https://www.rfc-editor.org/rfc/rfc7838#section-3) |
| `Alt-Used` | request | The alternative service that the client uses. | [RFC 7838, section 5](https://www.rfc-editor.org/rfc/rfc7838#section-5) |
| `Available-Dictionary` | request | The hash of the best compression dictionary that the client has. | [RFC 9842, section 2.2](https://www.rfc-editor.org/rfc/rfc9842#section-2.2) |
| `Capsule-Protocol` | both | The data stream of the request uses the capsule protocol. | [RFC 9297](https://www.rfc-editor.org/rfc/rfc9297) |
| `Close` | both | A reserved name, so that `Connection: close` is not mistaken for a header. | [RFC 9112, section 9.6](https://www.rfc-editor.org/rfc/rfc9112#section-9.6) |
| `Connection` | both | The options of this connection, and the headers that are only for the next hop. | [RFC 9110, section 7.6.1](https://www.rfc-editor.org/rfc/rfc9110#section-7.6.1) |
| `Dictionary-ID` | request | The identifier that the server gave to that dictionary. | [RFC 9842, section 2.3](https://www.rfc-editor.org/rfc/rfc9842#section-2.3) |
| `Early-Data` | request | Set by an intermediary: the request came in TLS early data and may be a replay (see `425 Too Early`). | [RFC 8470, section 5.1](https://www.rfc-editor.org/rfc/rfc8470#section-5.1) |
| `Expect` | request | `100-continue`: the client waits for a go-ahead before it sends the content. | [RFC 9110, section 10.1.1](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.1) |
| `Host` | request | The host and the port of the target URI. | [RFC 9110, section 7.2](https://www.rfc-editor.org/rfc/rfc9110#section-7.2) |
| `Incremental` | both | Asks the intermediaries to forward the message in parts as it arrives, not buffered (e.g., for a stream of events). | [RFC 10036](https://www.rfc-editor.org/rfc/rfc10036) |
| `Keep-Alive` | both | The parameters of a persistent connection (timeout, maximum of requests). | [RFC 2068](https://www.rfc-editor.org/rfc/rfc2068) |
| `Max-Forwards` | request | The limit of the hops of a `TRACE` or an `OPTIONS` request. | [RFC 9110, section 7.6.2](https://www.rfc-editor.org/rfc/rfc9110#section-7.6.2) |
| `MIME-Version` | both | The version of MIME of a message that came through a mail gateway. HTTP does not use it. | [RFC 9112, appendix B.1](https://www.rfc-editor.org/rfc/rfc9112#appendix-B.1) |
| `Priority` | both | The urgency of a response and whether it can be processed in parts. | [RFC 9218, section 5](https://www.rfc-editor.org/rfc/rfc9218#section-5) |
| `TE` | request | The transfer codings that the client accepts, and whether it accepts trailers. | [RFC 9110, section 10.1.4](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.4) |
| `Trailer` | both | The names of the fields that follow the content as trailers. .NET gives them in `HttpResponseMessage.TrailingHeaders`. | [RFC 9110, section 6.6.2](https://www.rfc-editor.org/rfc/rfc9110#section-6.6.2) |
| `Transfer-Encoding` | both | The transfer codings of the message, e.g., `chunked`. | [RFC 9112, section 6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) |
| `Use-As-Dictionary` | response | The response can be the compression dictionary of later requests. | [RFC 9842, section 2.1](https://www.rfc-editor.org/rfc/rfc9842#section-2.1) |

#### Set or read by the application
What a request asks for and what a response says about its content. The caller knows why it sent the request, so these stay with the caller; any of them can become metadata once the options name the headers to store ([#58]). Which of them an application forwards from the request that it received is in [Forwarding a header](#forwarding-a-header-microsoftaspnetcoreheaderpropagation).

| Header | In | Usage | RFC |
| --- | --- | --- | --- |
| `Accept-CH` | response | The client hints that the server wants in the next requests (browsers). | [RFC 8942, section 3.1](https://www.rfc-editor.org/rfc/rfc8942#section-3.1) |
| `Accept-Datetime` | request | Memento: the time of the state of the resource that the client asks for. | [RFC 7089](https://www.rfc-editor.org/rfc/rfc7089) |
| `Accept-Language` | request | The languages that the client prefers, e.g., for the `title` and the `detail` of problem details. An application forwards it ([#44]). | [RFC 9110, section 12.5.4](https://www.rfc-editor.org/rfc/rfc9110#section-12.5.4) |
| `Accept-Ranges` | response | Whether the resource supports range requests. | [RFC 9110, section 14.3](https://www.rfc-editor.org/rfc/rfc9110#section-14.3) |
| `Content-Location` | response | The URI of the representation in the content. | [RFC 9110, section 8.7](https://www.rfc-editor.org/rfc/rfc9110#section-8.7) |
| `Forwarded` | request | What a proxy changed or lost: the address of the client, the original host and scheme. The standard for the `X-Forwarded-*` headers of table 2. | [RFC 7239, section 4](https://www.rfc-editor.org/rfc/rfc7239#section-4) |
| `From` | request | An e-mail address of the person who is responsible for an automated client. | [RFC 9110, section 10.1.2](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.2) |
| `If-Match` | request | Makes the request conditional on a current `ETag`: a lost update fails with 412 ([#59]). | [RFC 9110, section 13.1.1](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.1) |
| `If-Modified-Since` | request | As `If-None-Match`, by the date of the last change ([#59]). | [RFC 9110, section 13.1.3](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.3) |
| `If-None-Match` | request | Makes the request conditional on no matching `ETag`: a `GET` of an unchanged resource answers 304 ([#59]). | [RFC 9110, section 13.1.2](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.2) |
| `If-Range` | request | Makes a range request conditional: the whole representation when it changed. | [RFC 9110, section 13.1.5](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.5) |
| `If-Unmodified-Since` | request | As `If-Match`, by the date of the last change ([#59]). | [RFC 9110, section 13.1.4](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.4) |
| `Link` | response | Typed links to other resources: the pages of a list (`next`, `prev`), `deprecation`, `sunset`, and `blocked-by` on a 451 (RFC 7725). | [RFC 8288, section 3](https://www.rfc-editor.org/rfc/rfc8288#section-3) |
| `Link-Template` | response | As `Link`, with a URI template. | [RFC 9652, section 2](https://www.rfc-editor.org/rfc/rfc9652#section-2) |
| `Memento-Datetime` | response | Memento: the time of the state that the response holds. | [RFC 7089](https://www.rfc-editor.org/rfc/rfc7089) |
| `Origin` | request | The origin that caused the request (CORS, `POST` from a browser). | [RFC 6454, section 7](https://www.rfc-editor.org/rfc/rfc6454#section-7) |
| `Range` | request | The part of the representation that the client asks for. | [RFC 9110, section 14.2](https://www.rfc-editor.org/rfc/rfc9110#section-14.2) |
| `Referer` | request | The URI of the resource that the target URI was taken from. | [RFC 9110, section 10.1.3](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.3) |
| `Server` | response | The software of the origin server. | [RFC 9110, section 10.2.4](https://www.rfc-editor.org/rfc/rfc9110#section-10.2.4) |
| `User-Agent` | request | The software that sends the request. `HttpClient` sends none unless the application sets it. | [RFC 9110, section 10.1.5](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.5) |
| `Via` | both | The intermediaries that the message passed. In a response it shows that a proxy or a gateway is on the path. | [RFC 9110, section 7.6.3](https://www.rfc-editor.org/rfc/rfc9110#section-7.6.3) |

#### Authentication, integrity and security of the transport
Read and written by an authentication handler, a signing handler or the TLS stack. The package neither sends credentials nor verifies a message. Most of these carry secrets or tokens, so the rule of the credential headers in table 1.1 applies to them too: they are never stored.

| Header | In | Usage | RFC |
| --- | --- | --- | --- |
| `Accept-Signature` | both | Asks the other side to sign its message, and says how. | [RFC 9421, section 5.1](https://www.rfc-editor.org/rfc/rfc9421#section-5.1) |
| `Authentication-Control` | response | Options of the authentication for interactive clients (e.g., a redirect after a login). | [RFC 8053, section 4](https://www.rfc-editor.org/rfc/rfc8053#section-4) |
| `Authentication-Info` | response | What an authentication scheme tells the client after a successful authentication (e.g., the next nonce of Digest). | [RFC 9110, section 11.6.3](https://www.rfc-editor.org/rfc/rfc9110#section-11.6.3) |
| `Client-Cert` | request | The client certificate of a TLS connection that a reverse proxy ended, passed on to the origin server. | [RFC 9440, section 2](https://www.rfc-editor.org/rfc/rfc9440#section-2) |
| `Client-Cert-Chain` | request | The chain of that certificate. | [RFC 9440, section 2](https://www.rfc-editor.org/rfc/rfc9440#section-2) |
| `Concealed-Auth-Export` | request | Passes the key material of the Concealed authentication scheme from a proxy to its backend. | [RFC 9729](https://www.rfc-editor.org/rfc/rfc9729) |
| `Content-Digest` | both | A digest of the content of the message, to detect damage. | [RFC 9530, section 2](https://www.rfc-editor.org/rfc/rfc9530#section-2) |
| `Detached-JWS` | request | GNAP: the detached JWS signature of the request. | [RFC 9635](https://www.rfc-editor.org/rfc/rfc9635) |
| `DPoP` | request | The proof that the client holds the key that an OAuth access token is bound to. | [RFC 9449, section 4.1](https://www.rfc-editor.org/rfc/rfc9449#section-4.1) |
| `DPoP-Nonce` | response | A nonce of the server for the next DPoP proof. With `WWW-Authenticate: DPoP error="use_dpop_nonce"`, a 401 is repeated with the nonce: the work of the handler that signs the requests. | [RFC 9449, section 8](https://www.rfc-editor.org/rfc/rfc9449#section-8) |
| `Hobareg` | response | HOBA: the state of the registration of a key. | [RFC 7486, section 6.1.1](https://www.rfc-editor.org/rfc/rfc7486#section-6.1.1) |
| `Include-Referred-Token-Binding-ID` | response | Token Binding: asks the client to reveal the binding of another server after a redirect. | [RFC 8473](https://www.rfc-editor.org/rfc/rfc8473) |
| `Optional-WWW-Authenticate` | response | A challenge on a response that is not a 401: the authentication is optional. | [RFC 8053, section 3](https://www.rfc-editor.org/rfc/rfc8053#section-3) |
| `OSCORE` | both | Carries an OSCORE message (object security of CoAP) over HTTP. | [RFC 8613, section 11.1](https://www.rfc-editor.org/rfc/rfc8613#section-11.1) |
| `Proxy-Authentication-Info` | response | As `Authentication-Info`, for the authentication at a proxy. | [RFC 9110, section 11.7.3](https://www.rfc-editor.org/rfc/rfc9110#section-11.7.3) |
| `Public-Key-Pins` | response | HPKP: the public keys that the host may use. Browsers removed their support. | [RFC 7469](https://www.rfc-editor.org/rfc/rfc7469) |
| `Public-Key-Pins-Report-Only` | response | As `Public-Key-Pins`, only reported. | [RFC 7469](https://www.rfc-editor.org/rfc/rfc7469) |
| `Repr-Digest` | both | A digest of the selected representation. | [RFC 9530, section 3](https://www.rfc-editor.org/rfc/rfc9530#section-3) |
| `Sec-Token-Binding` | request | Token Binding: the proof of the key that tokens and cookies are bound to. | [RFC 8473](https://www.rfc-editor.org/rfc/rfc8473) |
| `Signature` | both | The signatures of the message. | [RFC 9421, section 4.2](https://www.rfc-editor.org/rfc/rfc9421#section-4.2) |
| `Signature-Input` | both | The components and the parameters that each signature covers. | [RFC 9421, section 4.1](https://www.rfc-editor.org/rfc/rfc9421#section-4.1) |
| `Strict-Transport-Security` | response | HSTS: use only HTTPS for this host from now on. A browser keeps the rule; `HttpClient` does not. | [RFC 6797, section 6.1](https://www.rfc-editor.org/rfc/rfc6797#section-6.1) |
| `Unencoded-Digest` | both | A digest of the representation before its content codings. | [draft-ietf-httpbis-unencoded-digest-05](https://datatracker.ietf.org/doc/draft-ietf-httpbis-unencoded-digest/) (approved, not published yet) |
| `Want-Content-Digest` | both | Asks the other side for a `Content-Digest`, with the preferred algorithms. | [RFC 9530, section 4](https://www.rfc-editor.org/rfc/rfc9530#section-4) |
| `Want-Repr-Digest` | both | Asks the other side for a `Repr-Digest`. | [RFC 9530, section 4](https://www.rfc-editor.org/rfc/rfc9530#section-4) |
| `Want-Unencoded-Digest` | both | Asks the other side for an `Unencoded-Digest`. | [draft-ietf-httpbis-unencoded-digest-05](https://datatracker.ietf.org/doc/draft-ietf-httpbis-unencoded-digest/) (approved, not published yet) |

#### Caching
`HttpClient` has no cache, so these do not change what the package reads. A response that a shared cache or a CDN answered is mapped like any other.

| Header | In | Usage | RFC |
| --- | --- | --- | --- |
| `Cache-Control` | both | The directives for the caches on the path. | [RFC 9111, section 5.2](https://www.rfc-editor.org/rfc/rfc9111#section-5.2) |
| `Cache-Group-Invalidation` | response | The groups whose stored responses are now invalid. | [RFC 9875, section 3](https://www.rfc-editor.org/rfc/rfc9875#section-3) |
| `Cache-Groups` | response | The groups that a stored response belongs to. | [RFC 9875, section 2](https://www.rfc-editor.org/rfc/rfc9875#section-2) |
| `Cache-Status` | response | How each cache on the path handled the request (hit, miss, forwarded). | [RFC 9211, section 2](https://www.rfc-editor.org/rfc/rfc9211#section-2) |
| `CDN-Cache-Control` | response | Cache directives only for content delivery networks. | [RFC 9213, section 2](https://www.rfc-editor.org/rfc/rfc9213#section-2) |
| `CDN-Loop` | request | The CDNs that the request passed, to detect a loop. | [RFC 8586, section 2](https://www.rfc-editor.org/rfc/rfc8586#section-2) |
| `Expires` | response | The time after which the response is stale. | [RFC 9111, section 5.3](https://www.rfc-editor.org/rfc/rfc9111#section-5.3) |
| `No-Vary-Search` | response | The query parameters that do not change the response. | [draft-ietf-httpbis-no-vary-search-10](https://datatracker.ietf.org/doc/draft-ietf-httpbis-no-vary-search/) (approved, not published yet) |
| `Vary` | response | The request headers that selected this representation. | [RFC 9110, section 12.5.5](https://www.rfc-editor.org/rfc/rfc9110#section-12.5.5) |

#### Other protocols on top of HTTP
Headers of WebDAV, CalDAV, WebSocket, Web Push, ACME, MASQUE and other protocols. A client of such a protocol reads them; they say nothing that changes an error of this package.

| Header | In | Usage | RFC |
| --- | --- | --- | --- |
| `A-IM` | request | Delta encoding: the instance manipulations that the client accepts. | [RFC 3229](https://www.rfc-editor.org/rfc/rfc3229) |
| `Accept-Additions` | request | HTCPCP, the coffee pot protocol of 1 April 1998: the additions to the coffee. | [RFC 2324](https://www.rfc-editor.org/rfc/rfc2324) |
| `Accept-Features` | request | Transparent content negotiation: the features that the client supports. | [RFC 2295](https://www.rfc-editor.org/rfc/rfc2295) |
| `Alternates` | response | Transparent content negotiation: the list of the variants. | [RFC 2295](https://www.rfc-editor.org/rfc/rfc2295) |
| `Apply-To-Redirect-Ref` | request | WebDAV redirect references: apply the method to the reference, not to its target. | [RFC 4437](https://www.rfc-editor.org/rfc/rfc4437) |
| `Cal-Managed-ID` | response | CalDAV: the identifier of a managed attachment. | [RFC 8607, section 5.1](https://www.rfc-editor.org/rfc/rfc8607#section-5.1) |
| `CalDAV-Timezones` | request | CalDAV: whether the server sends the definitions of the time zones. | [RFC 7809, section 7.1](https://www.rfc-editor.org/rfc/rfc7809#section-7.1) |
| `Cert-Not-After` | response | ACME STAR: the end of that validity. | [RFC 8739, section 3.3](https://www.rfc-editor.org/rfc/rfc8739#section-3.3) |
| `Cert-Not-Before` | response | ACME STAR: the start of the validity of a short-term certificate. | [RFC 8739, section 3.3](https://www.rfc-editor.org/rfc/rfc8739#section-3.3) |
| `Connect-UDP-Bind` | both | MASQUE: asks a proxy to bind a UDP socket that many peers can reach. | [draft-ietf-masque-connect-udp-listen-16](https://datatracker.ietf.org/doc/draft-ietf-masque-connect-udp-listen/) (approved, not published yet) |
| `DASL` | response | WebDAV `SEARCH`: the query grammars that the resource supports. | [RFC 5323](https://www.rfc-editor.org/rfc/rfc5323) |
| `DAV` | response | WebDAV: the compliance classes that the resource supports. | [RFC 4918](https://www.rfc-editor.org/rfc/rfc4918) |
| `Delta-Base` | response | Delta encoding: the entity tag of the base of a delta. | [RFC 3229](https://www.rfc-editor.org/rfc/rfc3229) |
| `Depth` | request | WebDAV: how deep a method goes into a collection. | [RFC 4918](https://www.rfc-editor.org/rfc/rfc4918) |
| `Destination` | request | WebDAV: the target of `COPY` and `MOVE`. | [RFC 4918](https://www.rfc-editor.org/rfc/rfc4918) |
| `EDIINT-Features` | both | AS2 (EDI over HTTP): the optional features that an application supports. Provisional in the registry. | [RFC 6017](https://www.rfc-editor.org/rfc/rfc6017) |
| `If` | request | WebDAV: a condition on lock tokens and entity tags. | [RFC 4918](https://www.rfc-editor.org/rfc/rfc4918) |
| `If-Schedule-Tag-Match` | request | CalDAV scheduling: a condition on that tag. | [RFC 6638, section 8.3](https://www.rfc-editor.org/rfc/rfc6638#section-8.3) |
| `IM` | response | Delta encoding: the instance manipulations that were applied. | [RFC 3229](https://www.rfc-editor.org/rfc/rfc3229) |
| `Label` | request | WebDAV versioning: selects a version by its label. | [RFC 3253](https://www.rfc-editor.org/rfc/rfc3253) |
| `Lock-Token` | both | WebDAV: the token of a lock. | [RFC 4918](https://www.rfc-editor.org/rfc/rfc4918) |
| `Meter` | both | Hit metering: counts of the uses of a cached response, between a cache and the origin. | [RFC 2227](https://www.rfc-editor.org/rfc/rfc2227) |
| `Negotiate` | request | Transparent content negotiation: how the client wants to negotiate. | [RFC 2295](https://www.rfc-editor.org/rfc/rfc2295) |
| `Ordering-Type` | request | WebDAV ordered collections: the ordering of a new collection. | [RFC 3648](https://www.rfc-editor.org/rfc/rfc3648) |
| `Overwrite` | request | WebDAV: whether `COPY` and `MOVE` overwrite the target. | [RFC 4918](https://www.rfc-editor.org/rfc/rfc4918) |
| `Position` | request | WebDAV ordered collections: where a new member goes. | [RFC 3648](https://www.rfc-editor.org/rfc/rfc3648) |
| `Proxy-Public-Address` | response | MASQUE: the public addresses of that socket. | [draft-ietf-masque-connect-udp-listen-16](https://datatracker.ietf.org/doc/draft-ietf-masque-connect-udp-listen/) (approved, not published yet) |
| `Redirect-Ref` | response | WebDAV redirect references: the response comes from a redirect reference. | [RFC 4437](https://www.rfc-editor.org/rfc/rfc4437) |
| `Replay-Nonce` | response | ACME: a nonce against replays, for the next request. | [RFC 8555, section 6.5.1](https://www.rfc-editor.org/rfc/rfc8555#section-6.5.1) |
| `Schedule-Reply` | request | CalDAV scheduling: whether a reply is sent when an event is deleted. | [RFC 6638, section 8.1](https://www.rfc-editor.org/rfc/rfc6638#section-8.1) |
| `Schedule-Tag` | response | CalDAV scheduling: the tag of a scheduling object. | [RFC 6638, section 8.2](https://www.rfc-editor.org/rfc/rfc6638#section-8.2) |
| `Sec-WebSocket-Accept` | response | WebSocket: the answer of the server to that key. | [RFC 6455](https://www.rfc-editor.org/rfc/rfc6455) |
| `Sec-WebSocket-Extensions` | both | WebSocket: the extensions of the connection. | [RFC 6455](https://www.rfc-editor.org/rfc/rfc6455) |
| `Sec-WebSocket-Key` | request | WebSocket: the key of the opening handshake. | [RFC 6455](https://www.rfc-editor.org/rfc/rfc6455) |
| `Sec-WebSocket-Protocol` | both | WebSocket: the subprotocols of the application. | [RFC 6455](https://www.rfc-editor.org/rfc/rfc6455) |
| `Sec-WebSocket-Version` | both | WebSocket: the version of the protocol. | [RFC 6455](https://www.rfc-editor.org/rfc/rfc6455) |
| `Set-Txn` | response | SCIM: on a `202 Accepted` without content, the transaction identifier of the event that will report how the request ended. | [RFC 9967, section 3](https://www.rfc-editor.org/rfc/rfc9967#section-3) |
| `SLUG` | request | Atom Publishing Protocol: a name that the client suggests for a new resource. | [RFC 5023](https://www.rfc-editor.org/rfc/rfc5023) |
| `Status-URI` | response | WebDAV (RFC 2518): the resources that a `102 Processing` response reports on. RFC 4918 removed it. | [RFC 2518](https://www.rfc-editor.org/rfc/rfc2518) |
| `TCN` | response | Transparent content negotiation: the kind of the response. | [RFC 2295](https://www.rfc-editor.org/rfc/rfc2295) |
| `Timeout` | request | WebDAV: the lifetime that the client wants for a lock. | [RFC 4918](https://www.rfc-editor.org/rfc/rfc4918) |
| `Topic` | request | Web Push: a newer message replaces a stored one of the same topic. | [RFC 8030, section 5.4](https://www.rfc-editor.org/rfc/rfc8030#section-5.4) |
| `TTL` | request | Web Push: how long the push service keeps a message. | [RFC 8030, section 5.2](https://www.rfc-editor.org/rfc/rfc8030#section-5.2) |
| `Urgency` | request | Web Push: how urgent a message is. | [RFC 8030, section 5.3](https://www.rfc-editor.org/rfc/rfc8030#section-5.3) |
| `Variant-Vary` | response | Transparent content negotiation: the `Vary` of a variant. | [RFC 2295](https://www.rfc-editor.org/rfc/rfc2295) |

#### Obsoleted, deprecated or historic
Registered so that the names are not used again. Nothing sends them with a meaning that a client can rely on.

| Header | In | Usage | RFC |
| --- | --- | --- | --- |
| `Accept-Charset` | request | Deprecated: the character sets that the client prefers. UTF-8 is everywhere. | [RFC 9110, section 12.5.2](https://www.rfc-editor.org/rfc/rfc9110#section-12.5.2) |
| `C-Ext` | both | Historic, HTTP Extension Framework: the hop-by-hop form of `Ext`. | [RFC 2774](https://www.rfc-editor.org/rfc/rfc2774) |
| `C-Man` | both | Historic, HTTP Extension Framework: a mandatory extension for the next hop. | [RFC 2774](https://www.rfc-editor.org/rfc/rfc2774) |
| `C-Opt` | both | Historic, HTTP Extension Framework: an optional extension for the next hop. | [RFC 2774](https://www.rfc-editor.org/rfc/rfc2774) |
| `Content-Base` | both | Obsoleted: the base URI of relative references in the content. | [RFC 2068](https://www.rfc-editor.org/rfc/rfc2068) |
| `Content-MD5` | both | Obsoleted: an MD5 digest of the content, replaced by `Content-Digest`. | [RFC 2616, section 14.15](https://www.rfc-editor.org/rfc/rfc2616#section-14.15) |
| `Content-Version` | both | Obsoleted: a version tag of the content. | [RFC 2068](https://www.rfc-editor.org/rfc/rfc2068) |
| `Cookie2` | request | Obsoleted: the cookies of RFC 2965. | [RFC 2965](https://www.rfc-editor.org/rfc/rfc2965) |
| `Derived-From` | both | Obsoleted: the version that the content was derived from. | [RFC 2068](https://www.rfc-editor.org/rfc/rfc2068) |
| `Digest` | both | Obsoleted by `Content-Digest` and `Repr-Digest`. | [RFC 3230](https://www.rfc-editor.org/rfc/rfc3230) |
| `Expect-CT` | response | Deprecated: Certificate Transparency is required for the host. Browsers enforce it without the header. | [RFC 9163](https://www.rfc-editor.org/rfc/rfc9163) |
| `Ext` | response | Historic, HTTP Extension Framework: the mandatory extensions were fulfilled. | [RFC 2774](https://www.rfc-editor.org/rfc/rfc2774) |
| `HTTP2-Settings` | request | Obsoleted: the settings of the upgrade from HTTP/1.1 to HTTP/2 in clear text. | [RFC 7540, section 3.2.1](https://www.rfc-editor.org/rfc/rfc7540#section-3.2.1) |
| `Man` | both | Historic, HTTP Extension Framework: a mandatory extension. | [RFC 2774](https://www.rfc-editor.org/rfc/rfc2774) |
| `Opt` | both | Historic, HTTP Extension Framework: an optional extension. | [RFC 2774](https://www.rfc-editor.org/rfc/rfc2774) |
| `Pragma` | both | Deprecated: `no-cache` of HTTP/1.0, replaced by `Cache-Control`. | [RFC 9111, section 5.4](https://www.rfc-editor.org/rfc/rfc9111#section-5.4) |
| `Public` | response | Obsoleted: the methods that the server supports. | [RFC 2068](https://www.rfc-editor.org/rfc/rfc2068) |
| `Safe` | response | Historic: the request that led to the response is safe to repeat. | [RFC 2310](https://www.rfc-editor.org/rfc/rfc2310) |
| `Security-Scheme` | both | Historic: Secure HTTP (S-HTTP). | [RFC 2660](https://www.rfc-editor.org/rfc/rfc2660) |
| `Set-Cookie2` | response | Obsoleted: the cookies of RFC 2965. | [RFC 2965](https://www.rfc-editor.org/rfc/rfc2965) |
| `URI` | response | Obsoleted: other URIs of the resource, replaced by `Location` and `Content-Location`. | [RFC 2068](https://www.rfc-editor.org/rfc/rfc2068) |
| `Want-Digest` | both | Obsoleted by `Want-Content-Digest` and `Want-Repr-Digest`. | [RFC 3230](https://www.rfc-editor.org/rfc/rfc3230) |
| `Warning` | response | Obsoleted: a warning of a cache about a stale or changed response. | [RFC 9111, section 5.5](https://www.rfc-editor.org/rfc/rfc9111#section-5.5) |

## Table 2: headers that no RFC defines
An RFC is not the only kind of standard for a header:

* **Standards of other organizations.** W3C (Trace Context, Server Timing, the security policies of a page), WHATWG (CORS in Fetch, HTML) and OASIS (OData, Repeatable Requests) define headers and register them at IANA: 86 names of the registry have no RFC.
* **Internet-Drafts.** Work of the IETF that is not finished: a draft can change or expire, and it is not in the registry. The `RateLimit` fields and `Idempotency-Key` are here.
* **De facto standards.** Names that many servers send without any specification, mostly with the `X-` prefix: `X-Request-ID`, `X-RateLimit-Limit`, `X-Forwarded-For`. Their meaning can differ from one server to the next. The prefix itself is deprecated for new headers ([RFC 6648](https://www.rfc-editor.org/rfc/rfc6648)).
* **Vendor headers.** Defined by one company for its own services, and a standard for everyone who calls them: `x-ms-request-id`, `x-amzn-RequestId`, `CF-Ray`.

### 2.1 Headers with a role for the package
| Header | In | Usage | Source | By default | Issue |
| --- | --- | --- | --- | --- | --- |
| `X-Api-Key`, `X-Auth-Token`, `X-CSRF-Token`, `Ocp-Apim-Subscription-Key`, `X-Amz-Security-Token` and others | request | Credentials under names that no list can be complete for. | Vendors; no standard | **Must.** Never stored by accident. Done with [#58]: the headers that become metadata are only those that the options name, there is no “all headers” setting, and the headers of a request are never read. | [#58] |
| `X-Request-ID`, `X-Correlation-ID`, `Request-Id` | both | An identifier that connects a request with the logs of the server. Many servers and gateways echo or create one. | De facto; no specification | **Should.** The survey recommended to read the first of these three by default. **Decided otherwise in [#44]:** nothing is read by default, and there is no API of its own. An application adds entries to the `MetadataFromHeaders` of [#58]; the guides show two, `requestId` (`X-Request-ID`, `Request-Id`) and `correlationId` (`X-Correlation-ID`, `Correlation-ID`). The value is untrusted: its length is limited, and control characters are removed. No framework reads these headers of a response. Of an incoming request, ASP.NET Core read `Request-Id` before .NET 10, as the parent of the trace; `X-Request-ID` and `X-Correlation-ID` are read by none. Sending and forwarding stay with the application, e.g., with *Microsoft.AspNetCore.HeaderPropagation*; see [Correlation and trace headers in the frameworks](#correlation-and-trace-headers-in-the-frameworks). | [#44] |
| `traceparent` | request | The trace identifier, the identifier of the parent span and the flags of a distributed trace. | [W3C Trace Context](https://www.w3.org/TR/trace-context/#traceparent-header) (Recommendation, 2021); in the IANA registry | **Should.** Not sent by the package: `HttpClient` sends it for the current `Activity`, which ASP.NET Core starts for every incoming request, and the isolated worker of Azure Functions when its telemetry is set up. What is left is the error: the trace and the span identifier of the `Activity` as metadata, so that an error leads to its trace. The source is the `Activity`, not a header, so there is no untrusted value. A recipe with `ConfigureError` does it today; whether it stays a recipe in the guides or becomes an option is open. | [#83] |
| `x-ms-request-id`, `x-ms-client-request-id`, `x-ms-correlation-request-id` (Azure); `x-amzn-RequestId`, `x-amz-request-id`, `x-amz-id-2`, `X-Amzn-Trace-Id` (AWS); `CF-Ray` (Cloudflare); `X-Cloud-Trace-Context` (Google Cloud); `X-GitHub-Request-Id` | response | The request identifiers of the cloud providers and of large APIs. Their support asks for them. | Vendors | **Could.** Names that the caller adds to an entry of `MetadataFromHeaders` ([#58]), to one of the two entries above or as an entry of its own; no list of the package, as a list of vendors is never complete. | [#44] |
| `Server-Timing` | response | Metrics of the server for one request (name, duration, description). The editor’s draft of Trace Context level 3 puts the trace of the response into it: `Server-Timing: trace;desc=00-…`. | [W3C Server Timing](https://www.w3.org/TR/server-timing/) (Working Draft); in the IANA registry | **Could.** The `trace` metric as the trace of the server, once level 3 is stable, with its format validated before it is stored. The other metrics are not for an error. | [#83] |
| `retry-after-ms`, `x-ms-retry-after-ms` | response | A delay in milliseconds. *Azure.Core* reads both, before `Retry-After`; the SDKs of OpenAI and Anthropic read the first. | Vendors | **Done.** Read by default as the retry hint, before `Retry-After`, on every 4xx and 5xx, in the order of *Azure.Core*. Their meaning is one and clear, unlike `X-RateLimit-Reset`. The hint keeps the fraction of a second. See [A delay in milliseconds](guides/retry-hint.md#a-delay-in-milliseconds). | [#60] |
| `X-RateLimit-Limit`, `X-RateLimit-Remaining`, `X-RateLimit-Reset` (also `X-Rate-Limit-…`, `X-RateLimit-Reset-After`) | response | The limit, what is left of it, and when it is full again. The reset is seconds from now in some APIs, a Unix time in others (GitHub), seconds with a fraction (Discord), a duration such as `6m0s` (OpenAI) or a date (Anthropic). | De facto; no specification | **Done** with [#120]: a reset is read as the retry hint only when an entry of `RateLimitResets` names it with its format (`UnixTime`, `Seconds`, `Date` or `GoDuration`), after `Retry-After`, and only when its remaining header is `0`; never guessed. A Unix time and a date are corrected with `Date`, as a date of `Retry-After` is. `MetadataFromHeaders` stores the limit and what is left of it as text; see [Rate limits](guides/retry-hint.md#rate-limits). | [#120] |
| `RateLimit`, `RateLimit-Policy`, `RateLimit-Partition` | response | The standard form of the above: the quota that is available (`a`) and its window in seconds (`w`), the policies of the server, and how the quota is partitioned. | [draft-ietf-httpapi-ratelimit-headers-12](https://datatracker.ietf.org/doc/draft-ietf-httpapi-ratelimit-headers/) (Internet-Draft, 20 November 2026) | **Could.** After the RFC. Revision 12 renamed the parameters of revision 11 (`r` and `t` became `a` and `w`) and added `RateLimit-Partition`, so a reader written today would be wrong tomorrow. Two rules of the draft are useful now: `Retry-After` takes precedence when both are there, and a client sets its own maximum for a window. | [#82] |
| `x-should-retry`, `Stripe-Should-Retry` | response | The server says whether the request should be repeated (`true` or `false`). The SDKs of OpenAI and Anthropic follow the first, those of Stripe the second. | Vendors | **Done** as a recipe in the guides: `ConfigureError` with the `Retryable` item of the Resilience abstractions; see [The server says whether to retry](guides/retry-hint.md#the-server-says-whether-to-retry). Not read by default. | [#60] |
| `x-ms-error-code` (Azure), `x-amzn-ErrorType` (AWS) | response | The code of the error, as the body has it. It is also there when the body is not (a `HEAD` request, content that cannot be read). | Vendors | **Could.** A configured header: an entry of `MetadataFromHeaders` ([#58]). Not read by default. | [#58] |
| `Accept-Post` | response | The media types that the resource accepts in a `POST`. | [W3C Linked Data Platform 1.0](https://www.w3.org/TR/ldp); in the IANA registry | **Could.** On 415, as metadata, as `Accept-Patch` in table 1.1. | [#72] |
| `Idempotency-Key` | request | A key of the client that makes a `POST` or a `PATCH` safe to repeat: the server answers a repeated key with the first result. | [draft-ietf-httpapi-idempotency-key-header-09](https://datatracker.ietf.org/doc/draft-ietf-httpapi-idempotency-key-header/) (Internet-Draft, 21 November 2026) | **No.** Not sent: the key belongs to one operation of the application, not to one request. Not read: [#58] decided that nothing about the request is stored, not its method either. The errors of the draft (400, 409, 422) are problem details, read today. | [#58] |
| `Repeatability-Request-ID`, `Repeatability-First-Sent`, `Repeatability-Client-ID`, `Repeatability-Result` | both | The same idea, used by Azure: the identifier of the request and when it was first sent; the response says `accepted` or `rejected`. | [OASIS Repeatable Requests 1.0](https://docs.oasis-open.org/odata/repeatable-requests/v1.0/cs01/repeatable-requests-v1.0-cs01.html); provisional in the IANA registry | **No.** As `Idempotency-Key`. | [#58] |
| `X-HTTP-Method-Override` (also `X-HTTP-Method`, `X-Method-Override`) | request | The real method of a request that is sent as a `POST`, where a proxy blocks the others. | De facto; no specification | **No.** The method of the request is not stored ([#58]), so there is no method to override. | [#58] |
| `tracestate` | request | The data of the tracing vendors that travels with `traceparent`. | [W3C Trace Context](https://www.w3.org/TR/trace-context/#tracestate-header) (Recommendation, 2021); in the IANA registry | **No.** Sent by `HttpClient`. Not stored with an error: it is the data of vendors, and it can be large. | [#45] (closed) |
| `baggage` | request | Key-value pairs of the application that travel with a trace. | [W3C Baggage](https://www.w3.org/TR/baggage/) (Candidate Recommendation, 2024) | **No.** Sent by `HttpClient`: the default propagator of .NET 10 is the W3C one, and earlier versions sent `Correlation-Context`. Not stored with an error: it is data of the application, maybe personal. | [#45] (closed) |
| `traceresponse` | response | The trace of the response, in earlier drafts of Trace Context level 2. | W3C working drafts; not in a current specification | **No.** The Candidate Recommendation of level 2 (28 March 2024) does not have it, and the editor’s draft of level 3 uses `Server-Timing` (above). | [#45] (closed) |
| `X-Forwarded-For`, `X-Forwarded-Host`, `X-Forwarded-Proto`, `X-Real-IP` | request | The address of the client and the original host and scheme, added by a proxy. `Forwarded` (RFC 7239) is their standard. | De facto; no specification | **No.** A proxy adds them, and ASP.NET Core reads them. Forwarding them to another service is a decision of the application. | [#44] |
| `Request-Id`, `Correlation-Context` (.NET before W3C); `b3`, `X-B3-TraceId` and others (Zipkin); `uber-trace-id` (Jaeger); `sentry-trace`; `x-datadog-trace-id` | request | The trace headers of the time before Trace Context, and of single vendors. | Vendors | **No.** The propagator of .NET or of the tracing SDK sends them. For an error, the `Activity` has the trace in every format. | [#45] (closed) |

### 2.2 Other headers in use
Common headers that are in no registry and have no role for the package. The verdict of each is **No**. The list is not complete: every vendor has its own.

| Header | In | Usage | Source |
| --- | --- | --- | --- |
| `grpc-status`, `grpc-message` | response | The result of a gRPC call, in the trailers, or in the headers of a response with the status 200 and no content. A gRPC client reads them; the package would see a success. | gRPC over HTTP/2 |
| `Operation-Location`, `Azure-AsyncOperation` | response | Where to ask for the state of a long-running operation, on a 201 or a 202. | Azure REST API guidelines |
| `Upload-Offset`, `Upload-Complete`, `Upload-Length`, `Upload-Limit` | both | Resumable uploads. | [draft-ietf-httpbis-resumable-upload-16](https://datatracker.ietf.org/doc/draft-ietf-httpbis-resumable-upload/) (Internet-Draft) |
| `X-Total-Count`, `X-Pagination` | response | The number of the items of a list, or the data of its pages. `Link` (RFC 8288) is the standard. | De facto |
| `api-version`, `X-Api-Version`, `X-GitHub-Api-Version` | both | The version of the API that the client asks for, or that answered. | Vendors |
| `X-Requested-With` | request | `XMLHttpRequest`: the request comes from a script. Some servers answer such a request with a 401, not with a redirect to a login page. | De facto |
| `X-Powered-By`, `X-AspNet-Version`, `X-Runtime`, `X-Served-By` | response | The software and the instance that answered. | De facto |
| `X-Cache`, `CF-Cache-Status`, `X-Cache-Hits` | response | Whether a CDN answered from its cache. `Cache-Status` (RFC 9211) is the standard. | Vendors |
| `X-Robots-Tag` | response | Instructions for the crawlers of search engines. | De facto |
| `X-XSS-Protection`, `X-UA-Compatible`, `X-DNS-Prefetch-Control`, `X-Download-Options`, `X-Permitted-Cross-Domain-Policies` | response | Switches of single browsers, mostly retired. | Vendors |
| `Upgrade-Insecure-Requests` | request | The browser prefers HTTPS. | W3C Upgrade Insecure Requests |
| `Sec-CH-UA` and the other client hints, `Save-Data`, `DNT` | request | What a browser says about itself and its user. | WICG, W3C |
| `Proxy-Connection` | request | A mistake of old clients for `Connection`. | None |

### 2.3 Registered standards without a role
The names of the registry that no RFC defines, except the 8 of table 2.1. The verdict of each is **No**.

#### Standards for browsers
CORS, the security policies of a page, reporting and privacy, from WHATWG (Fetch, HTML) and W3C. A browser enforces them; `HttpClient` on a server does not, and in Blazor WebAssembly the browser does it before the response reaches .NET. The only trace that they leave for the package is a request that fails without a response ([#52]).

| Header | In | Usage | Source |
| --- | --- | --- | --- |
| `Access-Control-Allow-Credentials` | response | CORS: the response may be read when the request had credentials. | [WHATWG Fetch](https://fetch.spec.whatwg.org/#http-access-control-allow-credentials) |
| `Access-Control-Allow-Headers` | response | CORS: the request headers that the preflight allows. | [WHATWG Fetch](https://fetch.spec.whatwg.org/#http-access-control-allow-headers) |
| `Access-Control-Allow-Methods` | response | CORS: the methods that the preflight allows. | [WHATWG Fetch](https://fetch.spec.whatwg.org/#http-access-control-allow-methods) |
| `Access-Control-Allow-Origin` | response | CORS: the origin that may read the response. | [WHATWG Fetch](https://fetch.spec.whatwg.org/#http-access-control-allow-origin) |
| `Access-Control-Expose-Headers` | response | CORS: the response headers that a script may read. In Blazor WebAssembly, a header that is not listed here is not there for `HttpClient` either. | [WHATWG Fetch](https://fetch.spec.whatwg.org/#http-access-control-expose-headers) |
| `Access-Control-Max-Age` | response | CORS: how long the answer of a preflight may be kept. | [WHATWG Fetch](https://fetch.spec.whatwg.org/#http-access-control-max-age) |
| `Access-Control-Request-Headers` | request | CORS: the headers of the request that a preflight asks for. | [WHATWG Fetch](https://fetch.spec.whatwg.org/#http-access-control-request-headers) |
| `Access-Control-Request-Method` | request | CORS: the method of the request that a preflight asks for. | [WHATWG Fetch](https://fetch.spec.whatwg.org/#http-access-control-request-method) |
| `Activate-Storage-Access` | response | Activates the storage access that was granted before. Provisional in the registry. | [W3C Storage Access Headers](https://privacycg.github.io/storage-access-headers) |
| `AMP-Cache-Transform` | request | An AMP cache asks for a signed exchange. Provisional in the registry. | [AMP-Cache-Transform HTTP request header](https://github.com/ampproject/amphtml/blob/main/docs/spec/amp-cache-transform.md) |
| `Clear-Site-Data` | response | Delete the cookies, the storage and the cache of the site. | [W3C Clear Site Data](https://w3.org/TR/clear-site-data/#header) |
| `Content-Security-Policy` | response | The sources that a page may load scripts, styles and other resources from. | [W3C Content Security Policy Level 3](https://www.w3.org/TR/CSP/#csp-header) |
| `Content-Security-Policy-Report-Only` | response | As `Content-Security-Policy`, only reported. | [W3C Content Security Policy Level 3](https://www.w3.org/TR/CSP/#cspro-header) |
| `Cross-Origin-Embedder-Policy` | response | Which cross-origin resources a document may embed. | [WHATWG HTML](https://html.spec.whatwg.org/multipage/origin.html#cross-origin-embedder-policy) |
| `Cross-Origin-Embedder-Policy-Report-Only` | response | As `Cross-Origin-Embedder-Policy`, only reported. | [WHATWG HTML](https://html.spec.whatwg.org/multipage/origin.html#cross-origin-embedder-policy-report-only) |
| `Cross-Origin-Opener-Policy` | response | Whether a document shares its browsing context group with the windows that it opens. | [WHATWG HTML](https://html.spec.whatwg.org/multipage/origin.html#cross-origin-opener-policy-2) |
| `Cross-Origin-Opener-Policy-Report-Only` | response | As `Cross-Origin-Opener-Policy`, only reported. | [WHATWG HTML](https://html.spec.whatwg.org/multipage/origin.html#cross-origin-opener-policy-report-only) |
| `Cross-Origin-Resource-Policy` | response | Which origins may embed the resource. | [WHATWG Fetch](https://fetch.spec.whatwg.org/#cross-origin-resource-policy-header) |
| `Last-Event-ID` | request | Server-sent events: the last event that the client received before it reconnects. A reader of a stream of events would set it ([#57]). | [WHATWG HTML](https://html.spec.whatwg.org/multipage/server-sent-events.html#last-event-id) |
| `NEL` | response | Network Error Logging: report the network errors of the origin. | [W3C Network Error Logging](https://www.w3.org/TR/network-error-logging/) |
| `Origin-Agent-Cluster` | response | Asks for an agent cluster of the origin alone. | [WHATWG HTML](https://html.spec.whatwg.org/multipage/origin.html#origin-agent-cluster) |
| `Permissions-Policy` | response | The browser features that a page and its frames may use. Provisional in the registry. | [W3C Permissions Policy](https://w3c.github.io/webappsec-permissions-policy) |
| `Ping-From` | request | Hyperlink auditing: the page of the link. | [WHATWG HTML](https://html.spec.whatwg.org/multipage/links.html#ping-from) |
| `Ping-To` | request | Hyperlink auditing: the target of the link. | [WHATWG HTML](https://html.spec.whatwg.org/multipage/links.html#ping-to) |
| `Referrer-Policy` | response | How much of the URL goes into `Referer`. | [W3C Referrer Policy](https://www.w3.org/TR/referrer-policy/#referrer-policy-header) |
| `Refresh` | response | Load a URL after a number of seconds. | [WHATWG HTML](https://html.spec.whatwg.org/multipage/speculative-loading.html#the-refresh-header) |
| `Reporting-Endpoints` | response | The endpoints that reports are sent to. Provisional in the registry. | [W3C Reporting API](https://w3c.github.io/reporting/#header) |
| `Sec-Fetch-Dest` | request | Fetch metadata: what the response will be used for. | [W3C Fetch Metadata Request Headers](https://www.w3.org/TR/fetch-metadata/#sec-fetch-dest-header) |
| `Sec-Fetch-Mode` | request | Fetch metadata: the mode of the request. | [W3C Fetch Metadata Request Headers](https://www.w3.org/TR/fetch-metadata/#sec-fetch-mode-header) |
| `Sec-Fetch-Site` | request | Fetch metadata: the relation of the initiator to the target. | [W3C Fetch Metadata Request Headers](https://www.w3.org/TR/fetch-metadata/#sec-fetch-site-header) |
| `Sec-Fetch-Storage-Access` | request | Whether the request has access to unpartitioned cookies. Provisional in the registry. | [W3C Storage Access Headers](https://privacycg.github.io/storage-access-headers) |
| `Sec-Fetch-User` | request | Fetch metadata: a user started the navigation. | [W3C Fetch Metadata Request Headers](https://www.w3.org/TR/fetch-metadata/#sec-fetch-user-header) |
| `Sec-GPC` | request | Global Privacy Control: the user does not want the data sold or shared. Provisional in the registry. | [W3C Global Privacy Control (GPC)](https://privacycg.github.io/gpc-spec/) |
| `Sec-Purpose` | request | The request is a prefetch or a prerender. | [WHATWG Fetch](https://fetch.spec.whatwg.org/#sec-purpose-header) |
| `Timing-Allow-Origin` | response | The origins that may see the timing of the resource. Provisional in the registry. | [W3C Resource Timing Level 1](https://www.w3.org/TR/resource-timing-1/#timing-allow-origin) |
| `X-Content-Type-Options` | response | `nosniff`: do not guess the media type from the content. The package reads a body without a `Content-Type` as problem details only when it is a JSON object; that is not what this header forbids a browser. | [WHATWG Fetch](https://fetch.spec.whatwg.org/#x-content-type-options-header) |
| `X-Frame-Options` | response | Whether a page may be shown in a frame. First described in RFC 7034 (informational); the HTML Standard defines it now. | [WHATWG HTML](https://html.spec.whatwg.org/multipage/speculative-loading.html#the-x-frame-options-header) |

#### Protocols and formats of other organizations
OData and OSLC of OASIS, SOAP, the media data of CTA, and the surrogates of the Edge Architecture. A client of the protocol reads them.

| Header | In | Usage | Source |
| --- | --- | --- | --- |
| `CMCD-Object` | request | Common Media Client Data: what a media player tells a CDN about the object. Provisional in the registry. | CTA-5004 Common Media Client Data |
| `CMCD-Request` | request | Common Media Client Data: about the request. Provisional in the registry. | CTA-5004 Common Media Client Data |
| `CMCD-Session` | request | Common Media Client Data: about the session. Provisional in the registry. | CTA-5004 Common Media Client Data |
| `CMCD-Status` | request | Common Media Client Data: about the state of the player. Provisional in the registry. | CTA-5004 Common Media Client Data |
| `CMSD-Dynamic` | response | Common Media Server Data: what each intermediary tells the player. Provisional in the registry. | CTA-5006 Common Media Server Data (CMSD) |
| `CMSD-Static` | response | Common Media Server Data: what the origin tells the player. Provisional in the registry. | CTA-5006 Common Media Server Data (CMSD) |
| `Configuration-Context` | request | OSLC: the configuration that resolves the versions of the resources. Provisional in the registry. | [OASIS OSLC Configuration Management Version 1.0. Part 3: Configuration Specification](https://docs.oasis-open-projects.org/oslc-op/config/v1.0/psd01/config-resources.html#configcontext) |
| `CTA-Common-Access-Token` | request | A token for the access to media. It is a credential: never stored. Provisional in the registry. | CTA |
| `Isolation` | request | OData: the older name of `OData-Isolation`. Provisional in the registry. | [OASIS OData Version 4.01 Part 1: Protocol](http://docs.oasis-open.org/odata/odata/v4.01/odata-v4.01-part1-protocol.html#sec_HeaderIsolationODataIsolation) |
| `OData-EntityId` | response | OData: the identifier of an entity that a response without content created or changed. | [OASIS OData Version 4.01 Part 1: Protocol](http://docs.oasis-open.org/odata/odata/v4.01/csprd05/part1-protocol/odata-v4.01-csprd05-part1-protocol.html#_Toc14172735) |
| `OData-Isolation` | request | OData: asks for snapshot isolation. | [OASIS OData Version 4.01 Part 1: Protocol](http://docs.oasis-open.org/odata/odata/v4.01/odata-v4.01-part1-protocol.html#sec_HeaderIsolationODataIsolation) |
| `OData-MaxVersion` | request | OData: the highest version that the client accepts. | [OASIS OData Version 4.01 Part 1: Protocol](http://docs.oasis-open.org/odata/odata/v4.01/odata-v4.01-part1-protocol.html#sec_HeaderODataMaxVersion) |
| `OData-Version` | both | OData: the version of the protocol of the message. | [OASIS OData Version 4.01 Part 1: Protocol](http://docs.oasis-open.org/odata/odata/v4.01/odata-v4.01-part1-protocol.html#sec_HeaderODataVersion) |
| `OSLC-Core-Version` | both | OSLC: the version of the specification. | [OASIS OSLC Core 3.0](https://docs.oasis-open-projects.org/oslc-op/core/v3.0/oslc-core.html) |
| `SoapAction` | request | SOAP 1.1: the intent of the request. | [W3C Simple Object Access Protocol (SOAP) 1.1](https://www.w3.org/TR/2000/NOTE-SOAP-20000508) |
| `Surrogate-Capability` | request | Edge Architecture: what a surrogate (a CDN) can do. Provisional in the registry. | [W3C Edge Architecture Specification](https://www.w3.org/TR/edge-arch) |
| `Surrogate-Control` | response | Edge Architecture: cache directives for surrogates. Provisional in the registry. | [W3C Edge Architecture Specification](https://www.w3.org/TR/edge-arch) |

#### Obsoleted or deprecated
Early W3C work that the registry keeps.

| Header | In | Usage | Source |
| --- | --- | --- | --- |
| `Access-Control` | response | Obsoleted: an early draft of CORS. | [W3C Access Control for Cross-site Requests](https://www.w3.org/TR/2007/WD-access-control-20071126/#access-control0) |
| `C-PEP` | both | Obsoleted: PEP, an extension mechanism for HTTP (hop-by-hop). | [W3C PEP – an Extension Mechanism for HTTP](https://www.w3.org/TR/WD-http-pep) |
| `C-PEP-Info` | response | Deprecated: PEP. | [W3C PEP – an Extension Mechanism for HTTP](https://www.w3.org/TR/WD-http-pep) |
| `Content-ID` | response | Deprecated: the Distribution and Replication Protocol. | [W3C The HTTP Distribution and Replication Protocol](https://www.w3.org/TR/NOTE-drp) |
| `Content-Script-Type` | response | Obsoleted: the default script language of HTML 4.01. | [W3C HTML 4.01 Specification](https://www.w3.org/TR/html401) |
| `Content-Style-Type` | response | Obsoleted: the default style language of HTML 4.01. | [W3C HTML 4.01 Specification](https://www.w3.org/TR/html401) |
| `Default-Style` | response | Obsoleted: the preferred style sheet of HTML 4.01. | [W3C HTML 4.01 Specification](https://www.w3.org/TR/html401) |
| `Differential-ID` | response | Deprecated: the Distribution and Replication Protocol. | [W3C The HTTP Distribution and Replication Protocol](https://www.w3.org/TR/NOTE-drp) |
| `GetProfile` | response | Obsoleted: the Open Profiling Standard. | [W3C Implementation of OPS Over HTTP](https://www.w3.org/TR/NOTE-OPS-OverHTTP) |
| `Method-Check` | request | Obsoleted: an early draft of CORS. | [W3C Access Control for Cross-site Requests](https://www.w3.org/TR/2007/WD-access-control-20071126/#method-check) |
| `Method-Check-Expires` | response | Obsoleted: an early draft of CORS. | [W3C Access Control for Cross-site Requests](https://www.w3.org/TR/2007/WD-access-control-20071126/#method-check-expires) |
| `P3P` | response | Obsoleted: the Platform for Privacy Preferences. | [W3C The Platform for Privacy Preferences 1.0 (P3P1.0) Specification](https://www.w3.org/TR/P3P) |
| `PEP` | both | Obsoleted: PEP. | [W3C PEP – an Extension Mechanism for HTTP](http://www.w3.org/TR/WD-http-pep) |
| `PEP-Info` | response | Obsoleted: PEP. | [W3C PEP – an Extension Mechanism for HTTP](http://www.w3.org/TR/WD-http-pep) |
| `PICS-Label` | response | Obsoleted: content labels of PICS. | [W3C PICS Label Distribution Label Syntax and Communication Protocols](https://www.w3.org/TR/REC-PICS-labels-961031) |
| `ProfileObject` | request | Obsoleted: the Open Profiling Standard. | [W3C Implementation of OPS Over HTTP](https://www.w3.org/TR/NOTE-OPS-OverHTTP) |
| `Protocol` | response | Obsoleted: PICS. | [W3C PICS Label Distribution Label Syntax and Communication Protocols](https://www.w3.org/TR/REC-PICS-labels-961031) |
| `Protocol-Info` | both | Deprecated: the Joint Electronic Payment Initiative. | [W3C White Paper: Joint Electronic Payment Initiative](https://www.w3.org/TR/NOTE-jepi) |
| `Protocol-Query` | both | Deprecated: the Joint Electronic Payment Initiative. | [W3C White Paper: Joint Electronic Payment Initiative](https://www.w3.org/TR/NOTE-jepi) |
| `Protocol-Request` | request | Obsoleted: PICS. | [W3C PICS Label Distribution Label Syntax and Communication Protocols](https://www.w3.org/TR/REC-PICS-labels-961031) |
| `Proxy-Features` | request | Obsoleted: notifications for proxy caches. | [W3C Notification for Proxy Caches](https://www.w3.org/TR/WD-proxy.html) |
| `Proxy-Instruction` | response | Obsoleted: notifications for proxy caches. | [W3C Notification for Proxy Caches](https://www.w3.org/TR/WD-proxy.html) |
| `Referer-Root` | request | Obsoleted: an early draft of CORS. | [W3C Access Control for Cross-site Requests](https://www.w3.org/TR/2007/WD-access-control-20071126/#referer-root) |
| `SetProfile` | response | Obsoleted: the Open Profiling Standard. | [W3C Implementation of OPS Over HTTP](https://www.w3.org/TR/NOTE-OPS-OverHTTP) |

## Correlation and trace headers in the frameworks
What ASP.NET Core, the isolated worker of Azure Functions and `HttpClient` do with these headers by themselves, read in their sources on 2026-12-01. In short:

* **The trace context is built in**, from the incoming request to the outgoing one: `traceparent`, `tracestate` and `baggage`.
* **A correlation ID header is not.** No framework reads, returns or forwards `X-Correlation-ID` or `X-Request-ID`. Forwarding is the work of a separate library, *Microsoft.AspNetCore.HeaderPropagation*. `Request-Id` is not a correlation ID but the trace header of .NET from before W3C Trace Context: ASP.NET Core read it until .NET 10 (see the table).
* **Nothing reads a header of a response** to an outgoing request. That is the part that [#44] is about.

### What is built in
| | ASP.NET Core | Azure Functions, isolated worker | `HttpClient`, in any host |
| --- | --- | --- | --- |
| `traceparent`, `tracestate` and `baggage` of the incoming request | **Read.** The hosting layer starts an `Activity` for every request, with the parent that the `DistributedContextPropagator` reads from the headers. It does so whenever logging or diagnostics are on, so in practice always. | **Read by the host**, which passes them to the worker in `FunctionContext.TraceContext` (`TraceParent`, `TraceState`, `Baggage`). The worker starts an `Activity` from them only when something listens to its `ActivitySource`, e.g., when OpenTelemetry is set up. Without a listener, `Activity.Current` is `null` in the function. | — |
| The same headers of an outgoing request | — | — | **Written** for the current `Activity`, or when something listens to the `ActivitySource` of `HttpClient`. A header that the request already has is not overwritten. |
| An identifier of the request | `HttpContext.TraceIdentifier`: created by the server, not read from a header. It is in the log scope (`RequestId`); the `traceId` of problem details is the identifier of the `Activity`, or else this one. | `FunctionContext.InvocationId`. With the ASP.NET Core integration, the host and the worker match a request with its invocation by an internal header, `x-ms-invocation-id`. | — |
| `X-Correlation-ID`, `X-Request-ID` | Not read, not written to the response, not forwarded. | The same. | Not sent. |
| `Request-Id` of the incoming request | **Read before .NET 10,** as the parent of the `Activity` when the request had no `traceparent` ([`LegacyPropagator`](https://github.com/dotnet/runtime/blob/main/src/libraries/System.Diagnostics.DiagnosticSource/src/System/Diagnostics/LegacyPropagator.cs)). Since .NET 10 the default propagator is the W3C one, which ignores it, unless the application sets `DistributedContextPropagator.Current = DistributedContextPropagator.CreatePreW3CPropagator()`. | Not read: the worker parses only `traceparent` and `tracestate`. | Written only by the pre-W3C propagator, for an `Activity` whose identifier is not in the W3C format. |
| A header of the response to an outgoing request | Not read. | Not read. | Not read. |

So a trace continues through an ASP.NET Core service with no code of the application. In the isolated worker it does so once the telemetry is set up: with neither a current `Activity` nor a listener, `HttpClient` sends no `traceparent`.

### Forwarding a header: `Microsoft.AspNetCore.HeaderPropagation`
The library copies headers from the request that a service received to the requests that it sends. A middleware (`UseHeaderPropagation`) captures the headers that the options name, and a handler (`AddHeaderPropagation` on `IHttpClientBuilder`) adds them to an outgoing request that does not have them. Its limits:

* **Only inside an ASP.NET Core request.** The handler throws an `InvalidOperationException` when the middleware has not run: in a hosted service, a background job or a console application.
* **Not in the isolated worker of Azure Functions as it is.** The ASP.NET Core integration builds its own pipeline, which has no place for a middleware of the application yet (a `TODO` in its source). The function also runs on the flow of the invocation, not on the flow of the HTTP request, so a value that a middleware captures there does not reach it. A middleware of the worker can set `HeaderPropagationValues.Headers` itself, as the property has a public setter (not tried).
* **A reference to ASP.NET Core.** The library references `Microsoft.AspNetCore.Http`, a part of the shared framework of ASP.NET Core. This package must not reference it: it also runs in console applications, .NET MAUI and Blazor WebAssembly. So the guides recommend the library, and the handler of `AddMapleResult` forwards nothing (decided on 2026-12-01, [#44]).

Which headers to give to it:

| Header | Forward with it? | Why |
| --- | --- | --- |
| `X-Correlation-ID`, `X-Request-ID` (also the `x-request-id` of Envoy and Istio) | **Yes** | Nothing else forwards them. This is what the library is for. |
| `Accept-Language` | **Yes**, when the texts of an error of the next service are shown to the user | A server can localize the `title` and the `detail` of problem details by it. |
| Headers of the application (e.g., a tenant) | **Yes** | The application defines them, so only the application can forward them. |
| `Authorization` | **With care** | It works, but it sends the token of the caller to another service. That is right only when the next service accepts the same token; otherwise the token is exchanged in an authentication handler. |
| `Forwarded`, `X-Forwarded-For`, `X-Forwarded-Host`, `X-Forwarded-Proto` | **With care** | For the next service, this service is the client. Forward them only when it needs the original client and trusts this service as a proxy. |
| `Idempotency-Key` | **With care** | Right when one incoming request makes one outgoing request. With several, each needs a key of its own, which the application derives. |
| `traceparent`, `tracestate`, `baggage` | **Never** | `HttpClient` writes them for the current `Activity`, and it does not overwrite a header that is there. A copied `traceparent` would win: the next service would hang under the caller of this service, not under this service, and the trace would lose a level. |
| `Request-Id`, `Correlation-Context`, B3 and the trace headers of single vendors | **Never** | The work of a propagator: `DistributedContextPropagator.Current`, or the one of the tracing SDK. |
| `Cookie` | **Never** | A session with this service, not with the next one. |
| `Host`, `Content-…`, `Connection`, `Accept`, `Accept-Encoding`, `If-…`, `Range`, `User-Agent` | **Never** | They describe one request and its content, not the chain of the calls. |

### What is left for the package
* **Sending and forwarding: nothing.** The frameworks send the trace context, and the application forwards the rest. Decided on 2026-12-01 ([#44]): the guides recommend *Microsoft.AspNetCore.HeaderPropagation* for the forwarding, next to `AddMapleResult` and with the limits above; the package gets no code of its own for it.
* **The trace of an error: from the `Activity`** ([#83]). Where there is no `Activity` (e.g., the isolated worker without telemetry), there is nothing to store, and that is not an error.
* **The identifier of the response: the one part that no framework does** ([#44]). Inside one traced system, the trace identifier already connects the logs. The header of the response matters for a service outside that trace, e.g., the API of another company, whose support asks for its request identifier. Decided in [#44]: not by default; the application configures the entries.

## Comparison with the issues
What each issue planned before the survey, the headers that belong to it, and what the survey added or corrected. Every row was written into its issue on 2026-12-01, as a section “Header survey”; the findings about the frameworks came after that and are in the section above. The issues without a header ([#55], [#61]) are left out.

| Issue | Its headers | What the survey adds or corrects |
| --- | --- | --- |
| [#44] Correlation ID headers | `X-Request-ID`, `X-Correlation-ID`, `Request-Id`, the request identifiers of the cloud providers; for forwarding: `Accept-Language`, `X-Forwarded-…`, `traceparent`, `tracestate`, `baggage` | The issue names every candidate. **Recommendation:** the three names without a vendor as the default list, the vendor names set by the caller. **Adds:** `Forwarded` (RFC 7239) is the standard of the `X-Forwarded-…` headers. In Blazor WebAssembly, a response header of another origin is there only when the server lists it in `Access-Control-Expose-Headers`, so an identifier can be missing without a fault of the package. For the forwarding that the issue asks about, see [Forwarding a header](#forwarding-a-header-microsoftaspnetcoreheaderpropagation): it is the work of *Microsoft.AspNetCore.HeaderPropagation*, which the package recommends and does not reference. **Decided since:** no default list and no API of its own; see [Decisions of 2026-12-01](#decisions-of-2026-12-01). |
| [#45] Telemetry, `traceparent` and `tracestate` | `traceparent`, `tracestate`, `baggage`, `Server-Timing`, `traceresponse` | **Confirms** what the issue marks “to confirm”: `HttpClient` sends the trace headers, and the default propagator of .NET 10 is the W3C one, so it sends `baggage` where earlier versions sent `Correlation-Context`. **Corrects:** `traceresponse` is in no current W3C text; the Candidate Recommendation of level 2 dropped it, and the editor’s draft of level 3 carries the trace of the response in `Server-Timing` (`trace;desc=…`). **Adds:** `Deprecation` and `Sunset` come with a success, so telemetry is the place that can report them. **Since (2026-12-02):** closed as not planned; see [Changes of 2026-12-02](#changes-of-2026-12-02). |
| [#52] Failures before a response | — | **Adds:** `Proxy-Status` reports the same failures (DNS, connection, TLS, timeout) when a gateway met them and answered with a 502, 503 or 504. Its error types are a ready vocabulary for the errors of this issue. In a browser, a response that CORS blocks is also a failure without a response. **Since (2026-12-15):** [#52] keeps `httpRequestError`; [#63], which compares the two vocabularies, is skipped for now. |
| [#53] A response without content | `Content-Length` | **Adds:** `Preference-Applied: return=minimal` says that the missing body was asked for with `Prefer`. |
| [#54] Limit the size of the body | `Content-Length` | **Adds:** the header allows a refusal before anything is read, but only sometimes: a chunked response has none, and a handler that decompresses removes it together with `Content-Encoding`. The limit has to count while it reads. |
| [#56] Problem details with a success status | `Content-Type` | Nothing new: the media type is the only signal. |
| [#57] Raw and streamed content | `Content-Type` | **Adds:** `Content-Disposition` (the file name of a download), `Content-Encoding` (content that is still encoded), `Content-Range` with a 206, `Last-Event-ID` for a reader of server-sent events, and `Incremental` (RFC 10036), which asks the intermediaries not to buffer a stream. |
| [#58] Configured response headers (at first also the request method) | `WWW-Authenticate`, `Allow`, `Content-Range`, `ETag`, `Location`, `Idempotency-Key`, the method override | **Adds two rules (Must):** the credential headers are never stored, and only named headers are. **Adds headers that an error status brings:** `Proxy-Authenticate` (407), `Upgrade` (426), and `Accept`, `Accept-Encoding`, `Accept-Patch`, `Accept-Post` and `Accept-Query` (415). **Adds for `WWW-Authenticate`:** new parameters keep coming (RFC 9470, RFC 9728, DPoP), so the reader keeps the parameters that it does not know. **Adds for the retry safety:** the `Repeatability-…` headers. **Adds:** `Content-Language`, and the error code headers of Azure and AWS. **For the implementation:** `Allow`, `Content-Range`, `Content-Language`, `Expires` and `Last-Modified` are headers of the content in .NET; see [Notes for the design](#notes-for-the-design). **Decided since:** see [Decisions of 2026-12-01](#decisions-of-2026-12-01); `WWW-Authenticate` moved to [#71] and the headers of the status code to [#72]. |
| [#59] Status codes that count as a success | `ETag`, `Location` | **Adds:** `Last-Modified`, the second validator. A redirect from HTTPS to HTTP reaches the caller also with `AllowAutoRedirect` on, so a 3xx with a `Location` is not only a matter of that setting. |
| [#60] Rate-limit headers as a retry hint | `X-RateLimit-…`, `RateLimit`, `RateLimit-Policy`, `Retry-After` | **Corrects:** the draft is at revision 12 of 20 November 2026 (the issue had revision 11 of May 2026). Revision 12 renamed the parameters of `RateLimit` (`r` and `t` became `a` and `w`) and added `RateLimit-Partition`: a reason more to wait for the RFC. **Answers the precedence:** the draft says that `Retry-After` takes precedence when both are there. **Answers the hostile value:** the draft tells a client to set its own maximum. **Adds:** `retry-after-ms` and `x-ms-retry-after-ms`, which have one meaning; `x-should-retry` and `Stripe-Should-Retry`; `Date` for a reset that is a time. The problem types of the draft (`quota-exceeded` on 429, `temporary-reduced-capacity` on 503) are read today, with `violated-policies` as metadata. **Since (2026-12-02):** the fields of the draft are tracked in [#82]; this issue keeps the headers that are in use today. |

## Issues opened from the survey
The findings that no issue covered, each with an issue of its own since 2026-12-01. All are **Could**; none is urgent.

| Issue | Finding | Why | Related |
| --- | --- | --- | --- |
| [#63] | Read `Proxy-Status` ([RFC 9209](https://www.rfc-editor.org/rfc/rfc9209)) into the error | It is the standard way of a gateway to say why it answered itself. The package already tells its users that a 502 or a 503 can come from a gateway with any body; this header says which one, and why. **Skipped for now (2026-12-15):** see [Changes of 2026-12-15](#changes-of-2026-12-15). | [#52] |
| [#64] | Correct a `Retry-After` date with `Date` | A date is on the clock of the server. With a clock that is some minutes off, the wait is too long, or it is over before it starts. The difference of the two dates is a delay that needs no shared clock. **Done (2026-12-15):** see [Changes of 2026-12-15](#changes-of-2026-12-15). | [#60] |
| [#65] | An option of `AddMapleResult` that sends `Accept` for problem details | A server may choose the format of an error by `Accept`. Some answer with HTML or a redirect unless the request asks for JSON (e.g., Laravel); they need the header on a request without an `Accept`. ASP.NET Core writes problem details for a request without an `Accept`, but not for one that asks for another type (e.g., a download); it needs the header added to the types of the caller. Off by default. **Not planned (2026-12-16):** see [Changes of 2026-12-16](#changes-of-2026-12-16). | — |
| [#66] | `Content-Language` as metadata | An error that is shown to a user needs the language of its `title` and `detail`. | [#58] |
| [#67] | Report content that is still encoded | With `AutomaticDecompression` off, a compressed error body is not read as problem details, and a compressed success gives `InvalidSuccessContent` with a JSON exception. The reason is in one header. | [#54], [#57] |
| [#68] | `Deprecation` and `Sunset` in the telemetry | The server announces that an endpoint goes away, in a response that succeeds. A result has no place for it; an event of the activity or a log entry has. | [#84] |

Adding this page to the documentation, right before the release of 3.0.0, is [#62]. The list of the headers by verdict, each with its issue, is [#70].

Two more issues were split from [#58] when its plan was decided: the `WWW-Authenticate` challenge of a 401 or 403 ([#71], *Should*) and the headers that RFC 9110 ties to the status code of an error ([#72], *Could*).

Not a feature, but needed by the `RateLimit` fields ([#82]) and by `Deprecation` ([#68]), and by [#63] if it is taken up again: a reader of structured fields; see below.

## Decisions of 2026-12-01
Made after the survey, in the issues. The texts and the *Issue* columns of the tables follow them; where a decision differs from the verdict of the survey, the row says so.

* **Forwarding ([#44]).** The package forwards no header and does not reference *Microsoft.AspNetCore.HeaderPropagation*; the guides recommend it (done: *Forwarding headers* in [Options and Dependency Injection](guides/options-and-dependency-injection.md#forwarding-headers)).
* **Configured headers ([#58]).** A header becomes metadata only when the options name it, as an entry with a key that the caller chooses and one or more header names (done: *Headers of the response* in [Mapping Responses](guides/mapping-responses.md#headers-of-the-response)):

  ```csharp
  options.MetadataFromHeaders.Add("requestId", "X-Request-ID", "X-Correlation-ID", "Request-Id");
  ```

  * The first name that has a value is stored, as one text; several lines of a field are joined with a comma (RFC 9110, section 5.3), and a value is never parsed into a number or a `bool`.
  * There is no “all headers” setting. Naming a credential header (`Authorization`, `Proxy-Authorization`, `Cookie`, `Set-Cookie`, `Authentication-Info`, `Proxy-Authentication-Info`) throws.
  * A value is not trusted: control characters are removed, and it is cut to 1024 characters by default.
  * An entry is set after the body was mapped and before `ConfigureError`, and it replaces a member of the body with the same key.
  * Not the name of the header as the key, and not one nested entry of all headers.
* **Nothing about the request is stored ([#58]).** Not its method (an application adds it in `ConfigureError`; a recipe in the guides), not its URI, also not behind an option, and none of its headers. `IsRetryable` does not change: whether an operation is safe to repeat stays with the caller.
* **The headers with a known meaning are issues of their own:** `WWW-Authenticate` ([#71]) and the headers of the status code ([#72]). Until then, an application can store any of them as text.
* **Request and correlation identifiers ([#44]).** Nothing is read by default, and there is no API of its own: an identifier is an entry of `MetadataFromHeaders`, read back with `TryGetMetadata<string>` of the core. The guides show two entries (done, in the same section), which keep the identifier of one request apart from the identifier of the whole chain of calls:

  ```csharp
  options.MetadataFromHeaders.Add("requestId", "X-Request-ID", "Request-Id");
  options.MetadataFromHeaders.Add("correlationId", "X-Correlation-ID", "Correlation-ID");
  ```

  The names of the vendors (`x-ms-request-id`, `x-amzn-RequestId`, `CF-Ray`, …) are added by the caller.

## Changes of 2026-12-02
Made in the issues after the package was compared with other libraries. The *Issue* columns of the tables follow them.

* **[#44] and [#58] are closed, as completed.** What they decided is in the section above, and it is in the guides.
* **[#45] is closed, as not planned.** `HttpClient` sends `traceparent`, `tracestate` and `baggage`, and it creates the `Activity` of a request; the package gets no `ActivitySource` and no `Meter` of its own. No library that maps a response to a result has telemetry of its own; only full clients have. Two parts moved to issues of their own:
  * **The trace of an error ([#83]):** the trace identifier of the current `Activity` as metadata, as a recipe with `ConfigureError` in the guides or as an option. The `trace` metric of `Server-Timing` went there too.
  * **Reporting what the reader drops ([#84]):** a member of a body, or a value of a header, that the tolerant reader could not use. The channel for `Deprecation` and `Sunset` ([#68]) is a question of that issue.
* **The `RateLimit` fields have an issue of their own ([#82]),** which tracks the draft until it is an RFC. [#60] keeps the headers that are in use today: `X-RateLimit-…`, `retry-after-ms`, `x-ms-retry-after-ms` and `x-should-retry`. Since 2026-12-11, [#60] reads `retry-after-ms` and `x-ms-retry-after-ms` and shows `x-should-retry` as a recipe; the `X-RateLimit-…` headers moved to [#120].
* **`Retry-After` got a second issue ([#80]):** the header on status codes that the options name (today the list is fixed: 408, 413, 429, 502, 503 and 504), the time of the response for `ConfigureError`, and an upper bound for a hint. Measured: `Retry-After: 31536000` gives a hint of 365 days. The first part was done in [#55] (2026-12-05): `RetryAfterStatusCodes` adds codes to the six, for the header and for the hint of a body. Since [#138], 500 is one of the defaults too. Since [#147], the header is read on every 4xx and 5xx, and the list, now `RateLimitResetStatusCodes`, is only for the resets of rate limits.

## Changes of 2026-12-15
Made in [#63], after its investigation of 2026-12-14, and in [#64].

* **[#64] is done.** A `Retry-After` that is a date is corrected with the `Date` of the response: the date minus `Date`, counted from when the response was received, stored as a date. Without a `Date` that can be parsed, or with an `Age` (a response from a cache), the date is stored as it is. `Date` moved from **Could** to **Done**, and `Age` from the headers without a role to **Done**. See [A date and the clock of the server](guides/retry-hint.md#a-date-and-the-clock-of-the-server).

* **[#63] is skipped for now.** `Proxy-Status` is not widely supported:
  * Envoy sends it on an ordinary 502, 503 or 504 only when `proxy_status_config` is set, and the products built on Envoy (Istio, Envoy Gateway, Contour, Emissary) do not set it;
  * Cloudflare sends it on its 52x without documenting it (seen in reports of users, not verified);
  * nginx, HAProxy, Apache httpd, Traefik, YARP and the other proxies that were searched do not send it, and no documentation of AWS, Azure, Akamai or Fastly names it;
  * no .NET client reads it, and MDN has no page for it among its [HTTP headers](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers).

  The findings, the other libraries and a proposal for the plan stay in [#63] for when that changes. Until then, an application stores the raw value as text with an entry of `MetadataFromHeaders`:

  ```csharp
  options.MetadataFromHeaders.Add("proxyStatus", "Proxy-Status");
  ```

## Changes of 2026-12-16
Made in [#65], after its investigation, and in [#120].

* **[#65] is not planned.** The package gets no option that sends `Accept`; the guides show how an application sets it ([Asking for problem details](guides/options-and-dependency-injection.md#asking-for-problem-details)), and the [design decisions](design-decisions.md#no-option-that-sends-accept) say why. What the servers do:
  * **ASP.NET Core** (measured with .NET 10): the exception handler and the status code pages [write problem details](https://github.com/dotnet/aspnetcore/blob/0c4e021759958a76df6badf67929582e079b2959/src/Http/Http.Extensions/src/DefaultProblemDetailsWriter.cs) for an endpoint of a minimal API only when `Accept` is missing or allows *JSON*. `TypedResults.Problem` writes them whatever `Accept` says, and so does a controller with `[ApiController]`, also through these two, as *XML* when it has an *XML* formatter and the request asks for it;
  * **Laravel** (read in the source): *JSON* only when the [first type](https://github.com/laravel/framework/blob/73212c47cb42f2db20d1aebea59241b7450aa727/src/Illuminate/Http/Concerns/InteractsWithContentTypes.php) of `Accept` is *JSON* (or for an AJAX request that takes any type); otherwise a request that is not signed in is [redirected](https://github.com/laravel/framework/blob/73212c47cb42f2db20d1aebea59241b7450aa727/src/Illuminate/Foundation/Exceptions/Handler.php) to the login page;
  * **Spring** (read in the source): a `ProblemDetail` is written as problem details [also when `Accept` does not allow it](https://github.com/spring-projects/spring-framework/blob/v6.2.7/spring-webmvc/src/main/java/org/springframework/web/servlet/mvc/method/annotation/AbstractMessageConverterMethodProcessor.java#L281-L284).

* **[#120] is done.** `MapleResultHttpClientOptions.RateLimitResets` names the reset headers of an API, each with its format (`UnixTime`, `Seconds`, `Date` or `GoDuration`) and its remaining header. A reset is read after `retry-after-ms`, `x-ms-retry-after-ms` and `Retry-After`, on the status codes of `RateLimitResetStatusCodes`, only when its remaining header is `0`; the first that counts wins, in the order of `Add`. The `X-RateLimit-…` row moved from **Could** to **Done**. See [Rate limits](guides/retry-hint.md#rate-limits).

## Notes for the design
**One rule in place of a list for [#72]** (`WWW-Authenticate`: [#71]). RFC 9110 ties these headers to the status code of an error. “The headers of the status code” is a default that needs no opinion about single headers:

| Status code | Header | Requirement for the server |
| --- | --- | --- |
| 3xx | `Location` | should, for 301, 302, 303, 307 and 308 ([section 15.4](https://www.rfc-editor.org/rfc/rfc9110#section-15.4)) |
| 401 | `WWW-Authenticate` | must ([section 15.5.2](https://www.rfc-editor.org/rfc/rfc9110#section-15.5.2)) |
| 405 | `Allow` | must ([section 15.5.6](https://www.rfc-editor.org/rfc/rfc9110#section-15.5.6)) |
| 407 | `Proxy-Authenticate` | must ([section 15.5.8](https://www.rfc-editor.org/rfc/rfc9110#section-15.5.8)) |
| 413 | `Retry-After` | should, when the condition is temporary ([section 15.5.14](https://www.rfc-editor.org/rfc/rfc9110#section-15.5.14)); **done** |
| 415 | `Accept`, `Accept-Encoding` | may ([section 15.5.16](https://www.rfc-editor.org/rfc/rfc9110#section-15.5.16)); `Accept-Patch` should, for a `PATCH` ([RFC 5789, section 2.2](https://www.rfc-editor.org/rfc/rfc5789#section-2.2)) |
| 416 | `Content-Range` | should ([section 15.5.17](https://www.rfc-editor.org/rfc/rfc9110#section-15.5.17)) |
| 426 | `Upgrade` | must ([section 15.5.22](https://www.rfc-editor.org/rfc/rfc9110#section-15.5.22)) |
| 429 | `Retry-After` | may ([RFC 6585, section 4](https://www.rfc-editor.org/rfc/rfc6585#section-4)); **done** |
| 451 | `Link` with `rel="blocked-by"` | should ([RFC 7725, section 3](https://www.rfc-editor.org/rfc/rfc7725#section-3)) |
| 503 | `Retry-After` | may ([section 15.6.4](https://www.rfc-editor.org/rfc/rfc9110#section-15.6.4)); **done** |

**Where .NET keeps a header.** An `HttpResponseMessage` has three collections: `Headers`, `Content.Headers` (`Allow`, `Content-Encoding`, `Content-Language`, `Content-Length`, `Content-Location`, `Content-Range`, `Content-Type`, `Content-Disposition`, `Expires`, `Last-Modified`) and `TrailingHeaders`. A header that the options name has to be looked up in the right one: `TryGetValues` and `Contains` return `false` for a name of another collection, as if the header were missing, and `GetValues` throws an `InvalidOperationException`. .NET parses many values itself (`Headers.RetryAfter`, `Headers.WwwAuthenticate`, `Headers.Location`, `Headers.ETag`, `Headers.Date`, `Content.Headers.Allow`, `Content.Headers.ContentRange`), so most readers need no parser of their own.

**Structured fields.** The newer headers (`Proxy-Status`, `RateLimit`, `Deprecation`, `Cache-Status`, `Priority`) use the structured field values of [RFC 9651](https://www.rfc-editor.org/rfc/rfc9651): lists, dictionaries and items with parameters. .NET has no parser of them, public or internal (confirmed in [#63] on 2026-12-14): the only proposal, [dotnet/aspnetcore#41524](https://github.com/dotnet/aspnetcore/issues/41524), has been in the backlog since 2022, and of the packages on NuGet only one is established. A small reader of its own would be without reflection and shared by all of these headers, and the [official tests](https://github.com/httpwg/structured-field-tests) can check it. Tolerant means here what the RFC asks for: the reader never throws, and a field that does not parse is as if it were missing (“the entire field is ignored”, [RFC 9651, section 2.2](https://www.rfc-editor.org/rfc/rfc9651#section-2.2)); a reader that keeps the members before a fault is against the RFC. It parses the lines as they came: a value cut to `MaxHeaderMetadataLength`, as `MetadataFromHeaders` stores it, does not parse.

**Untrusted values.** A header comes from the server, or from any intermediary on the path, and ends in logs and in the problem details for other services. `HttpClient` limits the whole header section (`MaxResponseHeadersLength`, 64 KB by default); a stored value still needs a limit of its own, without control characters. A value that decides a wait (`Retry-After`, a reset time) needs a maximum; the rate-limit draft says the same about its fields.

**After the body.** An entry that comes from a header is response-level metadata: it is set after the body was mapped, so a body cannot change it, and `ConfigureError` runs last (rule 10 of [#24]).

**Blazor WebAssembly.** `HttpClient` runs on the fetch of the browser there. For a response of another origin, a script sees only the safelisted headers (`Cache-Control`, `Content-Language`, `Content-Length`, `Content-Type`, `Expires`, `Last-Modified`, `Pragma`) and those that the server lists in `Access-Control-Expose-Headers`. This also hides `Retry-After`, which the package reads today: worth a sentence in the [Retry Hint](guides/retry-hint.md) guide.

**Metadata keys.** The names of the metadata keys do not have to follow the names of the headers. The `X-` prefix is deprecated ([RFC 6648](https://www.rfc-editor.org/rfc/rfc6648)), and one key (e.g., `correlationId`) can stand for several headers.

## Sources
* [HTTP Field Name Registry](https://www.iana.org/assignments/http-fields/http-fields.xhtml) of IANA, last updated 2026-11-02: the names, their state and their references.
* [RFC 9110](https://www.rfc-editor.org/rfc/rfc9110) (HTTP Semantics), [RFC 9111](https://www.rfc-editor.org/rfc/rfc9111) (HTTP Caching) and [RFC 9112](https://www.rfc-editor.org/rfc/rfc9112) (HTTP/1.1), and the RFCs that the tables link.
* [IETF Datatracker](https://datatracker.ietf.org/), read on 2026-12-01, for the state of the drafts: [draft-ietf-httpapi-ratelimit-headers](https://datatracker.ietf.org/doc/draft-ietf-httpapi-ratelimit-headers/) (revision 12, active), [draft-ietf-httpapi-idempotency-key-header](https://datatracker.ietf.org/doc/draft-ietf-httpapi-idempotency-key-header/) (revision 09, active), and the four documents that are approved and wait for their RFC number (cookies, `No-Vary-Search`, the unencoded digest, bound UDP proxying).
* W3C: [Trace Context](https://www.w3.org/TR/trace-context/) (Recommendation), [Trace Context level 2](https://www.w3.org/TR/trace-context-2/) (Candidate Recommendation Draft of 28 March 2024), the [editor’s draft of level 3](https://w3c.github.io/trace-context/), [Baggage](https://www.w3.org/TR/baggage/) and [Server Timing](https://www.w3.org/TR/server-timing/).
* WHATWG Fetch: the [safelisted response headers of CORS](https://fetch.spec.whatwg.org/#cors-safelisted-response-header-name).
* .NET: [the default propagator of .NET 10](https://learn.microsoft.com/dotnet/core/compatibility/core-libraries/10.0/default-trace-context-propagator), [`LegacyPropagator`](https://github.com/dotnet/runtime/blob/main/src/libraries/System.Diagnostics.DiagnosticSource/src/System/Diagnostics/LegacyPropagator.cs) for the `Request-Id` header that it read before, [`RedirectHandler`](https://github.com/dotnet/runtime/blob/main/src/libraries/System.Net.Http/src/System/Net/Http/SocketsHttpHandler/RedirectHandler.cs) for the redirects that `HttpClient` does not follow, [`DiagnosticsHandler`](https://github.com/dotnet/runtime/blob/main/src/libraries/System.Net.Http/src/System/Net/Http/DiagnosticsHandler.cs) for the trace headers that it sends, and [`DefaultProblemDetailsWriter`](https://github.com/dotnet/aspnetcore/blob/main/src/Http/Http.Extensions/src/DefaultProblemDetailsWriter.cs) of ASP.NET Core for its check of `Accept`.
* ASP.NET Core: [`HostingApplicationDiagnostics`](https://github.com/dotnet/aspnetcore/blob/main/src/Hosting/Hosting/src/Internal/HostingApplicationDiagnostics.cs) for the activity of a request, and the [HeaderPropagation](https://github.com/dotnet/aspnetcore/tree/main/src/Middleware/HeaderPropagation/src) middleware and handler.
* Azure Functions, isolated worker: [`TelemetryProvider`](https://github.com/Azure/azure-functions-dotnet-worker/blob/main/src/DotNetWorker.Core/Diagnostics/Telemetry/TelemetryProvider.cs) for the activity of an invocation, and the pipeline of the [ASP.NET Core integration](https://github.com/Azure/azure-functions-dotnet-worker/blob/main/extensions/Worker.Extensions.Http.AspNetCore/src/FunctionsHostBuilderExtensions.cs).
* Azure SDK for .NET: [`ResponseHeaders`](https://github.com/Azure/azure-sdk-for-net/blob/main/sdk/core/Azure.Core/src/ResponseHeaders.cs) of *Azure.Core* for `retry-after-ms` and `x-ms-retry-after-ms`.
* The open issues of this repository, read on 2026-12-01 and again on 2026-12-02.

[#24]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/24
[#31]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/31
[#44]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/44
[#45]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/45
[#52]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/52
[#53]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/53
[#54]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/54
[#55]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/55
[#56]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/56
[#57]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/57
[#58]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/58
[#59]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/59
[#60]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/60
[#61]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/61
[#62]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/62
[#63]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/63
[#64]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/64
[#65]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/65
[#66]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/66
[#67]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/67
[#68]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/68
[#70]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/70
[#71]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/71
[#72]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/72
[#80]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/80
[#82]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/82
[#83]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/83
[#84]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/84
[#120]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/120
[#138]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/138
[#147]: https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/issues/147
