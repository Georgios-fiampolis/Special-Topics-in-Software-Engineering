# Architecture & Relational Data Model

## 1. Layered Backend Architecture & Dependency Injection

The backend follows a strict 4-project layered architecture inside `backend/HotelChain.sln`:

1. **`HotelChain.Domain` (Core Layer):** Contains domain entities (`User`, `Hotel`, `RoomType`, `Room`, `Reservation`), enums (`UserRole`, `ReservationStatus`), and custom domain exceptions (`NotFoundException`, `ConflictException`, `ForbiddenException`, `UnauthorizedException`, `BusinessRuleException`). Has zero external dependencies.
2. **`HotelChain.Application` (Business Logic Layer):** Defines DTOs, repository/security interfaces (`IUserRepository`, `IPasswordHasher`, `IJwtTokenGenerator`), and application services (`AuthService`). Depends only on `Domain`.
3. **`HotelChain.Infrastructure` (Data & Security Layer):** Implements `AppDbContext` (EF Core + Pomelo MariaDB), `DbSeeder`, repository implementations (`UserRepository`), `BcryptPasswordHasher`, and `JwtTokenGenerator`.
4. **`HotelChain.Api` (Presentation Layer):** Exposes REST controllers (`AuthController`, `HealthController`), configures JWT Bearer authentication, Swagger/OpenAPI, CORS, and `ExceptionHandlingMiddleware` (mapping domain exceptions to RFC 7807 `ProblemDetails` HTTP status codes).

### Why Dependency Injection Is Used
Services in `HotelChain.Application` depend on abstractions (`IUserRepository`, `IPasswordHasher`, `IJwtTokenGenerator`) registered via `AddApplicationServices()` and `AddInfrastructureServices()`. This decouples business rules from EF Core and MariaDB so unit tests can mock repositories in memory while integration tests run against a real MariaDB container.

---

## 2. Relational Data Model (MariaDB 11)

### Entity-Relationship Overview
* **`Users` (1) $\rightarrow$ (N) `Reservations`:** A customer can place multiple reservations (`DeleteBehavior.Restrict`).
* **`Hotels` (1) $\rightarrow$ (N) `Rooms`:** A hotel owns multiple rooms (`DeleteBehavior.Restrict`).
* **`RoomTypes` (1) $\rightarrow$ (N) `Rooms`:** A room category defines `MaxGuests` and `BasePricePerNight` (`DeleteBehavior.Restrict`).
* **`Rooms` (1) $\rightarrow$ (N) `Reservations`:** A room can be booked across non-overlapping date ranges (`DeleteBehavior.Restrict`).

### Key Schema Constraints & Indexes
* **`Users`:** Unique indexes on `Email` (`varchar(150)`) and `Username` (`varchar(50)`). `Role` stored as string (`Customer`, `Admin`).
* **`Hotels`:** Global EF Core query filter (`!IsDeleted`) hides soft-deleted hotels while preserving historical foreign-key integrity.
* **`Rooms`:** Composite unique index on `(HotelId, RoomNumber)` prevents duplicate room numbers within the same hotel; global query filter (`!IsDeleted`) supports soft deletion.
* **`Reservations`:** `TotalPrice` stored as `decimal(10,2)`; `CheckInDate` and `CheckOutDate` stored as SQL `date`; `Status` stored as string (`Pending`, `Confirmed`, `CheckedIn`, `Completed`, `Cancelled`).

### Migration History
| Migration ID | Sprint | Description |
| :--- | :--- | :--- |
| `20261213230416_InitialCreate` | Sprint 1 | Creates `Users`, `Hotels`, `RoomTypes`, `Rooms`, and `Reservations` tables with FK constraints and unique indexes. |
