# Scrum Process Report — Hotel Chain Reservation System

## 1. Product Backlog (Initial Prioritized Epics & User Stories)

| ID | User Story | Priority | Acceptance Criteria | Target Sprint |
| :--- | :--- | :--- | :--- | :--- |
| **US-01** | As a visitor, I can register a customer account so that I can book rooms. | High | Validates fields, hashes password with BCrypt, prevents duplicate email/username (`409`), returns JWT (`201`). | Sprint 1 |
| **US-02** | As a registered user, I can log in and view my profile so that my role and session are verified. | High | Verifies credentials, returns JWT with `NameIdentifier` and `Role` claims (`200`), rejects invalid login (`401`). | Sprint 1 |
| **US-03** | As a visitor, I can browse hotels and filter by city and star rating. | High | Returns active non-deleted hotels (`200`); supports `city` and `minStars` query filters. | Sprint 2 |
| **US-04** | As an Admin, I can create, update, and soft-delete hotels, room types, and rooms. | High | Enforces `[Authorize(Roles = "Admin")]` (`403` for customers); blocks deletion (`409`) if active reservations exist. | Sprint 2 |
| **US-05** | As a customer, I can search available rooms by city, dates, and guest count. | High | Excludes rooms with overlapping active reservations and rooms below requested `MaxGuests`. | Sprint 3 |
| **US-06** | As a customer, I can create a room reservation with server-calculated pricing. | High | Prevents double-booking (`409`), validates dates (`CheckOut > CheckIn`), applies 10% discount for 5+ nights. | Sprint 3 |
| **US-07** | As a customer, I can view my reservation history and cancel eligible bookings. | Medium | Enforces ownership (`403` if another user's booking) and 48-hour cutoff before check-in. | Sprint 4 |
| **US-08** | As an Admin, I can advance reservation statuses and override cancellations. | Medium | Enforces valid state transitions (`Pending -> Confirmed -> CheckedIn -> Completed / Cancelled`). | Sprint 4 |
| **US-09** | As an Admin, I can search and paginate all reservations across the hotel chain. | Medium | Filters by `hotelId`, `status`, and date range with pagination metadata. | Sprint 5 |
| **US-10** | As a customer, I can update guest count on a `Pending` reservation. | Low | Allowed only while `Status == Pending` and `GuestCount <= RoomType.MaxGuests`. | Sprint 5 |

---

## 2. Sprint 1 (Nov 16 – Nov 30, 2026)

### Sprint 1 Goal
Establish the 3-tier .NET 10 backend and frontend repository structure, MariaDB 11 Docker environment, EF Core schema migrations, GitHub Actions CI pipeline, and JWT authentication (`US-01`, `US-02`).

### Sprint 1 Backlog & Board Evidence
* **Completed Items:**
  * Repository setup, branch protection rules, and GitHub Actions CI (`Backend Build & Test` + `Frontend Build`)
  * 4-project layered .NET solution (`Domain`, `Application`, `Infrastructure`, `Api`) + xUnit test projects
  * MariaDB 11 Docker Compose setup, EF Core `InitialCreate` migration, and `DbSeeder`
  * **US-01:** `POST /api/auth/register` with BCrypt hashing and duplicate detection
  * **US-02:** `POST /api/auth/login` and `GET /api/auth/me` with JWT Bearer authentication
  * Automated Unit Tests (`AuthServiceTests`) and Testcontainers MariaDB Integration Tests (`AuthEndpointsTests`)
* **Board Screenshot:** *(Save your Scrum board screenshot as `docs/images/sprint1-board.png` and verify the link below)*
  _Screenshot to be added once PR #1 is approved and merged._

### Sprint 1 Review
* Demonstrated Swagger UI endpoints (`/api/health`, `/api/auth/register`, `/api/auth/login`, `/api/auth/me`) running against MariaDB 11.
* Verified all 5 automated tests (`4` unit tests + `1` Testcontainers integration test) pass locally and in GitHub Actions CI (`PR #1`).

### Sprint 1 Retrospective
* **What went well:** Clean separation between `Application` business logic and `Infrastructure` EF Core persistence allowed fast unit testing with Moq alongside real MariaDB integration testing via Testcontainers.
* **What slowed us down:** Host port `3306` conflict on Windows required remapping Docker MariaDB to port `3307`, and the default `.NET 10` `Microsoft.AspNetCore.OpenApi` template package conflicted with `Swashbuckle.AspNetCore`.
* **Action for Sprint 2:** Enforce PR review turnaround within 24 hours and standardize local environment ports (`3307` for MariaDB, `5173` for frontend) in `README.md`.
