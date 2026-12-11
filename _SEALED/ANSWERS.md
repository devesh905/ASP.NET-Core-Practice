# _SEALED — Day 1 Answers & Interview Guide

> **SPOILER WARNING:** Do not read this until you have attempted all tickets in `TASKS.md`!

---

## ORD-101 — Public catalog endpoints reject unauthenticated requests

- **Category:** Middleware & Request Pipeline Ordering
- **Location:** `OrderHub/Program.cs` (pipeline registration order) & `OrderHub/Middleware/ApiKeyMiddleware.cs`
- **Root Cause:**
  `app.UseMiddleware<ApiKeyMiddleware>()` is registered **before** `app.UseRouting()`.
  In ASP.NET Core, endpoint matching happens inside `EndpointRoutingMiddleware` (`UseRouting()`). Before `UseRouting()` runs, `HttpContext.GetEndpoint()` always returns `null`. Because `ApiKeyMiddleware` checks `context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>()` to exempt `[AllowAnonymous]` controller actions (`CategoriesController` and `ProductsController` GET endpoints), `endpoint` is always `null`, so every public endpoint falls through to the API key check and returns `401 Unauthorized`.
- **The Fix:**
  Move `app.UseMiddleware<ApiKeyMiddleware>()` **after** `app.UseRouting()` (and before `app.UseAuthorization()` / `app.MapControllers()`):
  ```csharp
  app.UseMiddleware<GlobalExceptionMiddleware>();

  app.UseRouting();
  app.UseMiddleware<ApiKeyMiddleware>();
  app.UseAuthorization();

  app.MapControllers();
  ```
- **Interview-Style Explanation:**
  "In ASP.NET Core's middleware pipeline, middleware executes in registration order. `UseRouting()` is responsible for matching the incoming request path and HTTP method to an `Endpoint` and attaching its metadata (like `[AllowAnonymous]`, `[Authorize]`, or custom attributes) to `HttpContext.Features` (`IEndpointFeature`). Any middleware placed *before* `UseRouting()` sees `HttpContext.GetEndpoint() == null`. A common subtle variant in `.NET 6+` minimal hosting is relying on implicit `UseRouting()` while manually calling `UseRouting()` elsewhere, or putting custom auth/rate-limiting middleware before routing when it inspects endpoint metadata. Note also that `GlobalExceptionMiddleware` should stay *before* routing and auth middleware so it can catch exceptions from all downstream middleware."

---

## ORD-102 — Failed API requests return HTTP 200 OK instead of error status codes

- **Category:** Exception Handling Middleware
- **Location:** `OrderHub/Middleware/GlobalExceptionMiddleware.cs` (`WriteErrorResponseAsync`)
- **Root Cause:**
  `GlobalExceptionMiddleware` catches exceptions, sets `context.Response.ContentType = "application/json"`, and writes the error JSON payload using `WriteAsJsonAsync`, **but never sets `context.Response.StatusCode`**. In ASP.NET Core, `HttpResponse.StatusCode` defaults to `200`, so the response goes out as `200 OK` with an error body.
- **The Fix:**
  Map each exception type to the appropriate HTTP status code and assign `context.Response.StatusCode` **before** calling `WriteAsJsonAsync`:
  ```csharp
  var (statusCode, errorCode, message) = ex switch
  {
      NotFoundException => (StatusCodes.Status404NotFound, "NotFound", ex.Message),
      InsufficientStockException => (StatusCodes.Status400BadRequest, "InsufficientStock", ex.Message),
      BusinessValidationException => (StatusCodes.Status400BadRequest, "ValidationError", ex.Message),
      _ => (StatusCodes.Status500InternalServerError, "ServerError", "An unexpected error occurred while processing your request.")
  };

  context.Response.StatusCode = statusCode;
  context.Response.ContentType = "application/json";
  ```
- **Interview-Style Explanation:**
  "Custom exception-handling middleware must explicitly set `context.Response.StatusCode` *before* writing to the response body. Once `WriteAsJsonAsync` starts writing bytes, headers are flushed and modifying `StatusCode` later either throws `InvalidOperationException` (`Headers are read-only, response has already started`) or has no effect. Also remember to check `context.Response.HasStarted` before attempting to write a fallback error response (which this middleware already guards against), and in modern `.NET 8` you can also implement `IExceptionHandler` with `ProblemDetails` (RFC 7807/9457) for standardized error responses."

---

## ORD-103 — Low-stock inventory endpoint fails at runtime

- **Category:** Dependency Injection — Captive Dependency / Root Scoped Service Resolution
- **Location:** `OrderHub/Program.cs` (`AddSingleton<IInventoryAlertService, InventoryAlertService>()`) & `OrderHub/Services/InventoryAlertService.cs`
- **Root Cause:**
  `InventoryAlertService` is registered as a **Singleton**, while `OrderHubDbContext` is registered as **Scoped** (EF Core's default lifetime via `AddDbContext`).
  In `InventoryAlertService`, the author injected `IServiceProvider` and called `_serviceProvider.GetRequiredService<OrderHubDbContext>()` directly on the root container. In Development mode (`ValidateScopes = true`), ASP.NET Core throws an `InvalidOperationException` at runtime:
  `Cannot resolve scoped service 'OrderHub.Data.OrderHubDbContext' from root provider.`
  (And even if scope validation were disabled in Production, resolving a `DbContext` from the root provider creates a *captive dependency* — a single `DbContext` instance shared for the entire lifetime of the application, which is not thread-safe and caches stale tracked entities forever.)
- **The Fix:**
  Either change `InventoryAlertService` to **Scoped** (preferred if it has no shared singleton state):
  ```csharp
  builder.Services.AddScoped<IInventoryAlertService, InventoryAlertService>();
  ```
  and inject `OrderHubDbContext` directly into its constructor — **OR**, if the service genuinely must remain a `Singleton` (e.g., called from a `BackgroundService`), inject `IServiceScopeFactory` and create a short-lived scope per operation:
  ```csharp
  using var scope = _scopeFactory.CreateScope();
  var dbContext = scope.ServiceProvider.GetRequiredService<OrderHubDbContext>();
  ```
- **Interview-Style Explanation:**
  "A captive dependency occurs when a longer-lived service (Singleton) holds onto a shorter-lived service (Scoped, such as EF Core's `DbContext`). ASP.NET Core's default DI container enables `ValidateScopes` in the `Development` environment, which catches direct constructor injection of a Scoped service into a Singleton at app startup. However, developers sometimes bypass constructor validation by injecting `IServiceProvider` into a Singleton — which defers the failure until runtime (`Cannot resolve scoped service from root provider`) or, if `ValidateScopes` is off in Production, silently leaks a single `DbContext` across concurrent threads. The fix is either registering the consumer as `Scoped` and injecting `DbContext` directly, or injecting `IServiceScopeFactory` to create an explicit `using var scope = _scopeFactory.CreateScope()` per unit of work."

---

## ORD-104 — Customer orders receive discounts from previous unrelated orders

- **Category:** Dependency Injection — Wrong Service Lifetime (Shared Mutable State)
- **Location:** `OrderHub/Program.cs` (`AddSingleton<IOrderPricingService, OrderPricingService>()`) & `OrderHub/Services/OrderPricingService.cs`
- **Root Cause:**
  `OrderPricingService` holds per-request mutable state in private fields (`_discountRate` and `_discountReason`) populated during `ApplyPromotion(...)` and read in `CalculateTotals(...)`. Because `OrderPricingService` was registered as **Singleton** instead of **Scoped**, a single instance is shared across all HTTP requests and all users. When Request 1 sets `_discountRate = 0.10m`, Request 2 (with no promo code and `< 5` items) does not overwrite `_discountRate` and inherits Request 1's discount. Under concurrency, simultaneous requests also race on those fields.
- **The Fix:**
  1. Register `IOrderPricingService` as **Scoped** in `OrderHub/Program.cs`:
     ```csharp
     builder.Services.AddScoped<IOrderPricingService, OrderPricingService>();
     ```
  2. *(Defense-in-depth)* Even better, make `OrderPricingService` stateless by having `ApplyPromotion` / `CalculateTotals` take/return values instead of storing mutable fields on the service instance, or explicitly reset state in `ApplyPromotion`.
- **Interview-Style Explanation:**
  "Choosing between `Transient`, `Scoped`, and `Singleton` comes down to state and concurrency:
  - `Singleton`: One instance for the app lifetime. Must be thread-safe and never hold request-specific mutable state.
  - `Scoped`: One instance per HTTP request (scope). Ideal for `DbContext` and per-request coordinators/unit-of-work state.
  - `Transient`: New instance every time it's requested from DI.
  When a stateful service designed for per-request use is accidentally registered as `Singleton`, you get cross-request data leakage (one customer seeing another customer's discount or PII) and thread-safety race conditions. Switching to `AddScoped` isolates the instance to a single HTTP request, and refactoring the service to be pure/stateless prevents the bug even if someone later changes its lifetime."

---

## ORD-105 — Order totals always calculate $0.00 tax and $0.00 shipping

- **Category:** Configuration & Options Pattern (`IOptions<T>`)
- **Location:** `OrderHub/Program.cs` (`builder.Services.Configure<OrderSettings>(builder.Configuration);`)
- **Root Cause:**
  `appsettings.json` nests the pricing values under the `"OrderSettings"` JSON object, but `Program.cs` binds `OrderSettings` to the root `builder.Configuration` instead of `builder.Configuration.GetSection("OrderSettings")`. Because the root configuration object does not have top-level `TaxRate`, `ShippingFee`, or `FreeShippingThreshold` keys, the binder leaves all three properties at their C# default (`0m`).
- **The Fix:**
  Bind to the `"OrderSettings"` configuration section in `OrderHub/Program.cs`:
  ```csharp
  builder.Services.Configure<OrderSettings>(builder.Configuration.GetSection("OrderSettings"));
  ```
- **Interview-Style Explanation:**
  "In ASP.NET Core's Options pattern, `services.Configure<T>(IConfiguration)` binds properties of `T` by matching keys directly at the level of the passed `IConfiguration` node. Passing root `builder.Configuration` instead of `.GetSection("OrderSettings")` doesn't throw an error — the binder simply skips unmatched properties and leaves them at default values (`0`, `false`, `null`). In production systems, you can catch misbound configuration at startup by adding `[Range]`/`[Required]` attributes and calling `AddOptions<OrderSettings>().BindConfiguration("OrderSettings").ValidateDataAnnotations().ValidateOnStart()`."

---

## Feature Implementation Notes (Reference)

### ORD-106 — `/health` endpoint
- Register health checks with `builder.Services.AddHealthChecks()` (optionally adding a custom `IHealthCheck` or EF Core check calling `dbContext.Database.CanConnectAsync()`).
- Map `app.MapHealthChecks("/health").AllowAnonymous();` (or handle `/health` bypass in `ApiKeyMiddleware` via `IAllowAnonymous` metadata once `ApiKeyMiddleware` is placed after `UseRouting()`).
- Ensure `ApiKeyMiddleware` lets `/health` pass without `X-Api-Key` and returns `503` if unhealthy.

### ORD-107 — Request-logging middleware
- Create `RequestLoggingMiddleware` that reads/generates `X-Correlation-Id`, adds it via `context.Response.OnStarting(...)` (so it is present even if downstream middleware short-circuits with `401` or throws), starts a `Stopwatch`, invokes `await _next(context)`, and logs `{Method} {Path} responded {StatusCode} in {ElapsedMs}ms (CorrelationId: {CorrelationId})`.
- Register it **first** (or right around `GlobalExceptionMiddleware`, before `UseRouting()` / `ApiKeyMiddleware`) so it captures `401`s from `ApiKeyMiddleware` and `500`/`404`/`400`s from `GlobalExceptionMiddleware`.
