# Appendix: AI Tool Usage & Verification Log

## Tools Used
* **Gemini (LLM Assistant):** Used for sprint roadmap structuring, .NET 10 / EF Core boilerplate scaffolding, xUnit + Testcontainers test templates, and troubleshooting environment configuration issues.

---

## Representative Prompts & Verification Log

### Prompt 1 — Solution Architecture & 6-Sprint Plan (Sprint 1)
* **Prompt Summary:** *"Design a 6-sprint backend implementation plan in C# / .NET with MariaDB using layered architecture, automated tests, and Scrum report deliverables."*
* **AI Output:** Proposed a 4-project solution (`Domain`, `Application`, `Infrastructure`, `Api`), 5 core entities, 5 domain business rules, and 15-day sprint milestones.
* **Accepted / Modified / Rejected:** Accepted the 4-layer dependency structure and sprint breakdown; adjusted the MariaDB host port mapping from `3306` to `3307` after encountering a local port binding conflict on Windows.
* **Verification:** Verified project references and compilation via `dotnet build` and confirmed MariaDB connectivity on port `3307`.

### Prompt 2 — EF Core MariaDB Setup & JWT Authentication Scaffolding (Sprint 1)
* **Prompt Summary:** *"Generate the EF Core AppDbContext, MariaDB migrations, BCrypt/JWT authentication service, and Testcontainers integration tests for US-01 and US-02."*
* **AI Output:** Generated `AppDbContext`, `DbSeeder`, `AuthService`, `AuthController`, `AuthServiceTests`, and `CustomWebApplicationFactory` using `Testcontainers.MariaDb`.
* **Bugs / Issues Caught & Fixed:** The generated `Program.cs` used `Microsoft.OpenApi.Models`, which failed to compile (`CS0234`) because the `.NET 10` webapi template pre-installed `Microsoft.AspNetCore.OpenApi` (v2). Removed `Microsoft.AspNetCore.OpenApi` so `Swashbuckle.AspNetCore` resolved cleanly.
* **Verification:** Executed `dotnet ef database update` against MariaDB 11 and ran `dotnet test` (all 4 unit tests and 1 Testcontainers integration test passed, confirmed in GitHub Actions CI).

---

## Team Reflection (Updated Incrementally)
* **Where AI accelerated development:** Rapidly generating repetitive DTOs, Fluent API entity configurations, and xUnit/Testcontainers test fixtures saved significant setup time in Sprint 1.
* **Where human review was essential:** Environment-specific issues (Docker port collisions, `.NET 10` NuGet transitive conflicts, and enforcing branch protection/PR review workflows) required manual diagnosis and verification against compiler and CI logs.
