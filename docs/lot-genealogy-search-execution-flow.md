# Lot Genealogy Search Execution Flow

## Purpose
This document describes the actual function execution path after a user clicks `Search` on the Lot Genealogy page.

It is intended to help debug cases where:
- the API logs show genealogy resolution completed
- the MAUI page keeps showing the loading state
- no final tree response is rendered

The current implementation is based on the code in:
- [LotGenealogy.razor](/c:/Users/SBOAAAPP09T2/source/repos/MauiApp1/Components/Pages/LotGenealogy.razor)
- [LotGenealogyApiClient.cs](/c:/Users/SBOAAAPP09T2/source/repos/MauiApp1/MES.Dashboard.Infrastructure/Sync/LotGenealogyApiClient.cs)
- [LotGenealogyController.cs](/c:/Users/SBOAAAPP09T2/source/repos/MauiApp1/MES.SyncApi/Controllers/LotGenealogyController.cs)
- [GenealogyInputResolutionService.cs](/c:/Users/SBOAAAPP09T2/source/repos/MauiApp1/MES.SyncApi/Services/Genealogy/GenealogyInputResolutionService.cs)
- [GenealogyTraversalService.cs](/c:/Users/SBOAAAPP09T2/source/repos/MauiApp1/MES.SyncApi/Services/Genealogy/GenealogyTraversalService.cs)
- [GenealogyEnrichmentService.cs](/c:/Users/SBOAAAPP09T2/source/repos/MauiApp1/MES.SyncApi/Services/Genealogy/GenealogyEnrichmentService.cs)
- [GenealogyQueryService.cs](/c:/Users/SBOAAAPP09T2/source/repos/MauiApp1/MES.SyncApi/Services/Genealogy/GenealogyQueryService.cs)

## High-Level Flow

### UI layer
1. User clicks `Search`.
2. `LotGenealogy.SearchAsync()` runs.
3. `isLoading = true`.
4. `GenealogyApiClient.GetTreeAsync(...)` is awaited.
5. UI remains in loading state until the awaited HTTP call completes, throws, or is cancelled.

### Client API layer
6. `LotGenealogyApiClient.GetTreeAsync(...)` calls `ISyncApiClient.PostJsonAsync(...)`.
7. `SyncApiClient.PostJsonAsync(...)`:
   - gets a bearer token
   - builds `POST api/v1/genealogy/tree`
   - sends the HTTP request
   - waits for the server response body
   - deserializes JSON into `LotGenealogyTreeResponse`

### Server API layer
8. `LotGenealogyController.Tree(...)` receives the request.
9. It calls `GenealogyTraversalService.BuildTreeAsync(...)`.

### Server genealogy service layer
10. `GenealogyTraversalService.BuildTreeAsync(...)` calls `GenealogyInputResolutionService.ResolveAsync(...)`.
11. `GenealogyInputResolutionService.ResolveAsync(...)` calls the appropriate resolver in `GenealogyQueryService`:
   - `ResolveLotIdAsync(...)`
   - `ResolveWaferIdAsync(...)`
   - `ResolveBoxIdAsync(...)`
12. If resolution succeeds, traversal continues.
13. `GenealogyTraversalService.BuildNodeAsync(...)` recursively builds the upstream tree.
14. After the tree is built, `GenealogyEnrichmentService.EnrichAsync(...)` enriches every node.
15. The controller returns `200 OK` with the full response.

### Back to the UI
16. `SyncApiClient.PostJsonAsync(...)` receives and deserializes the response.
17. `SearchAsync()` assigns:
   - `result`
   - `selectedNode`
   - `selectedTimelineSection`
18. `finally` runs and sets `isLoading = false`.
19. The page renders the tree and detail panel.

## Detailed Execution Path

## A. UI search trigger
Function:
- `Components/Pages/LotGenealogy.razor`

Method:
- `SearchAsync()`

Important behavior:
- loading state begins before the HTTP call
- loading state ends only in the `finally` block
- if the HTTP call never completes, the page will look like it is loading forever

Relevant code path:
1. clear `errorMessage`
2. clear `exportMessage`
3. set `isLoading = true`
4. await `GenealogyApiClient.GetTreeAsync(...)`
5. assign `result`
6. set selected node
7. `finally => isLoading = false`

## B. Client API request
Functions:
- `LotGenealogyApiClient.GetTreeAsync(...)`
- `SyncApiClient.PostJsonAsync<TRequest, TResponse>(...)`

Important behavior:
- a valid token must be obtained before the request is sent
- the method waits for the entire response before returning to the UI
- if the server never finishes the response, the MAUI page will remain loading

Potential stall points here:
- token acquisition
- HTTPS request never returning
- response body never completing
- response JSON deserialization hanging on a very large payload

## C. Controller entry
Function:
- `LotGenealogyController.Tree(...)`

Behavior:
- calls `traversalService.BuildTreeAsync(...)`
- returns `400` for validation errors
- returns `500` for unexpected exceptions

If the request reaches the controller but the UI never returns, then one of these is happening:
- the traversal service is still executing
- the service is blocked on Oracle
- the response serialization is taking a long time

## D. Resolution phase
Functions:
- `GenealogyTraversalService.BuildTreeAsync(...)`
- `GenealogyInputResolutionService.ResolveAsync(...)`
- `GenealogyQueryService.ResolveLotIdAsync(...)` or equivalent

Expected log:
- resolution start
- resolution complete

If logs show:
- `Genealogy resolve completed`
but do not show:
- `Genealogy tree built`

then the problem is after resolution and before the final response is returned.

That means the likely active area is:
- recursive tree building
- enrichment
- response serialization

## E. Recursive traversal phase
Functions:
- `GenealogyTraversalService.BuildTreeAsync(...)`
- `GenealogyTraversalService.BuildNodeAsync(...)`
- `GenealogyQueryService.GetLotSnapshotAsync(...)`
- `GenealogyQueryService.GetParentCandidatesAsync(...)`

Per node, traversal currently does:
1. load node snapshot
2. create node DTO
3. stop if `OPER = 11010`
4. load all parent candidates
5. recurse into each parent

Important note:
There is currently no per-node logging inside `BuildNodeAsync(...)`.

So if logs stop after resolution, the request may be hanging inside:
- `GetLotSnapshotAsync(...)`
- `GetParentCandidatesAsync(...)`
- deep recursion caused by many candidate edges
- repeated traversal into a very large inferred branch set

## F. Enrichment phase
Functions:
- `GenealogyEnrichmentService.EnrichAsync(...)`
- `GenealogyEnrichmentService.EnrichNodeAsync(...)`

Per node enrichment currently does:
1. `GetOperationNameAsync(...)`
2. `GetLossQtyAsync(...)`
3. `GetPanelOrSubPanelIdsAsync(...)`
4. `GetReelIdsAsync(...)`
5. `GetBoxIdsAsync(...)`
6. if timeline enabled:
   - `GetTimelineEntriesAsync(...)`
   - for each entry: `GetOperationNameAsync(...)`
7. recurse into child nodes

This can become expensive because it is effectively:
- multiple Oracle queries per node
- plus a timeline query per node

If the logs show resolution complete but the final tree-built log never appears, enrichment is one of the most likely places for long delays.

## G. Response serialization and client deserialization
After enrichment completes, two more expensive steps can still happen:

### Server-side JSON serialization
The API must serialize:
- full tree
- all timeline sections
- all node and edge metadata

### Client-side JSON deserialization
`SyncApiClient.PostJsonAsync(...)` then deserializes the full payload.

If the tree is large, the API may have actually finished the business logic but still be spending time:
- serializing the response
- transferring the response
- deserializing on the MAUI client

## Debugging Interpretation of Current Logs
If you see:
- `Genealogy Resolved Complete`
and then nothing else

the likely execution zone is:

1. `GenealogyTraversalService.BuildNodeAsync(...)`
2. `GenealogyEnrichmentService.EnrichAsync(...)`
3. response serialization

The UI keeps loading forever because `SearchAsync()` is still awaiting:
- `GenealogyApiClient.GetTreeAsync(...)`

That means the UI is not the root cause yet.
The awaited API call has not completed.

## Best Breakpoints to Set

### MAUI
Set breakpoints in:
- `LotGenealogy.SearchAsync()`
- after `await GenealogyApiClient.GetTreeAsync(...)`
- inside the `catch`
- inside the `finally`

Interpretation:
- if the breakpoint after `await` is never hit, the client is still waiting for the API
- if `catch` is never hit either, no exception has returned to the client

### API controller
Set breakpoints in:
- `LotGenealogyController.Tree(...)`
- just before `return Ok(response);`

Interpretation:
- if `return Ok(response)` is never reached, the service is still executing
- if it is reached but the UI still spins, the issue may be serialization or client receive/deserialization

### Traversal
Set breakpoints in:
- `GenealogyTraversalService.BuildTreeAsync(...)`
- first line of `BuildNodeAsync(...)`
- after `GetLotSnapshotAsync(...)`
- after `GetParentCandidatesAsync(...)`

Interpretation:
- if `BuildNodeAsync(...)` is re-entering many times, recursion size is the issue
- if it stalls before returning from `GetParentCandidatesAsync(...)`, Oracle query time is the issue

### Enrichment
Set breakpoints in:
- `GenealogyEnrichmentService.EnrichAsync(...)`
- first line of `EnrichNodeAsync(...)`
- after `GetTimelineEntriesAsync(...)`

Interpretation:
- if traversal completes but enrichment is slow, timeline or per-node enrichment queries are the problem

## Likely Root Causes for “Resolve complete, UI still loading”

### 1. Enrichment is too expensive
This is currently the most likely cause.

Reason:
- Phase 3 enrichment performs several Oracle calls per node
- timeline is loaded for every node, not just the selected branch

### 2. Parent candidate expansion is too broad
This is also likely.

Reason:
- Phase 2 currently treats some relationship pairs bidirectionally
- inferred links from wafer tables can enlarge the tree quickly

### 3. Large response payload
Possible when:
- many nodes are returned
- every node includes timeline data

### 4. One Oracle query is slow or blocked
Possible in:
- `GetParentCandidatesAsync(...)`
- `GetTimelineEntriesAsync(...)`
- current-table and history-table fallbacks

## Current Logging Gaps
Current logs exist for:
- resolve start / complete
- enrichment complete
- tree complete
- export complete

Current logs do not exist for:
- each recursion depth
- each node snapshot load
- each parent-candidate query
- each enrichment subquery

Because of that, a hang between resolution and completion is still too coarse to localize from logs alone.

## Recommended Next Debug Step
To narrow the issue quickly, add temporary logs in these places:

1. start and end of `BuildNodeAsync(...)`
2. after `GetParentCandidatesAsync(...)` with candidate count
3. start and end of `EnrichNodeAsync(...)`
4. after `GetTimelineEntriesAsync(...)` with entry count

That will tell you whether the request is slow because of:
- recursion size
- candidate explosion
- enrichment cost
- timeline size

## Short Debug Checklist
1. Confirm the request reaches `LotGenealogyController.Tree(...)`.
2. Confirm `ResolveAsync(...)` returns a lot.
3. Check whether `BuildNodeAsync(...)` keeps recursing.
4. Check whether `EnrichAsync(...)` starts and finishes.
5. Check whether `return Ok(response)` is reached.
6. If yes, inspect response size and client deserialization time.

## Practical Conclusion
If the log stops after resolution, the page is not truly frozen.
It is still waiting on the API call.

The most likely bottleneck in the current implementation is the combination of:
- recursive upstream traversal
- per-node enrichment
- per-node timeline loading

especially for lots that produce many inferred or history-derived branches.
