# API Conventions (Phase 1 / T9, plus the T4/T5 decisions made in this pass)

Reference for adding new controllers/endpoints (including the AI controllers coming in later
phases) so the whole surface — old and new — stays consistent.

## Versioning (already established, confirmed here)

Every controller carries:

```csharp
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiController]
```

(`JobListingController` and `ApplicationController`/`ResumeController` override the route
segment — `jobs`, `applications`, `resume` — instead of using `[controller]`; follow whichever
of those two patterns reads better for the new resource, but always keep the
`api/v{version:apiVersion}/...` prefix.) New AI controllers (matching, explainability, career
advisor, learning recommendations, internal mobility) start at `[ApiVersion("1.0")]` too, same
as everything else — bump to `2.0` only if a breaking change to an *existing* endpoint is ever
needed, not for adding new endpoints.

## Error handling (T4 decision)

As of this pass, controllers **do not** wrap actions in try/catch anymore. Every action lets
exceptions propagate to `ExceptionMiddleware`, which maps `NotFoundException` → 404,
`UnauthorizedException` → 403, `ValidationException` → 400, `DuplicateException` → 409, and
anything else → 500. Before this change, every controller's own catch-all returned 400 for
every failure, which meant the middleware's status-code mapping never actually ran — that's
fixed now, and it's also why controllers are simpler: an action is just
"call the service, log success if worth logging, return the result."

New controllers should follow the same shape — no try/catch, no manual error-response
construction. If a new AI-specific failure mode needs its own status code, add a new exception
type next to `NotFoundException`/`ValidationException`/etc. in `CareerCrafter.Core.Exceptions`
(Phase 3 adds `AIServiceException` for exactly this) and a matching `catch` clause in
`ExceptionMiddleware`, rather than handling it in the controller.

`ModelState.IsValid` checks are not exception handling — they stay as an explicit
`if (!ModelState.IsValid) return BadRequest(ModelState);` at the top of actions that take a
`[FromBody]` DTO, same as before.

## Logging (T5 decision)

log4net is gone; every controller/middleware takes `ILogger<T>` via constructor injection
(Serilog is the provider, configured in `Program.cs`). Keep logging to: one `LogInformation`
call on a clearly meaningful success (a create, a status change, a delete — not every GET), and
let `ExceptionMiddleware` own all failure logging centrally. Use the structured-logging form —
`_logger.LogInformation("User {UserId} did X", userId)` — not string interpolation, so log
fields stay queryable instead of being baked into a message string.
