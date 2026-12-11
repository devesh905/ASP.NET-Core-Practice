# OrderHub — Sprint Backlog (Day 1)

Welcome to the OrderHub backend team. Several production-readiness issues were flagged during QA testing ahead of our release, along with two observability/ops tasks. Please investigate, fix, and verify each ticket below.

---

## Bug Reports

### ORD-101 — Public catalog endpoints reject unauthenticated requests
- **Type:** Bug | **Priority:** High
- **Reported By:** Storefront Frontend Team
- **Symptom:**
  Calling `GET /api/products`, `GET /api/products/{id}`, `GET /api/categories`, or `GET /api/categories/{id}` without an `X-Api-Key` header fails with `401 Unauthorized`. Catalog read endpoints are supposed to be publicly accessible without an API key, while write operations and customer/order endpoints must still require authentication.
- **Acceptance Criteria:**
  - `GET /api/products` and `GET /api/products/{id}` return `200 OK` without `X-Api-Key`.
  - `GET /api/categories` and `GET /api/categories/{id}` return `200 OK` without `X-Api-Key`.
  - Protected endpoints (such as `POST /api/products`, `GET /api/customers`, `POST /api/orders`, `GET /api/products/low-stock`) still return `401 Unauthorized` when `X-Api-Key` is missing or invalid.

---

### ORD-102 — Failed API requests return HTTP 200 OK instead of error status codes
- **Type:** Bug | **Priority:** Critical
- **Reported By:** QA Automation
- **Symptom:**
  When an operation fails due to missing resources or business rule violations (for example, `GET /api/orders/9999`, placing an order with insufficient stock, or triggering an unhandled server error), the API responds with HTTP status `200 OK` along with an error JSON payload. Client applications checking HTTP status codes treat these failed operations as successful.
- **Acceptance Criteria:**
  - Missing resource errors (`NotFoundException`) return `404 Not Found`.
  - Stock and business validation errors (`InsufficientStockException`, `BusinessValidationException`) return `400 Bad Request`.
  - Unexpected unhandled exceptions return `500 Internal Server Error`.
  - Error JSON payloads continue to include `error`, `message`, and `traceId`.

---

### ORD-103 — Low-stock inventory endpoint fails at runtime
- **Type:** Bug | **Priority:** High
- **Reported By:** Warehouse Operations
- **Symptom:**
  Sending an authenticated request to `GET /api/products/low-stock` fails to return the low-stock product list. Server logs record an unhandled runtime exception, and the caller receives an error response instead of the expected inventory report.
- **Acceptance Criteria:**
  - `GET /api/products/low-stock` (with valid `X-Api-Key`) returns `200 OK` with active products whose stock quantity is at or below the threshold (default `5`, or the supplied `?threshold=` query value).
  - No runtime exceptions are thrown or logged during the request.

---

### ORD-104 — Customer orders receive discounts from previous unrelated orders
- **Type:** Bug | **Priority:** Critical
- **Reported By:** Customer Support
- **Symptom:**
  After one customer places an order using a promo code (e.g., `SAVE10` or `VIP20`) or a bulk quantity (`>= 5` units), subsequent orders placed by completely different customers with no promo code and fewer than 5 units still receive the earlier order's discount amount and discount note.
- **Acceptance Criteria:**
  - Order A placed with `promoCode: "SAVE10"` receives a 10% discount.
  - Order B placed immediately afterward by another customer with `promoCode: null` and total quantity `< 5` receives `discountAmount: 0` and no leaked discount note.
  - Concurrent order requests do not interfere with each other's discount calculations.

---

### ORD-105 — Order totals always calculate $0.00 tax and $0.00 shipping
- **Type:** Bug | **Priority:** High
- **Reported By:** Finance / Billing QA
- **Symptom:**
  Every newly placed order via `POST /api/orders` records `taxAmount: 0` and `shippingFee: 0`, regardless of the order subtotal. The values configured under `OrderSettings` in `appsettings.json` (`TaxRate: 0.08`, `ShippingFee: 9.99`, `FreeShippingThreshold: 100.00`) are not being reflected in order calculations.
- **Acceptance Criteria:**
  - An order with a discounted subtotal under `$100.00` includes 8% tax (rounded to 2 decimals) and a `$9.99` shipping fee.
  - An order with a discounted subtotal of `$100.00` or more includes 8% tax and `$0.00` shipping fee.
  - Updating `OrderSettings` values in `appsettings.json` changes the calculated amounts accordingly.

---

## Feature Requests

### ORD-106 — Add `/health` endpoint for service & database monitoring
- **Type:** Feature | **Priority:** Medium
- **Requested By:** DevOps / Platform Team
- **Description:**
  Our container orchestrator and uptime monitor need a lightweight health check endpoint to verify that the API process is up and can reach the SQL Server database.
- **Acceptance Criteria:**
  - `GET /health` is publicly accessible **without** requiring `X-Api-Key`.
  - Verifies database connectivity against `OrderHubDbContext`.
  - Returns `200 OK` (with healthy status payload) when the database is reachable, and `503 Service Unavailable` when the database cannot be reached.

---

### ORD-107 — Add request-logging middleware with correlation ID
- **Type:** Feature | **Priority:** Medium
- **Requested By:** Observability Team
- **Description:**
  Add custom middleware to log incoming HTTP requests and track requests across logs using a correlation ID.
- **Acceptance Criteria:**
  - Reads `X-Correlation-Id` from incoming request headers if present, or generates a new GUID if absent.
  - Echoes `X-Correlation-Id` in the HTTP response headers (including on error/401 responses).
  - Logs HTTP method, request path, final HTTP status code, elapsed time in milliseconds, and correlation ID via `ILogger`.
  - Placed in the request pipeline so it accurately measures total execution time and captures the final status code produced by downstream middleware and controllers.
