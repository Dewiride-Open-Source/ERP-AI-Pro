# Application pipeline

Every use case is a command or a query handled by one class. There is no mediator: a handler is resolved from the container by its closed interface and called directly. What the container returns is not the handler itself but a pipeline that wraps it.

## Handlers

| Kind | Request | Handler | Result |
|---|---|---|---|
| Command (changes state) | `ICommand<TResult>` | `ICommandHandler<TCommand, TResult>` | `Task<Result<TResult>>` |
| Query (reads state) | `IQuery<TResult>` | `IQueryHandler<TQuery, TResult>` | `Task<Result<TResult>>` |
| Domain event reaction | `IDomainEvent` | `IDomainEventHandler<TEvent>` | `Task` |

`services.AddHandlersFromAssembly(assembly)` (called by every module's `AddServices`) registers the pipeline steps once, then, for every handler in the assembly, the concrete type as itself and its closed interface as a `CommandHandlerPipeline<TCommand, TResult>` or `QueryHandlerPipeline<TQuery, TResult>` carrying a `HandlerDescriptor(HandlerType, RequestType, Kind)`. Domain event handlers are registered as their closed interface, so a single event may have several. Handlers, their pipelines and the unit-of-work step are scoped; the stateless logging and validation steps are singletons.

## Steps

A step implements `IPipelineStep` and declares its `PipelineStage`. The order comes from the stage, never from registration order, so a step added later cannot reorder the pipeline by accident:

| Stage | Step | What it does |
|---|---|---|
| `Logging` | `LoggingStep` | starts an activity on the source `Dewiride.Erp.Application` named after the request, tags it with the request, handler and kind, logs the outcome (commands at information, queries at debug; a failed result logs its error code, an exception logs a warning and is rethrown) |
| `Validation` | `ValidationStep` | `Validator.TryValidateObject(validateAllProperties: true)` over the request's top-level properties (a nested object is not validated), then its class-level attributes and `IValidatableObject`; a failure returns `Error.Validation("request.invalid", …)` whose `Fields` carry one message list per member name the results carry, and `""` for a result that names no member ([HTTP conventions](http-conventions.md)), so nothing reaches the database |
| `UnitOfWork` | `UnitOfWorkStep` (`BuildingBlocks.Persistence`) | commands only, and only when the handler's assembly owns a context in the `DbContextCatalog` (`DbContextCatalog.OwnedBy`, which throws when an assembly owns more than one): runs the handler inside `EfUnitOfWork.RunAsync` on that context; queries pass straight through |

## Unit of work

`EfUnitOfWork.RunAsync` joins an ambient transaction when one exists. Otherwise it runs the whole use case through the provider's execution strategy: `ChangeTracker.Clear()`, a transaction, the handler, then a loop that takes the domain events off the tracked `IHasDomainEvents` aggregates, saves, dispatches them and saves again, until a round finds no event (at most ten, after which it throws naming the event types that cycle). The events are taken before the save, so an aggregate the handler removed still raises them even though EF detaches its entry once the row is gone. A successful result commits; a failed result rolls back; an exception propagates and rolls back. A `DbUpdateConcurrencyException` becomes `Error.Conflict("concurrency.conflict", …)` naming the entity types, which `ResultExtensions.ToProblem` answers as 409, and so does a save that a unique index or key refuses (SQL Server errors 2601 and 2627): the handler looked for the duplicate before a concurrent transaction committed it, so its read is as stale as an outdated row version (ADR-0039).

A handler therefore never calls `SaveChangesAsync`: it changes tracked entities and returns a `Result`.

Each save of the unit also writes the change records of the recorded entities it saves ([persistence](persistence.md), section "Change records"; [ADR-0043](../adr/0043-change-records-and-the-append-only-audit-schema.md)). They join the same `SaveChangesAsync` and so the same transaction: a unit that fails or rolls back writes none, a retry of the execution strategy replays the use case after `ChangeTracker.Clear()`, which drops the records of the failed attempt, so one set is written, and a round of domain events that throws rolls back the records of the rounds before it. A change whose record cannot be written fails the save like any other database error.

`UnitOfWorkSignal` (scoped, `BuildingBlocks.Persistence/UnitOfWork`) is what a request knows of its unit of work. `Committed` is set once the outermost unit has committed, which the idempotency middleware reads (section "Idempotency"). `AfterCommit(Action callback)` registers work for that moment: `EfUnitOfWork` runs the callbacks once, after the commit and after the execution strategy returned, each in its own `try`/`catch` that logs a failure at `Error` and goes on to the next, so a callback can never turn a committed command into a retry or a failure. A failed result, an exception and an attempt the execution strategy retries drop the callbacks registered so far, so a retry registers its own; only the unit of work runs or drops them (`MarkCommitted` and `MarkRolledBack` are internal), and a unit that joins an ambient transaction leaves its callbacks to the commit of the unit that began it. The outbox publisher registers the job runner's wake there ([integration events](integration-events.md)).

A domain-event handler runs inside the transaction, so a reaction that must not roll back with the aggregate, or that belongs to another module, is an integration event: a handler of the module's `Integration/Publishers` calls `IIntegrationEventPublisher.Publish(context, integrationEvent)`, which adds a row to the module's own outbox, and the next round's `SaveChangesAsync` saves it in the same transaction. The other modules receive it only after the commit, each subscriber in a background-job run and a transaction of its own ([integration events](integration-events.md)).

## Results and ProblemDetails

`ResultExtensions` maps a `Result` to a typed HTTP result: `ToHttpResult()` (200 or 204), `ToCreatedResult(location)` (201 with a `Location` header) and `ToProblem()` for the failure. Every problem carries the `code` extension. A validation error carrying `Fields` becomes `HttpValidationProblemDetails`, so the body has an `errors` member per field:

| `ErrorKind` | Status |
|---|---|
| `Validation` | 400 (`errors` per field when the error carries them) |
| `NotFound` | 404 |
| `Conflict` | 409 |
| `Forbidden` | 403 |
| `TooLarge` | 413 (`Error.TooLarge`, for content a handler refuses after reading it, such as `attachment.too-large`) |
| `UnsupportedType` | 415 (`Error.UnsupportedType`, such as `attachment.unsupported-type`, `attachment.extension-mismatch` and `attachment.content-mismatch`) |
| `Failure` | 422 |

## Paging, sorting and filtering

A list endpoint binds `PagingParameters` (`page`, `pageSize`, `sort`, `filter`) and calls `ToListRequest()`, which parses the three parts and returns a `Result<ListRequest>`; a malformed query answers 400 before the handler runs. The handler resolves the terms against its own allow-lists (`SortableFields<T>`, `FilterableFields<T>`), applies them with `ApplyFilter`/`ApplySort` and materialises with `ToPagedResultAsync`, then maps the page to responses with `ToResponse`.

Wire grammar:

| Part | Grammar | Rules |
|---|---|---|
| Page | `page`, `pageSize` | `page` from 1 and at most `int.MaxValue / pageSize + 1` so the offset cannot overflow, `pageSize` 1 to 200 (default 50); outside → `query.invalid-page` |
| Sort | `field[:asc\|desc]`, terms separated by `,` | at most 5 terms, no repeats, field names are letters and digits starting with a letter; malformed → `query.invalid-sort` |
| Filter | `field:operator:value`, terms separated by `;`, combined with AND | operators `eq`, `ne`, `gt`, `gte`, `lt`, `lte`, `contains`, `in`; `in` takes values separated by `\|` and trims the spaces around them; at most 10 terms and 100 values; malformed → `query.invalid-filter` |

Values are percent-encoded, so a value may itself contain `;`, `:` or `|`. A field outside the allow-list answers `query.invalid-field`, an operator the field does not allow `query.invalid-operator`, and a value that does not parse into the field's type `query.invalid-value` — each one naming what was allowed. The default operator set follows the field type (text allows `contains`, booleans only `eq`/`ne`, ids, enums and `Currency` only equality, everything else the comparisons); a `Currency` value is its ISO 4217 code in capitals. A list that offers one search box over several members declares a search field (`AddSearch`), whose handler says where the text is looked for and whose one operator is `contains`: `text` of the emails list looks in the subject and in the names and addresses of the recipients. Filter values are parameterised, never interpolated into SQL, and `ApplySort` always appends the caller's tie-breaker so paging is deterministic.

## Idempotency

A POST endpoint marked `.RequireIdempotencyKey()` demands an `Idempotency-Key` header carrying a UUID; every route that creates something is marked, except the attachments upload, which the middleware would buffer whole, and `download-links`, where a repeat only creates a second short-lived link. `IdempotencyMiddleware` (after the feature gate, before the endpoint) fingerprints the request with SHA-256 over method, path, query, actor id and body, and claims the key in `platform_idempotency.IdempotencyKeys` keyed by (actor, key). The fingerprint and the body of the stored response are protected with the field protection key, each for its own row, so a number a response shows is not readable there and a response copied into another person's row does not open ([field protection](field-protection.md)):

| Situation | Answer |
|---|---|
| No header | 400 `idempotency.key-missing` |
| Header that is not a single UUID (quotes allowed) | 400 `idempotency.key-invalid` |
| Key free | the endpoint runs; its status, content type, `Location` and body are stored |
| Key in progress | 409 `idempotency.in-progress` |
| Key used with a different fingerprint | 422 `idempotency.key-reused` |
| Key completed | the stored response is replayed with `Idempotency-Replayed: true` |
| Key completed but the response was larger than `Erp:Platform:Idempotency:MaxStoredResponseBytes` | 409 `idempotency.replay-unavailable` |

A 5xx answer or an exception releases the key so the client may retry with it — unless the unit of work already committed (`UnitOfWorkSignal`), in which case the claim stands and a retry answers 409 `idempotency.in-progress` until it expires, because a committed command must not run twice. Keys expire after `Erp:Platform:Idempotency:RetentionPeriod` and `IdempotencyCleanupService` deletes expired rows every `Erp:Platform:Idempotency:CleanupInterval`. The actor is `IActorContext.ActorId` (`HttpActorContext`): a signed-in caller's actor is their Entra object id (the `oid` claim), so each signed-in person has their own key space, while every anonymous caller of a route that allows anonymous access shares the one actor `ActorIds.Anonymous` and so one key space ([ADR-0031](../adr/0031-sign-in-through-entra-in-the-api.md)).
