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

The solution follows **Clean Architecture** with **Domain-Driven Design**. Dependencies point inwards only:

| Project | Holds | Depends on |
|---|---|---|
| `QuickBite.Domain` | Aggregates, value objects, business rules, domain exceptions | nothing |
| `QuickBite.Application` | One handler per use case, validators, request and response types, interfaces | Domain |
| `QuickBite.Infrastructure` | EF Core, PostgreSQL, repositories, read queries, migrations, sample data | Application |
| `QuickBite.Api` | Controllers, validation filter, global exception handler, startup | Application, Infrastructure (to register it) |

Inside each project the code is grouped by feature. A unit test fails if code in `Domain` or `Application` starts
using a database or web library.

**Why this split:** the business rules can be tested without a database or web server, and the database or
web layer can change without touching them.

### Domain model

| Aggregate | Behaviour | Rules it protects |
|---|---|---|
| `Restaurant` | `Onboard`, `Open`, `Close` | starts closed; name length |
| `Dish` | `Create`, `Update`, `PutOnSale`, `TakeOffSale` | price range and precision; refers to its restaurant by id |
| `Customer` | `Register` | `Email` and `PhoneNumber` value objects |
| `Order` (with `OrderItem`) | `Place`, `AdvanceTo`, `Cancel` | contents, pricing, price snapshot, status lifecycle |

State changes only through these methods: there are no public setters. Each limit is a constant on the
class that owns it, and the validators and database setup read that constant.

### Writes and reads

- **Writes** load an aggregate through a repository, call one of its methods and save through `IUnitOfWork`.
- **Reads** skip the aggregates: query classes project straight to response types.

Handlers are plain classes injected into controller actions, without a mediator library.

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
`IExceptionHandler`; 400 comes from FluentValidation (run by a filter) and ASP.NET Core model binding. Controllers contain no `try`/`catch`.

## Development history

I first built every story with tests in a single API project, to get the behaviour right. I then refactored to
Clean Architecture and Domain-Driven Design, as covered in the training sessions. The API and database schema
stayed the same, and the tests were used to confirm the behaviour.
