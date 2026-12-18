# Test Plan: SnookerTournamentAPI

| | |
|---|---|
| **Version tested** | `main`, commit `30af4e0` |
| **Date** | 2026-12-18 |
| **Requirements** | KRAV-01–KRAV-07 (requirement specification in the assignment) |
| **Related documents** | `acceptansbedomning.md` (acceptance assessment, Swedish), `felrapport-FR-01.md` (bug report, Swedish) |

## 1. Purpose and scope

**Purpose.** The purpose of this test plan is to describe **what** is tested in the Snooker Tournament API, **how** it is tested and **when** the system can be considered approved. The testing verifies that the API meets the requirements KRAV-01–KRAV-07. Business rules that were missing were developed with Test-Driven Development (TDD).

**In scope:**

| Functionality | Requirements | How it was handled |
|---|---|---|
| Existing functionality | KRAV-02, KRAV-03, KRAV-06 | Tested as existing code (regression tests) |
| Functionality developed with TDD | KRAV-01 (unique email), KRAV-04 (no duplicate registration), KRAV-05 (max 16 players), KRAV-07 (draw rules) | Test first, then code (RED → GREEN → REFACTOR) |

**Out of scope:**
- KRAV-VG01 (notification on registration) is not covered in this version.
- Performance, load and security testing.
- `GET /api/Tournaments` and `GET /api/Tournaments/{id}` have no requirement of their own. They were only explored manually.
- Creating tournaments. The API has no `POST /api/Tournaments`, so tournaments are created directly in the database.

## 2. Test objects

| Endpoint | Requirement |
|---|---|
| `POST /api/Players` | KRAV-01 |
| `GET /api/Players`, `GET /api/Players/{id}` | KRAV-02 |
| `POST /api/Tournaments/{id}/registrations` | KRAV-03, KRAV-04, KRAV-05 |
| `GET /api/Tournaments/{id}/players` | KRAV-06 |
| `POST /api/Tournaments/{id}/draw` | KRAV-07 |

Behind the endpoints: `PlayersController` and `TournamentsController`, `PlayerService` and `TournamentService` (business rules), and `PlayerRepository` and `TournamentRepository` (database access with Entity Framework Core).

## 3. Test levels

| Level | Tools | What it verifies | Number |
|---|---|---|---|
| **Unit** | xUnit, Moq | The business rules in the services, isolated from the database. The repositories are replaced by mocks through their interfaces. | 25 test cases |
| **Integration** | xUnit, `WebApplicationFactory`, test database | What unit tests cannot see: routing, model binding, the controllers' status codes, dependency injection and the real database queries. | 9 test cases |
| **Manual exploratory** | Swagger, SQL Server Management Studio | Each requirement tried by hand, with database checks in SQL. Found bug FR-01 and the observations in the acceptance assessment. | – |
| **Acceptance** | `acceptansbedomning.md` | Each requirement assessed as approved or not approved, based on the test results. | 7 requirements |

**TDD approach.**
- **Test-first** for missing rules: a failing test is committed (RED), then the code that makes it pass (GREEN), then any clean-up (REFACTOR). Each step has its own commit, so the order can be seen in the Git history.
- **Regression tests** for existing code: each one was verified by adding a deliberate bug and seeing the test fail (manual mutation testing). This shows that the tests can catch errors.

## 4. Test environment

| Component | Version or setting |
|---|---|
| Runtime | .NET 8, ASP.NET Core Web API |
| Database access | Entity Framework Core 8.0.33 |
| Database | SQL Server 2025 Developer Edition on `localhost` (Windows authentication) |
| Test database | `SnookerMatchDb_Test`, separate from the development database `SnookerMatchDb`. Created automatically by the migrations on the first test run. |
| Test frameworks | xUnit 2.5.3, Moq 4.20.72, Microsoft.AspNetCore.Mvc.Testing 8.0.33 |
| Tools | Visual Studio, Swagger (Swashbuckle 6.6.2), SQL Server Management Studio |
| Operating system | Windows 11 |

**Run all tests:** `dotnet test` in the solution folder. SQL Server must be running.

**Why SQL Server and not SQLite?** The existing migration is written for SQL Server. With SQL Server, the migration runs unchanged, and the tests use the same database engine as the application. This matters for example for text comparison: SQL Server does not distinguish between upper and lower case by default.

## 5. Test cases

All test cases are listed in **Appendix A** (TC-01–TC-34). Each test in the code has a header with the same information and a `[Trait("Requirement", "KRAV-0X")]`, so the tests can be grouped by requirement in Test Explorer. Test names follow the pattern `Method_Scenario_ExpectedResult`, and each test is written with Arrange, Act and Assert.

### 5.1 Test design techniques

The test cases were chosen with **equivalence partitioning** (groups of input that the system treats the same way, with one value per group) and **boundary value analysis** (values right at the edges of a group, where off-by-one errors usually hide).

| Requirement | Equivalence classes | Boundary values | Test cases |
|---|---|---|---|
| KRAV-01 | New email · Existing email · Existing email with different upper or lower case | – | TC-01–TC-06 |
| KRAV-02 | Existing id · Non-existing id · List with players · Empty list | 0 players (empty list) | TC-07–TC-11 |
| KRAV-03 | Registered player and existing tournament · Unknown player · Unknown tournament | – | TC-12–TC-17 |
| KRAV-04 | Not registered · Already registered for this tournament · Registered for another tournament | – | TC-18–TC-21 |
| KRAV-05 | Places left (0–15 registered) · Full (16 registered) | 16th player accepted, 17th rejected | TC-22–TC-25 |
| KRAV-06 | Tournament with players · Tournament without players | 0 players | TC-26–TC-28 |
| KRAV-07 | Too few (0–7) · Enough but odd (9, 11, …) · Enough and even (8, 10, …) | 7 rejected, 8 accepted | TC-29–TC-34 |

For KRAV-07, the classes are tested with `[Theory]` and the values 6, 7, 9 and 11. The draw is random, so the tests check properties (number of matches, every player exactly once) instead of the order.

### 5.2 Overview per requirement

| Requirement | Unit tests | Integration tests | Test cases |
|---|---|---|---|
| KRAV-01 | 4 | 2 | TC-01–TC-06 |
| KRAV-02 | 4 | 1 | TC-07–TC-11 |
| KRAV-03 | 5 | 1 | TC-12–TC-17 |
| KRAV-04 | 3 | 1 | TC-18–TC-21 |
| KRAV-05 | 3 | 1 | TC-22–TC-25 |
| KRAV-06 | 2 | 1 | TC-26–TC-28 |
| KRAV-07 | 4 | 2 | TC-29–TC-34 |
| **Total** | **25** | **9** | **34 test cases, 40 test runs** |

There are 40 test runs because the two `[Theory]` tests (TC-29 and TC-32) run four times each.

### 5.3 Example: API test linked to a requirement

**Test:** TC-28, `GetPlayers_PlayersRegistered_ReturnsOnlyPlayersInTournament` (integration test).

**Requirement:** KRAV-06, retrieve all players registered for a specific tournament.

**Acceptance criterion (8.1):** only the players registered for the given tournament are returned.

**What the test does:**
1. Creates two tournaments directly in the test database, and two players through the API (`POST /api/players`).
2. Registers one player in each tournament (`POST /api/tournaments/{id}/registrations`).
3. Retrieves the players of the first tournament (`GET /api/tournaments/{id}/players`).
4. Asserts `200 OK`, that the registered player is in the list (`Assert.Contains`) and that the player from the other tournament is not (`Assert.DoesNotContain`).

**Parts of the system that work together:** routing and model binding → `TournamentsController` → `TournamentService` → `TournamentRepository` (the real database query) → the test database → the JSON response.

**Why an integration test:** the unit test for the same requirement (TC-26) replaces the repository with a mock, so it cannot see whether the database query filters on the right tournament. TC-28 runs the real query. When a deliberate bug was added to the repository's filter, only TC-28 failed. All unit tests stayed green.

## 6. Test data

**Unit tests:**
- Mocks return the data each test needs. Constants such as `ExistingTournamentId = 3` and `ExistingPlayerId = 14` make the intention clear.
- The helper method `CreatePlayers(n)` creates `n` players for the draw tests.

**Integration tests:**
- `ResetDatabase()` empties the tables before each test, so every test starts from a known state.
- Tournaments are created directly in the test database with `CreateTournament(name)`, because the API has no endpoint for creating tournaments.
- Players are created through the API (`POST /api/Players`) with the helper method `CreatePlayerAsync`.
- `RegisterNewPlayersAsync(count)` creates and registers many players in a loop, for example 16 players for KRAV-05 and 8 players for KRAV-07.
- The tests never rely on fixed ids, because the database keeps counting after rows are deleted.

**All test data:**
- All email addresses use the reserved domain `@example.com` and descriptive names such as `existing@example.com`, so no real person's data is used.

**Manual testing:** Swagger against the development database `SnookerMatchDb`, with checks in SQL.

## 7. Risks

| Risk | Possible effect | Mitigation |
|---|---|---|
| SQL Server may not be running | All integration tests fail, although the code is correct | Documented as a requirement in this plan and in the README |
| Tests may affect each other through shared data | Tests fail now and then (intermittent failures: the error only appears sometimes, which makes the tests flaky) | `ResetDatabase()` before each test. The integration tests run in one xUnit collection, not in parallel. |
| Race conditions may occur, because the rules check first and save afterwards (check-then-act) | Two simultaneous requests could create duplicate emails, duplicate registrations or 17 players | Not tested. Suggested improvement: unique indexes in the database, and a transaction for the 16-player limit |
| Upper and lower case may be handled differently: SQL Server ignores case by default, C# `==` does not | Duplicate emails with different case (this was part of FR-01) | TC-04. Emails are stored in lower case |
| Tests have only been run locally, so they may behave differently elsewhere | Problems that only show up on another machine ("works on my machine") | Suggested improvement: continuous integration (for example GitHub Actions) |
| The draw is random, so the result may differ between runs | The order of matches cannot be asserted | The tests check properties instead: number of matches, and every player exactly once |
| The tests may not detect a draw that is not random | A draw that always pairs the players in the same order would still pass all tests | Not tested. Suggested improvement: pass a `Random` with a fixed seed to the service, so the tests can control the result |
| The `Matches` table has no foreign keys, so the database may accept invalid references | A match could point to a tournament or player that does not exist | Outside the requirements. Noted for a later version |
| Old duplicates in the development database (from before the fixes) may remain | Misleading results in manual testing | Automated tests use a separate test database. Clean-up suggested |

## 8. Acceptance criteria

### 8.1 Per requirement

Each criterion answers the question: *what must be true for the requirement to be met?*

| Requirement | Must be true | Verified by |
|---|---|---|
| KRAV-01 | A player with a new email is saved (201). An email that already exists is rejected (409), also with different upper or lower case, and nothing is saved. | TC-01–TC-06 |
| KRAV-02 | All players can be retrieved. A player can be retrieved by id. An unknown id gives 404. | TC-07–TC-11 |
| KRAV-03 | A registered player can be registered for a tournament. An unknown player or tournament is rejected (404), and nothing is saved. | TC-12–TC-17 |
| KRAV-04 | A second registration of the same player for the same tournament is rejected (409) and not saved. The same player can be registered for another tournament. | TC-18–TC-21 |
| KRAV-05 | The 16th player is accepted. The 17th player is rejected (409) and not saved. | TC-22–TC-25 |
| KRAV-06 | Only the players registered for the given tournament are returned. A tournament without players gives an empty list. | TC-26–TC-28 |
| KRAV-07 | With at least 8 players and an even number, the draw gives (number of players / 2) matches, and every player appears exactly once. Fewer than 8 or an odd number is rejected (400), and no matches are saved. | TC-29–TC-34 |

### 8.2 For the system

The system can be considered **approved** when:

1. All automated tests pass (`dotnet test`, 40 test runs).
2. Every requirement KRAV-01–KRAV-07 has passing tests on both the unit and the integration level.
3. Every test has been seen failing at least once, either in the RED step of TDD or with a deliberate bug.
4. There are no open bugs of high severity. Fixed bugs have been retested, both automatically and manually.
5. Every requirement has been tried manually in Swagger, or is covered by an integration test through HTTP when manual testing is impractical (KRAV-05).

Each requirement is assessed against the criteria in 8.1 and 8.2 in `acceptansbedomning.md`. Result on 2026-12-18: all seven requirements approved.

## Appendix A: Test cases

| ID | Requirement | Level | Test case | Type | Preconditions | Test data | Expected result | TDD role | Test (class · method) |
|---|---|---|---|---|---|---|---|---|---|
| TC-01 | KRAV-01 | Unit | a player with an email that already exists is not added | Negative test | the repository mock says existing@example.com already exists | a new player with existing@example.com | AddAsync is never called (Verify Times.Never) | Test-first, RED eb47bee → GREEN c40ae93 | `PlayerServiceTests` · `CreateAsync_EmailAlreadyExists_DoesNotAddPlayer` |
| TC-02 | KRAV-01 | Unit | a player with a unique email can be registered | Happy path | the repository mock says new@example.com does not exist | a new player with new@example.com | Success, and AddAsync is called once | Test-first, RED 1b6a9fc → GREEN 5aa2fc4 | `PlayerServiceTests` · `CreateAsync_UniqueEmail_AddsPlayer` |
| TC-03 | KRAV-01 | Unit | a duplicate email returns EmailAlreadyExists | Negative test | the repository mock says existing@example.com already exists | a new player with existing@example.com | EmailAlreadyExists | Regression, verified with deliberate bug | `PlayerServiceTests` · `CreateAsync_EmailAlreadyExists_ReturnsEmailAlreadyExists` |
| TC-04 | KRAV-01 | Unit | an email that differs only in upper or lower case counts as a duplicate | Edge case · Negative test | the repository mock says existing@example.com already exists | a new player with Existing@example.com (capital E) | EmailAlreadyExists | Test-first, RED 31f4dd1 → GREEN e3e7008 | `PlayerServiceTests` · `CreateAsync_EmailWithDifferentCase_ReturnsEmailAlreadyExists` |
| TC-05 | KRAV-01 | Integration | two players cannot be registered with the same email (`POST /api/Players`) | Negative test | a player with duplicate@example.com exists | a new player with the same email | 409 Conflict | Regression, verified with deliberate bug | `PlayersIntegrationTests` · `PostPlayer_EmailAlreadyExists_ReturnsConflict` |
| TC-06 | KRAV-01 | Integration | a player with a unique email can be registered (`POST /api/Players`) | Happy path | empty database, no player with unique@example.com exists | a new player with unique@example.com | 201 Created | Regression, verified with deliberate bug | `PlayersIntegrationTests` · `PostPlayer_UniqueEmail_ReturnsCreated` |
| TC-07 | KRAV-02 | Unit | a player can be retrieved by id | Happy path | the repository mock returns a player with id 3 | existingId 3 | the same player as the mock returned | Regression, verified with deliberate bug | `PlayerServiceTests` · `GetByIdAsync_ExistingId_ReturnsPlayer` |
| TC-08 | KRAV-02 | Unit | an id that does not exist returns null | Error handling | the repository mock returns null for id 9999 | nonExistingId 9999 | null | Regression, verified with deliberate bug | `PlayerServiceTests` · `GetByIdAsync_NonExistingId_ReturnsNull` |
| TC-09 | KRAV-02 | Unit | all players can be retrieved | Happy path | the repository mock returns two players | two players, first@example.com and second@example.com | the same list as the mock returned | Regression, verified with deliberate bug | `PlayerServiceTests` · `GetAllAsync_PlayersExist_ReturnsAllPlayers` |
| TC-10 | KRAV-02 | Unit | no players returns an empty list, not null | Boundary value (0 players) | the repository mock returns an empty list | none | an empty list (Assert.Empty) | Regression, verified with deliberate bug | `PlayerServiceTests` · `GetAllAsync_NoPlayersExist_ReturnsEmptyList` |
| TC-11 | KRAV-02 | Integration | a player id that does not exist returns 404 (`GET /api/Players/{id}`) | Error handling | empty database, no player with id 9999 exists | nonExistingId 9999 | 404 Not Found | Regression, verified with deliberate bug | `PlayersIntegrationTests` · `GetPlayer_NonExistingId_ReturnsNotFound` |
| TC-12 | KRAV-03 | Unit | a player who does not exist cannot be registered | Error handling · Negative test | tournament 3 exists, the player mock returns null for id 9999 | tournamentId 3, nonExistingPlayerId 9999 | PlayerNotFound | Regression, verified with deliberate bug | `TournamentServiceTests` · `RegisterPlayerAsync_PlayerDoesNotExist_ReturnsPlayerNotFound` |
| TC-13 | KRAV-03 | Unit | a registration for a player who does not exist is not saved | Error handling · Negative test | tournament 3 exists, the player mock returns null for id 9999 | tournamentId 3, nonExistingPlayerId 9999 | AddRegistrationAsync is never called (Verify Times.Never) | Regression, verified with deliberate bug | `TournamentServiceTests` · `RegisterPlayerAsync_PlayerDoesNotExist_DoesNotAddRegistration` |
| TC-14 | KRAV-03 | Unit | a registered player can be registered for a tournament | Happy path | tournament 3 and player 14 exist, the player is not registered for the tournament | tournamentId 3, playerId 14 | Success, and AddRegistrationAsync is called once | Regression, verified with deliberate bug | `TournamentServiceTests` · `RegisterPlayerAsync_RegisteredPlayer_ReturnsSuccess` |
| TC-15 | KRAV-03 | Unit | a player cannot be registered for a tournament that does not exist | Error handling · Negative test | player 14 exists, the tournament mock returns null for id 9999 | nonExistingTournamentId 9999, playerId 14 | TournamentNotFound | Regression, verified with deliberate bug | `TournamentServiceTests` · `RegisterPlayerAsync_TournamentDoesNotExist_ReturnsTournamentNotFound` |
| TC-16 | KRAV-03 | Unit | a registration for a tournament that does not exist is not saved | Error handling · Negative test | player 14 exists, the tournament mock returns null for id 9999 | nonExistingTournamentId 9999, playerId 14 | AddRegistrationAsync is never called (Verify Times.Never) | Regression, verified with deliberate bug | `TournamentServiceTests` · `RegisterPlayerAsync_TournamentDoesNotExist_DoesNotAddRegistration` |
| TC-17 | KRAV-03 | Integration | a player who does not exist cannot be registered for a tournament (`POST /api/Tournaments/{id}/registrations`) | Error handling · Negative test | one tournament exists, no player with id 9999 exists | tournament "Test Open", nonExistingPlayerId 9999 | 404 Not Found "Spelaren finns inte." | Regression, verified with deliberate bug | `TournamentsIntegrationTests` · `PostRegistration_PlayerDoesNotExist_ReturnsNotFound` |
| TC-18 | KRAV-04 | Unit | the same player cannot be registered twice for the same tournament | Negative test | tournament 3 and player 14 exist, and the player is already registered for the tournament | tournamentId 3, playerId 14 | AlreadyRegistered | Test-first, RED 2ce79d0 → GREEN 9b67d22 | `TournamentServiceTests` · `RegisterPlayerAsync_PlayerAlreadyRegistered_ReturnsAlreadyRegistered` |
| TC-19 | KRAV-04 | Unit | a duplicate registration is not saved | Negative test | tournament 3 and player 14 exist, and the player is already registered for the tournament | tournamentId 3, playerId 14 | AddRegistrationAsync is never called (Verify Times.Never) | Regression, verified with deliberate bug | `TournamentServiceTests` · `RegisterPlayerAsync_PlayerAlreadyRegistered_DoesNotAddRegistration` |
| TC-20 | KRAV-04 | Unit | a player registered for another tournament can be registered for this one | Edge case · Happy path | tournament 3 and player 14 exist, the player is registered for tournament 5 but not for tournament 3 | tournamentId 3, otherTournamentId 5, playerId 14 | Success, and AddRegistrationAsync is called once | Regression, verified with deliberate bug | `TournamentServiceTests` · `RegisterPlayerAsync_PlayerRegisteredInOtherTournament_ReturnsSuccess` |
| TC-21 | KRAV-04 | Integration | the same player cannot be registered twice for the same tournament (`POST /api/Tournaments/{id}/registrations`) | Negative test | one tournament and one player exist, and the player is already registered for the tournament | tournament "Test Open", player Registered Player (registered@example.com) | 409 Conflict "Spelaren är redan anmäld." | Regression, verified with deliberate bug | `TournamentsIntegrationTests` · `RegisterPlayerAsync_PlayerAlreadyRegisteredInActualTournament_ReturnsAlreadyRegistered` |
| TC-22 | KRAV-05 | Unit | a player cannot be registered when the tournament already has 16 players | Negative test · Boundary value (17 = first value above the limit) | tournament 3 and player 14 exist, the tournament has 16 registrations | registration count 16 | TournamentFull | Test-first, RED f4b0b93 → GREEN ec18dc7 | `TournamentServiceTests` · `RegisterPlayerAsync_TournamentIsFull_ReturnsTournamentFull` |
| TC-23 | KRAV-05 | Unit | the sixteenth player can be registered | Happy path · Boundary value (16 = last allowed) | tournament 3 and player 14 exist, the tournament has 15 registrations | registration count 15 | Success, and AddRegistrationAsync is called once | Regression, verified with deliberate bug | `TournamentServiceTests` · `RegisterPlayerAsync_OneSpotLeftInTournament_ReturnsSuccess` |
| TC-24 | KRAV-05 | Unit | a registration for a full tournament is not saved | Negative test · Boundary value (17) | tournament 3 and player 14 exist, the tournament has 16 registrations | registration count 16 | AddRegistrationAsync is never called (Verify Times.Never) | Regression, verified with deliberate bug | `TournamentServiceTests` · `RegisterPlayerAsync_TournamentIsFull_DoesNotAddRegistration` |
| TC-25 | KRAV-05 | Integration | a player cannot be registered when the tournament already has 16 players (`POST /api/Tournaments/{id}/registrations`) | Negative test · Boundary value (17 = first value above the limit) | one tournament with 16 registered players, and one more player who exists but is not registered | tournament "Full Open", players player1@example.com – player16@example.com, extra player extra@example.com | 409 Conflict "Turneringen är full." | Regression, verified with deliberate bug | `TournamentsIntegrationTests` · `PostRegistration_TournamentIsFull_ReturnsConflict` |
| TC-26 | KRAV-06 | Unit | the players registered for a tournament can be retrieved | Happy path | the repository mock returns two players for tournament 3 | two players, existingplayer@example.com and secondplayer@example.com | the same list as the mock returned | Regression, verified with deliberate bug | `TournamentServiceTests` · `GetPlayersAsync_PlayersRegistered_ReturnsPlayers` |
| TC-27 | KRAV-06 | Unit | a tournament without players returns an empty list, not null | Boundary value (0 players) | the repository mock returns an empty list for tournament 3 | tournamentId 3 | an empty list (Assert.Empty) | Regression, verified with deliberate bug | `TournamentServiceTests` · `GetPlayersAsync_NoPlayersRegistered_ReturnsEmptyList` |
| TC-28 | KRAV-06 | Integration | the players registered for a tournament can be retrieved, and only those players (`GET /api/Tournaments/{id}/players`) | Happy path | two tournaments exist, with one registered player each | tournament "Test Open" with registered@example.com, tournament "Other Open" with other@example.com | 200 OK, the list contains registered@example.com but not other@example.com | Regression, verified with deliberate bug | `TournamentsIntegrationTests` · `GetPlayers_PlayersRegistered_ReturnsOnlyPlayersInTournament` |
| TC-29 | KRAV-07 | Unit | a draw is rejected when there are too few players or an odd number of players | Negative test · Equivalence Partitioning + Boundary Value Analysis (7 = just below the limit) | the tournament has the given number of players | 6 and 7 (too few), 9 and 11 (at least 8, but odd) | NotEnoughPlayers for 6 and 7, OddNumberOfPlayers for 9 and 11 | REFACTOR of two test-first tests · RED 7108cd1 → GREEN d9caa05 (too few) · RED 0d9f139 → GREEN ffedd27 (odd) | `TournamentServiceTests` · `DrawMatchesAsync_InvalidNumberOfPlayers_ReturnsExpectedStatus` (`[Theory]`, 4 × `[InlineData]`) |
| TC-30 | KRAV-07 | Unit | a draw with 8 players returns four matches | Happy path · Boundary value (8 = lowest allowed) | the tournament has 8 players | 8 players from CreatePlayers(8) | Success, 4 matches, and AddMatchesAsync is called once | Test-first, RED bdb4413 → GREEN 5c6cc70 (fix b20f546) | `TournamentServiceTests` · `DrawMatchesAsync_EightPlayers_ReturnsFourMatches` |
| TC-31 | KRAV-07 | Unit | every player is in exactly one match, never against themselves | Happy path | the tournament has 8 players | 8 players with id 1–8 from CreatePlayers(8) | the sorted player ids in the matches are 1–8 (no duplicates, nobody missing) | Regression, verified with deliberate bug | `TournamentServiceTests` · `DrawMatchesAsync_EightPlayers_EachPlayerInExactlyOneMatch` |
| TC-32 | KRAV-07 | Unit | a rejected draw (too few players or an odd number of players) is not saved | Negative test · Equivalence Partitioning + Boundary Value Analysis (7 = just below the limit) | the tournament has the given number of players | 6 and 7 (too few), 9 and 11 (at least 8, but odd) | AddMatchesAsync is never called (Verify Times.Never) | REFACTOR of two regression tests · verified with deliberate bug | `TournamentServiceTests` · `DrawMatchesAsync_InvalidNumberOfPlayers_DoesNotAddMatches` (`[Theory]`, 4 × `[InlineData]`) |
| TC-33 | KRAV-07 | Integration | a draw with 8 registered players returns four matches (`POST /api/Tournaments/{id}/draw`) | Happy path · Boundary value (8 = lowest allowed) | one tournament with 8 registered players | tournament "Draw Open", players player1@example.com – player8@example.com | 200 OK with 4 matches | Regression, verified with deliberate bug | `TournamentsIntegrationTests` · `PostDraw_EightPlayers_ReturnsFourMatches` |
| TC-34 | KRAV-07 | Integration | a draw with an odd number of players is not allowed (`POST /api/Tournaments/{id}/draw`) | Negative test | one tournament with 9 registered players | tournament "Odd Open", players player1@example.com – player9@example.com | 400 Bad Request "Antalet spelare måste vara jämnt för lottningen." | Regression, verified with deliberate bug | `TournamentsIntegrationTests` · `PostDraw_OddNumberOfPlayers_ReturnsBadRequest` |
