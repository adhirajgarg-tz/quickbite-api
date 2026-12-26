# QuickBite API

Backend API for a food ordering platform: restaurants and menus, customers, and orders.

Built with .NET 10, ASP.NET Core, Entity Framework Core and PostgreSQL.

## Run it from a fresh clone

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and Docker (running).

```bash
docker compose up -d --wait              # PostgreSQL on localhost:5433
dotnet run --project src/QuickBite.Api   # http://localhost:5080
```

On startup the API applies its migrations and, if the database is empty, adds sample data:
three restaurants (one closed), six dishes and two customers.

On the very first start, EF Core logs one `fail:` line for `__EFMigrationsHistory`. This is expected: it looks for
the history table before creating it.

To start again with an empty database: `docker compose down -v`.

## Try it

[`QuickBite.http`](QuickBite.http) exercises every user story, including the failure cases. Open it with
the VS Code **REST Client** extension and send the requests from top to bottom.

While it runs in development, interactive API docs are at <http://localhost:5080/scalar>.

## Run the tests

```bash
dotnet test
```

- **Unit tests** cover order pricing, the delivery fee examples, price snapshots and the status lifecycle.
- **Integration tests** call the real API against a temporary PostgreSQL container, so Docker must be
  running. They include an upgrade test that loads data into a Sprint 1 database and migrates it to Sprint 2.

## Endpoints

| Method and path | Story |
|---|---|
| `POST /api/restaurants` | US-01 |
| `GET /api/restaurants` | US-02 |
| `GET /api/restaurants/{id}` | US-03 |
| `PUT /api/restaurants/{id}/status` | US-04 |
| `POST /api/restaurants/{id}/dishes` | US-05, US-15 |
| `PUT /api/restaurants/{id}/dishes/{dishId}` | US-06, US-15 |
| `PUT /api/restaurants/{id}/dishes/{dishId}/availability` | US-07 |
| `GET /api/restaurants/{id}/dishes` | US-08, US-15 |
| `POST /api/customers` | US-09 |
| `POST /api/orders` | US-10 |
| `GET /api/orders/{id}` | US-11, US-16 |
| `GET /api/customers/{id}/orders` | US-12 |
| `PUT /api/orders/{id}/status` | US-13 |
| `POST /api/orders/{id}/cancel` | US-14, US-16 |

## Design

The solution is split into four layers. Dependencies point inwards only:

```
QuickBite.Api             controllers, global exception handler, startup
    |
QuickBite.Infrastructure  DbContext, migrations, sample data (PostgreSQL)
    |
QuickBite.Application     use cases (services), request and response types, paging
    |
QuickBite.Domain          entities, business rules, domain exceptions
```

`Api` references `Application` directly as well. `Infrastructure` is referenced by `Api` only to register it
at startup.

Inside each layer the code is grouped by feature (`Restaurants/`, `Dishes/`, `Customers/`, `Orders/`).

**Why this split:**

- **Domain** references no other project or package, so the rules (closed restaurant, unavailable dish,
  pricing, status changes) are unit tested without a database or web server.
- **Application** holds one service per feature. It reaches the database through the `IAppDbContext`
  interface. It does use Entity Framework Core's `DbSet` and LINQ: a deliberate shortcut that avoids a
  repository class for every entity.
- **Infrastructure** is the only layer that knows about PostgreSQL. It also turns database errors (a
  duplicate value, a simultaneous change) into a domain `ConflictException`.
- **Api** only handles HTTP.

### Decisions worth knowing

- **Orders are financial records.** Each order line copies the dish name and price, and the order stores
  its subtotal, fee and total. Later menu changes do not affect it.
- **History is permanent.** There are no delete endpoints, and foreign keys use `Restrict`, so a restaurant,
  customer or dish with orders cannot be removed from the database.
- **Delivery fee** comes from the `DeliveryFee` section of `appsettings.json` and is validated at startup.
- **Duplicate email:** emails are stored in lower case with a unique index, so two sign-ups arriving
  together cannot both succeed.
- **Simultaneous status changes:** PostgreSQL's `xmin` is a concurrency token, so the second change gets 409.
- **Order details are one query**, checked by a test.
- **Sprint 2** was added with new migrations only. Existing dishes become not vegetarian, and orders already
  cancelled keep an empty reason and time.
- Page size is 20 by default and at most 100.

### Error outcomes

| Status | Meaning |
|---|---|
| 400 | The request itself is wrong: missing or invalid fields, unsupported sort, bad quantities, repeated dish |
| 404 | The restaurant, dish, customer or order does not exist |
| 409 | Duplicate email, or a status change the order's current status does not allow |
| 422 | A valid request blocked by a business rule: closed restaurant, or a dish unavailable or from elsewhere |

**400 or 422:** 400 can be decided from the request alone, so it is checked before the database is read.
422 can only be decided after loading the restaurant and dishes. 404, 409 and 422 are produced by one
`IExceptionHandler`; 400 comes from ASP.NET Core model validation. Controllers contain no `try`/`catch`.
