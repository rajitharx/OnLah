# OnLah backend code smells

Found by a read-through of every non-generated file under `apps/backend/src` on 2026-12-02. Generated
migrations were not reviewed. Tests were only searched for `Thread.Sleep`, `Task.Delay`, `Skip`,
`[Ignore]` and `Assert.True(true)`, and none were found.

Items marked *(by reading)* were not run. Paths are relative to `apps/backend/src/`. Line numbers are
from `main` at `617846a` and will drift.

## Plan

| Group | Scope | Day | PRs |
|---|---|---|---|
| A | Likely bugs and production risks (1-22) | Wed 2026-12-02 | Done: #93 to #99 |
| B | Duplication (23-39, plus #22 moved from A) | Thu 2026-12-03 | Done: #101 to #108 (and #104, which restored the group A table) |
| C | Layering and design (40-59) | Fri 2026-12-04 (first half), Sat 2026-12-05 (rest) | #110 to #118 |
| D | Magic values and minor issues (60-72) | Sun 2026-12-06 (#60 to #66), Mon 2026-12-07 (rest) | First half: #120 to #122 |

Items that touch the same code and can be tested together share one PR. Items that need a product or
deployment decision are not changed. They stay in the table with the reason.

## Status

The Status column is updated as the PRs land. `open` means not started.

Group A is finished (PRs #93 to #99). Of its 22 items, 12 are fixed (#1, #2, #3, #4, #8, #10, #12, #15, #17, #18, #19,
#21), 1 was checked and needed no change (#5), 3 got a warning because a real fix would change the API or startup
behaviour (#6, #7, #11), 4 need a decision or facts first (#9, #13, #14, #16), 1 is a won't-fix (#20), and 1 moved to
group B (#22).

Group B is finished (PRs #101 to #103 and #105 to #108; #104 restored the group A table that an earlier docs change
had deleted). Of its 18 items (#22 moved from A, plus #23 to #39), 16 are fixed (#22 to #34, #36, #37, #38) and 2 were
left as they are on purpose (#35, #39). Review findings that held up were fixed in the same PRs. The ones worth knowing:
a failed or faulted cache entry is now dropped by the fetch itself, so it is not kept when every caller cancels (#105),
and a sync retry clears the change tracker first (#106).

### Observations from the group A reviews

- **Retry and the change tracker.** `ReplaceAllAsync` in both repositories runs inside an execution strategy that retries
  the whole delegate on the same `DbContext`, so entities from a failed attempt could still be tracked when the retry
  added them again. Fixed in #106: the shared sync helper clears the change tracker at the start of each attempt.
- **Warning volume.** An unknown load or type code (#6) logs once per bus, so a new LTA code on many buses repeats the
  warning on every poll. Deduplicating it needs shared state, which the backend rules rule out, so it stays.
- **No nearby-stops index.** #4 filters by latitude and longitude in the database but adds no index. The table is about
  5,000 rows, and an index needs a migration.

## A. Likely bugs and production risks

| # | Issue | Where | Status |
|---|---|---|---|
| 1 | Lenient HH:MM parser accepts negative times: `int.TryParse` takes a sign and spaces, so `"-059"` is -59 minutes. `GetBusServiceDetailsService` uses a strict regex for the same format, so the two parsers disagree. *(by reading)* | `OnLah.Application/RouteTracker/ServiceHours.cs:86-95`, `OnLah.Application/BusServices/GetBusServiceDetailsService.cs:96` | fixed in #94 |
| 2 | Captive HTTP clients: singletons resolve transient typed `LtaBusClient` and `LtaTrainAlertClient` once, so HttpClientFactory handler rotation never applies | `OnLah.Infrastructure/Extensions/InfrastructureExtensions.cs:41-44, 49-52` | fixed in #95 |
| 3 | Unbounded paging: the loop continues while a page is full, with no page cap. If LTA ignores `$skip` it loops forever | `OnLah.Infrastructure/Lta/LtaBusNetworkClient.cs:32-48`, `LtaBusStopClient.cs:25-39` | fixed in #95 |
| 4 | Full-table scan per request: every nearby request loads all stops and computes distances in memory | `OnLah.Application/BusStops/GetNearbyStopsService.cs:19-22` | fixed in #96 |
| 5 | Search may run client-side: `Regex.IsMatch` only stays server-side if EF translates it. Verify with a query log | `OnLah.Infrastructure/Persistence/Repositories/BusStopRepository.cs:39-40` | checked, no change: the logged SQL is a parameterised `~*` regex, so it runs in Postgres (#96) |
| 6 | Unknown LTA codes default to the best case (`SeatsAvailable`, `SingleDeck`, `SEA`, `SD`) | `OnLah.Infrastructure/Lta/LtaBusClient.cs:116-129`, `OnLah.Application/RouteTracker/RouteTrackerService.cs:130-142` | warning added in #99. The fallback stays because the contract has no unknown value; adding one is a breaking decision |
| 7 | Unparseable train alert `CreatedDate` becomes `DateTimeOffset.MinValue` and reaches mobile | `OnLah.Infrastructure/Lta/LtaTrainAlertClient.cs:103` | warning added in #94. `MinValue` stays until `CreatedAt` can be nullable, which changes the API and the mobile types |
| 8 | Bus arrival timestamps without an offset use the host's local zone, while train alerts assume Singapore time | `OnLah.Infrastructure/Lta/LtaBusClient.cs:113-114` | fixed in #94 |
| 9 | Route and hour lookup failures are logged and become empty data, so the response looks complete | `OnLah.Application/BusArrivals/GetBusArrivalsService.cs:57-61, 72-76` | not changed, needs a decision: showing the gap means a new response field. The failure is already logged as a warning |
| 10 | Sync error text ignores the error kind: any non-Conflict error is 502 with "LTA sent an empty or truncated dataset" | `OnLah.Api/Endpoints/SyncProblem.cs:8-15` | fixed in #97 |
| 11 | Admin key not validated at startup: a missing `Admin:ApiKey` makes every admin endpoint return 401 | `OnLah.Api/Extensions/ApiExtensions.cs:28` | warning added in #93. Failing startup instead is a one-line change if wanted |
| 12 | LTA `BaseUrl` never validated: a missing value fails later at `new Uri(null)` | `OnLah.Infrastructure/Extensions/InfrastructureExtensions.cs:36-37`, `OnLah.Infrastructure/Lta/LtaOptions.cs:8` | fixed in #93 |
| 13 | Requests with no `RemoteIpAddress` share one `unknown` rate-limit bucket. Client IP resolution is unsettled, which is why `ClientIpDiagnostics` exists | `OnLah.Api/Extensions/RateLimitingExtensions.cs:46-49` | not changed, needs deployment facts: which header carries the real client IP is what `ClientIpDiagnostics` is collecting |
| 14 | Operating hours come from the first stop only: if it has `-` or blank times the direction's hours become null | `OnLah.Application/BusServices/GetBusServiceDetailsService.cs:64-70` | not changed on purpose: a later stop's times would be shown as the service's first and last bus |
| 15 | Route resolved twice: the first call only checks for failure and passes a null destination | `OnLah.Application/RouteTracker/RouteTrackerService.cs:28, 38` | fixed in #98 |
| 16 | Visit number silently clamped with `Math.Clamp` | `OnLah.Application/RouteTracker/ServiceRoute.cs:58` | not changed, needs a decision: refusing a bad visit number would change what the API accepts |
| 17 | `FixedTimeEquals` returns early on a length mismatch, so the admin key length leaks. Low severity | `OnLah.Application/Admin/AdminKeyValidator.cs:13-15` | fixed in #93 |
| 18 | Regex term invariant is unenforced: `StopSearchTerm.Text` is not validated but is interpolated into a regex | `OnLah.Domain/BusStops/StopSearchQuery.cs:33-36`, `BusStopRepository.cs:34` | fixed in #96 |
| 19 | Lazy `IEnumerable` is re-enumerated on each execution-strategy retry | `OnLah.Infrastructure/Persistence/Repositories/BusNetworkRepository.cs:41-55` | fixed in #97 |
| 20 | Two independent DB queries are awaited one after the other | `OnLah.Application/BusArrivals/GetBusArrivalsService.cs:24-25` | won't fix: both queries use one scoped `DbContext`, which is not thread-safe |
| 21 | Misleading empty-lookup expression: the `ArrivalRoute("", "", "")` selector never runs | `OnLah.Application/BusArrivals/GetBusArrivalsService.cs:60` | fixed in #98 |
| 22 | The cache calls the inner client while holding its lock | `OnLah.Application/BusArrivals/CachedBusArrivalClient.cs:42`, `OnLah.Application/TrainAlerts/CachedTrainAlertClient.cs:39` | fixed in #105, with #33 |

## B. Duplication

| # | Issue | Where | Status |
|---|---|---|---|
| 23 | Sync endpoint try/catch and `LogSyncFailed` copied | `OnLah.Api/Endpoints/BusServices/BusServiceEndpoints.cs:43-63`, `BusStops/BusStopEndpoints.cs:66-86` | fixed in #101 |
| 24 | The 422 validation-mapping block repeated five times | `BusArrivalEndpoints.cs`, `BusServiceEndpoints.cs`, `BusStopEndpoints.cs` (twice), `RouteTrackerEndpoints.cs` | fixed in #101 |
| 25 | `StatusFor` duplicated | `BusArrivalEndpoints.cs`, `RouteTrackerEndpoints.cs:39-44` | fixed in #101 |
| 26 | `ReferenceDataMaxAge` duplicated | `BusServiceEndpoints.cs:11`, `BusStopEndpoints.cs:10` | fixed in #101 |
| 27 | `Haversine` duplicates `GeoPoint.DistanceMetersTo`, including the radius constant and `ToRadians` | `OnLah.Application/BusStops/GetNearbyStopsService.cs:37-48`, `OnLah.Domain/Common/GeoPoint.cs:11-18` | fixed in #102 |
| 28 | Singapore offset defined twice | `OnLah.Application/RouteTracker/ServiceHours.cs:11`, `OnLah.Infrastructure/Lta/LtaTrainAlertClient.cs:97-98` | fixed in #102 |
| 29 | HttpClient setup (base address, timeout, `AccountKey` header literal) copied in four LTA constructors, each mutating the injected client | `LtaBusClient.cs:17-26`, `LtaBusNetworkClient.cs:16-24`, `LtaBusStopClient.cs:15-23`, `LtaTrainAlertClient.cs:18-26` | fixed in #103 |
| 30 | Paging loop and `PageSize = 500` duplicated | `LtaBusNetworkClient.cs:12, 32-48`, `LtaBusStopClient.cs:11, 25-39` | fixed in #95, as part of #3 |
| 31 | `MapTiming` and `MapLiveBus` both parse monitored, feature, destination and type | `LtaBusClient.cs:96-110`, `LtaBusClient.Live.cs:27-42` | fixed in #103 |
| 32 | Load and type code mapping split across layers | `LtaBusClient.cs:116-129`, `RouteTrackerService.cs:130-142` | fixed in #103 |
| 33 | Single-flight caching duplicated | `CachedBusArrivalClient.cs`, `CachedTrainAlertClient.cs` | fixed in #105 |
| 34 | Transaction and advisory-lock scaffold duplicated | `BusNetworkRepository.cs:41-55`, `BusStopRepository.cs:43-55` | fixed in #106 |
| 35 | The two sync services are structurally identical | `BusStopSyncService.cs`, `BusNetworkSyncService.cs` | not changed on purpose, see the note below the table |
| 36 | Case-insensitive fallback duplicated | `GetBusServiceDetailsService.cs:21-27`, `RouteTrackerService.cs:54-62` | fixed in #107 |
| 37 | Stop lookup by code repeated | `GetBusServiceDetailsService.LookupStopsAsync`, `RouteTrackerService.LoadStopsAsync`, `GetBusArrivalsService.LoadRoutesAsync` | fixed in #107 |
| 38 | Failure classification split between `IsExpectedFailure` and `LogFailure`; the default branch mislabels exceptions | `LtaTrainAlertClient.cs:56-77` | fixed in #108 |
| 39 | `Create` factories only repeat `required` initializers | `BusRoute.cs:20-47`, `BusService.cs:18-43`, `BusStop.cs:13-26` | not changed on purpose, see the note below the table |

**Note on #35.** The two sync services differ in what they read (one dataset against two), in their size checks and in
their log messages. A shared base would need generics and a hook for each difference, and would read worse than the few
lines it saves. The part that really was identical, the transaction and lock, is shared in #106.

**Note on #39.** The factories give the sync code and 19 test files a positional way to build these entities, and
`BusStop` keeps a private constructor on purpose. Removing them means rewriting every call site into an object
initializer for no change in behaviour, so they stay.

## C. Layering and design

| # | Issue | Where | Status |
|---|---|---|---|
| 40 | JSON wire attributes in the Application layer | `OnLah.Application/RouteTracker/RouteTrackerDto.cs:5-12` | left on purpose: the wire names also produce the OpenAPI enum values, so moving them needs a custom converter and schema work |
| 41 | LTA DTO `LtaBusStop` lives in Application and is copied 1:1 from `LtaBusStopItem`. `ILtaBusStopClient` yields it, while `ILtaBusNetworkClient` yields domain types | `ILtaBusStopClient.cs:3-9`, `LtaBusStopClient.cs:35` | fixed in #113 |
| 42 | Request types and validators live in Api endpoint files | `BusArrivalEndpoints.cs:49-67`, `BusServiceEndpoints.cs:66-75`, `BusStopEndpoints.cs:89-115`, `RouteTrackerEndpoints.cs:47-67` | fixed in #116 |
| 43 | Several types per file | `ClientIpDiagnostics.cs`, `RateLimitingExtensions.cs`, `BusArrival.cs`, `BusNetworkConfiguration.cs`, `StopSearchQuery.cs` | fixed in #112 |
| 44 | Search abbreviation table and parsing live in Domain, and `IBusStopRepository` takes the type | `StopSearchQuery.cs:11-21`, `IBusStopRepository.cs:6` | fixed in #113 |
| 45 | Anemic domain entities with public required setters and raw string codes | `BusStop.cs`, `BusService.cs`, `BusRoute.cs` | left on purpose: same trade-off as #39, every call site (19 test files) would be rewritten for no change in behaviour |
| 46 | `CountAsync` returns a tuple in one repository and an `int` in the other | `IBusNetworkRepository.cs:9`, `IBusStopRepository.cs:9` | left on purpose: the network repository counts two tables, so a pair is the honest shape |
| 47 | Sync services return different shapes: `Result<int>` (wrapped by the endpoint) and a record | `BusStopSyncService`, `BusNetworkSyncService` | fixed in #111 |
| 48 | `Result<T>.Value` is `T?`, so `.Value!` appears at about eight call sites | `OnLah.Domain/Common/Result.cs:21` | fixed in #115 |
| 49 | Test-only API in production: `Result.Failure`, `ErrorKind.Validation`, `DomainError.Validation` | `Result.cs:31`, `Error.cs:7, 19-20` | fixed in #115 |
| 50 | Redundant `.Length(5)` next to `MatchStopCodeFormat` | `BusArrivalEndpoints.cs:60-63` | fixed in #110 |
| 51 | Inconsistent error envelopes: `AdminKeyFilter` uses `title` only, `GlobalExceptionHandler` hand-builds `ProblemDetails` instead of using `IProblemDetailsService` | `AdminKeyFilter.cs:14-16`, `GlobalExceptionHandler.cs:21-29` | fixed in #118 |
| 52 | Inconsistent status codes across endpoints | `BusServiceEndpoints.cs:36-38`, `BusStopEndpoints.cs:37-39`, `BusArrivalEndpoints.cs`, `RouteTrackerEndpoints.cs` | needs a decision: changing status codes changes the API the mobile app uses |
| 53 | Inconsistent response envelopes: arrivals and train alerts are wrapped, bus stops are bare arrays | endpoints | needs a decision: wrapping or unwrapping responses changes the API and the mobile contract fixtures |
| 54 | Inconsistent query parameter names: `stopCode` vs `busStopCode` | `BusArrivalEndpoints.cs`, `RouteTrackerEndpoints.cs` | needs a decision: renaming a query parameter changes the API the mobile app calls |
| 55 | Inconsistent LTA error strategy: two clients return domain `Unavailable`, two throw from `EnsureSuccessStatusCode` | `LtaBusNetworkClient.cs:54`, `LtaBusStopClient.cs:45` | left on purpose: the bulk clients stream with IAsyncEnumerable, which cannot return a Result partway through, and the sync endpoint already turns their exception into a logged 502 |
| 56 | Mixed constructor style (primary vs explicit) | various services | fixed in #117 (the four LTA clients and the private constructors of ServiceHours and ServiceRoute stay, because their constructors do more than store arguments) |
| 57 | Parameter `serviceNo` reassigned | `GetBusServiceDetailsService.cs:26` | no change needed: the parameter is no longer reassigned (checked in #110) |
| 58 | `LtaBusClient` implements two ports and owns HTTP and mapping | `LtaBusClient.cs`, `LtaBusClient.Live.cs` | left on purpose: both ports share one fetch and parse path, and splitting it needs a shared type plus DI and logger-category changes that tests depend on |
| 59 | Stringly-typed fields: `Load`, `Type`, `Feature`, `Direction`, `Category`, direction ints | `RouteTrackerDto.cs:21-23`, `TrainAlertDetail`, `BusService` | needs a decision: Load, Type and Feature carry LTA's own codes on purpose, and the mobile contract fixtures pin them |

## D. Magic values and minor issues

| # | Issue | Where | Status |
|---|---|---|---|
| 60 | Magic numbers: snap and tie distances, tied spread, last-bus window, 0.8 retained fraction, `Status != 2`, Singapore bounding box, result limits, option defaults, validator bounds | `StopsAwayCalculator.cs:14, 16`, `ServiceHours.cs:12-13`, `ReplacementSize.cs`, `LtaTrainAlertClient.cs:80`, `GeoPoint.cs:9`, `SearchBusStopsService.cs:8`, `LtaOptions.cs:9-11`, `ValidationRules.cs:13`, `BusStopEndpoints.cs` | fixed in #122 (the option defaults in `LtaOptions` and the validator bounds are left as they are, the bounds because those files moved in #116) |
| 61 | `DistanceMeters` hard-coded to `0` in search results | `SearchBusStopsService.cs:21` | needs a decision: returning null or dropping the field changes the search response the mobile app reads |
| 62 | Health check swallows the exception without logging | `OnLah.Api/Health/DatabaseHealthCheck.cs:24-26` | fixed in #120 |
| 63 | `GlobalExceptionHandler` writes `application/json`, not `application/problem+json` *(by reading)* | `GlobalExceptionHandler.cs:28-29` | fixed in #118: the handler now writes through `IProblemDetailsService`, which answers with `application/problem+json` |
| 64 | CORS uses `AllowAnyHeader` and `AllowAnyMethod` | `ApiExtensions.cs:42-44` | fixed in #121 (methods narrowed to GET; headers stay open on purpose) |
| 65 | `ClientIpDiagnostics` is temporary debugging code shipped to production | `OnLah.Api/Extensions/ClientIpDiagnostics.cs` | needs a decision: removing it is a deployment call, because it is the tool for finding which header carries the real client IP behind the host's proxies |
| 66 | Duplicate `OnStarting` header pattern | `ApiExtensions.cs:53-63`, `CacheControlFilter.cs:12-17` | left on purpose: the two places share only the framework call, one runs for every response and the other per endpoint on a status condition |
| 67 | Fully qualified `System.Net.IPNetwork` with no `using` | `ApiExtensions.cs:87` | open |
| 68 | Field declared mid-class | `LtaTrainAlertClient.cs:97-98` | open |
| 69 | `LtaService` name clashes with the domain `BusService` concept | `LtaBusArrivalResponse.cs:10` | open |
| 70 | Nested ternary with a pattern binding is hard to read | `ServiceRoute.cs:37` | open |
| 71 | Cache prune scans every entry under the lock on each miss | `CachedBusArrivalClient.cs:57-61` | fixed in #105 |
| 72 | Unbounded list passed into `Contains` | `BusStopRepository.cs:57-63` | open |
