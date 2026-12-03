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
| B | Duplication (23-39) | Thu 2026-12-03 | Same rule |
| C | Layering and design (40-59) | Fri 2026-12-04 | Same rule |
| D | Magic values and minor issues (60-72) | Sat 2026-12-05 | Same rule |

Items that touch the same code and can be tested together share one PR. Items that need a product or
deployment decision are not changed. They stay in the table with the reason.

## Status

The Status column is updated as the PRs land. `open` means not started.

Group A is finished (PRs #93 to #99). Of its 22 items, 12 are fixed (#1, #2, #3, #4, #8, #10, #12, #15, #17, #18, #19,
#21), 1 was checked and needed no change (#5), 3 got a warning because a real fix would change the API or startup
behaviour (#6, #7, #11), 4 need a decision or facts first (#9, #13, #14, #16), 1 is a won't-fix (#20), and 1 moved to
group B (#22).

### Observations from the group A reviews

- **Retry and the change tracker.** `ReplaceAllAsync` in both repositories runs inside an execution strategy that retries
  the whole delegate on the same `DbContext`. If a transient failure comes at commit, entities from the first attempt may
  still be tracked when the retry adds them again. It predates group A and was not reproduced, so nothing changed. A
  fix would be a `ChangeTracker.Clear()` at the start of the delegate, with a test that forces a commit failure.
- **Warning volume.** An unknown load or type code (#6) logs once per bus, so a new LTA code on many buses repeats the
  warning on every poll. Deduplicating it needs shared state, which the backend rules rule out, so it stays.
- **No nearby-stops index.** #4 filters by latitude and longitude in the database but adds no index. The table is about
  5,000 rows, and an index needs a migration.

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
| 33 | Single-flight caching duplicated | `CachedBusArrivalClient.cs`, `CachedTrainAlertClient.cs` | open |
| 34 | Transaction and advisory-lock scaffold duplicated | `BusNetworkRepository.cs:41-55`, `BusStopRepository.cs:43-55` | open |
| 35 | The two sync services are structurally identical | `BusStopSyncService.cs`, `BusNetworkSyncService.cs` | open |
| 36 | Case-insensitive fallback duplicated | `GetBusServiceDetailsService.cs:21-27`, `RouteTrackerService.cs:54-62` | open |
| 37 | Stop lookup by code repeated | `GetBusServiceDetailsService.LookupStopsAsync`, `RouteTrackerService.LoadStopsAsync`, `GetBusArrivalsService.LoadRoutesAsync` | open |
| 38 | Failure classification split between `IsExpectedFailure` and `LogFailure`; the default branch mislabels exceptions | `LtaTrainAlertClient.cs:56-77` | open |
| 39 | `Create` factories only repeat `required` initializers | `BusRoute.cs:20-47`, `BusService.cs:18-43`, `BusStop.cs:13-26` | open |

## C. Layering and design

| # | Issue | Where | Status |
|---|---|---|---|
| 40 | JSON wire attributes in the Application layer | `OnLah.Application/RouteTracker/RouteTrackerDto.cs:5-12` | open |
| 41 | LTA DTO `LtaBusStop` lives in Application and is copied 1:1 from `LtaBusStopItem`. `ILtaBusStopClient` yields it, while `ILtaBusNetworkClient` yields domain types | `ILtaBusStopClient.cs:3-9`, `LtaBusStopClient.cs:35` | open |
| 42 | Request types and validators live in Api endpoint files | `BusArrivalEndpoints.cs:49-67`, `BusServiceEndpoints.cs:66-75`, `BusStopEndpoints.cs:89-115`, `RouteTrackerEndpoints.cs:47-67` | open |
| 43 | Several types per file | `ClientIpDiagnostics.cs`, `RateLimitingExtensions.cs`, `BusArrival.cs`, `BusNetworkConfiguration.cs`, `StopSearchQuery.cs` | open |
| 44 | Search abbreviation table and parsing live in Domain, and `IBusStopRepository` takes the type | `StopSearchQuery.cs:11-21`, `IBusStopRepository.cs:6` | open |
| 45 | Anemic domain entities with public required setters and raw string codes | `BusStop.cs`, `BusService.cs`, `BusRoute.cs` | open |
| 46 | `CountAsync` returns a tuple in one repository and an `int` in the other | `IBusNetworkRepository.cs:9`, `IBusStopRepository.cs:9` | open |
| 47 | Sync services return different shapes: `Result<int>` (wrapped by the endpoint) and a record | `BusStopSyncService`, `BusNetworkSyncService` | open |
| 48 | `Result<T>.Value` is `T?`, so `.Value!` appears at about eight call sites | `OnLah.Domain/Common/Result.cs:21` | open |
| 49 | Test-only API in production: `Result.Failure`, `ErrorKind.Validation`, `DomainError.Validation` | `Result.cs:31`, `Error.cs:7, 19-20` | open |
| 50 | Redundant `.Length(5)` next to `MatchStopCodeFormat` | `BusArrivalEndpoints.cs:60-63` | open |
| 51 | Inconsistent error envelopes: `AdminKeyFilter` uses `title` only, `GlobalExceptionHandler` hand-builds `ProblemDetails` instead of using `IProblemDetailsService` | `AdminKeyFilter.cs:14-16`, `GlobalExceptionHandler.cs:21-29` | open |
| 52 | Inconsistent status codes across endpoints | `BusServiceEndpoints.cs:36-38`, `BusStopEndpoints.cs:37-39`, `BusArrivalEndpoints.cs`, `RouteTrackerEndpoints.cs` | open |
| 53 | Inconsistent response envelopes: arrivals and train alerts are wrapped, bus stops are bare arrays | endpoints | open |
| 54 | Inconsistent query parameter names: `stopCode` vs `busStopCode` | `BusArrivalEndpoints.cs`, `RouteTrackerEndpoints.cs` | open |
| 55 | Inconsistent LTA error strategy: two clients return domain `Unavailable`, two throw from `EnsureSuccessStatusCode` | `LtaBusNetworkClient.cs:54`, `LtaBusStopClient.cs:45` | open |
| 56 | Mixed constructor style (primary vs explicit) | various services | open |
| 57 | Parameter `serviceNo` reassigned | `GetBusServiceDetailsService.cs:26` | open |
| 58 | `LtaBusClient` implements two ports and owns HTTP and mapping | `LtaBusClient.cs`, `LtaBusClient.Live.cs` | open |
| 59 | Stringly-typed fields: `Load`, `Type`, `Feature`, `Direction`, `Category`, direction ints | `RouteTrackerDto.cs:21-23`, `TrainAlertDetail`, `BusService` | open |

## D. Magic values and minor issues

| # | Issue | Where | Status |
|---|---|---|---|
| 60 | Magic numbers: snap and tie distances, tied spread, last-bus window, 0.8 retained fraction, `Status != 2`, Singapore bounding box, result limits, option defaults, validator bounds | `StopsAwayCalculator.cs:14, 16`, `ServiceHours.cs:12-13`, `ReplacementSize.cs`, `LtaTrainAlertClient.cs:80`, `GeoPoint.cs:9`, `SearchBusStopsService.cs:8`, `LtaOptions.cs:9-11`, `ValidationRules.cs:13`, `BusStopEndpoints.cs` | open |
| 61 | `DistanceMeters` hard-coded to `0` in search results | `SearchBusStopsService.cs:21` | open |
| 62 | Health check swallows the exception without logging | `OnLah.Api/Health/DatabaseHealthCheck.cs:24-26` | open |
| 63 | `GlobalExceptionHandler` writes `application/json`, not `application/problem+json` *(by reading)* | `GlobalExceptionHandler.cs:28-29` | open |
| 64 | CORS uses `AllowAnyHeader` and `AllowAnyMethod` | `ApiExtensions.cs:42-44` | open |
| 65 | `ClientIpDiagnostics` is temporary debugging code shipped to production | `OnLah.Api/Extensions/ClientIpDiagnostics.cs` | open |
| 66 | Duplicate `OnStarting` header pattern | `ApiExtensions.cs:53-63`, `CacheControlFilter.cs:12-17` | open |
| 67 | Fully qualified `System.Net.IPNetwork` with no `using` | `ApiExtensions.cs:87` | open |
| 68 | Field declared mid-class | `LtaTrainAlertClient.cs:97-98` | open |
| 69 | `LtaService` name clashes with the domain `BusService` concept | `LtaBusArrivalResponse.cs:10` | open |
| 70 | Nested ternary with a pattern binding is hard to read | `ServiceRoute.cs:37` | open |
| 71 | Cache prune scans every entry under the lock on each miss | `CachedBusArrivalClient.cs:57-61` | open |
| 72 | Unbounded list passed into `Contains` | `BusStopRepository.cs:57-63` | open |
