# AI Usage Appendix

## 1. Tools Used
* **Gemini:** Architecture design, Scrum sprint roadmap generation, repository/CI setup guidance, and User Story refinement.
* *(Add additional tools as used: e.g., GitHub Copilot, Claude Code, Codex, Cursor)*

## 2. Purpose of Usage
* Project planning & 15-day Scrum roadmap structuring
* Three-tier architecture & database schema design
* Repository governance & CI/CD pipeline scaffolding
* *(Update across sprints: code scaffolding, unit/integration test generation, debugging, documentation)*

## 3. Representative Prompts (5-10 Total Across Project)

### Prompt 1 - Sprint Roadmap & System Architecture
* **Prompt Summary:** Provided course guidelines (`seng_instructions_2026_27_AI_Scrum_revised.pdf`) and project topic (hotel chain room reservations with C#, .NET ORM, ReactJS, SQL) and requested a 6-sprint execution plan without generating application code prematurely.
* **Accepted / Modified / Rejected:**
  * *Accepted:* Three-tier architecture (`Api`, `Application`, `Domain`, `Infrastructure`), 5 core entities (`User`, `Hotel`, `RoomType`, `Room`, `Reservation`), 5 business rules, and 15-day sprint cadence.
  * *Modified:* Adapted database engine from PostgreSQL/SQL Server recommendation to **MariaDB** to match existing teammate environment setup.
* **Verification:** Cross-checked every proposed sprint artifact and architectural layer against Sections 2, 5, 7, 8, 10, 11, and 12 of the course specification PDF.

## 4. Verification Process
* All AI-generated configuration files (`docker-compose.yml`, `ci.yml`, `.gitignore`) were inspected line-by-line before committing.
* Automated tests (xUnit + Testcontainers + Playwright) and peer Pull Request reviews serve as mandatory gates before merging any AI-assisted code into `main`.

## 5. Problems, Hallucinations & Inconsistencies Caught
* *(Log specific issues caught during development.)*

## 6. Team Reflection
* *(Complete in Sprint 6.)*
