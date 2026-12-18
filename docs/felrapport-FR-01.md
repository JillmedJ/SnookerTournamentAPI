# Felrapport FR-01: Samma e-postadress kan registreras flera gånger

| | |
|---|---|
| **ID** | FR-01 |
| **Krav** | KRAV-01: Två spelare får inte registreras med samma e-postadress |
| **Upptäckt** | 2026-12-07, manuell test i Swagger innan KRAV-01 byggdes |
| **Allvarlighetsgrad** | Hög: bryter mot ett krav och ger dubbletter i databasen (dataintegritet) |
| **Status** | ✔ Rättad 2026-12-09 med TDD och verifierad med automatiska tester, Swagger och SQL |

## Beskrivning

`POST /api/Players` sparar en ny spelare även när e-postadressen redan finns. Det blir då flera spelare med samma e-post i tabellen `Players`, vilket bryter mot KRAV-01. Det gäller både exakt samma e-post och samma e-post med andra versaler (till exempel `Strong@test.com` och `strong@test.com`).

**Effekt:** samma person kan finnas flera gånger i systemet med olika id. Listan över spelare (`GET /api/Players`) blir missvisande, och det går inte att veta vilken post som är den rätta. En möjlig följd (inte testad) är att samma person kan anmälas två gånger till samma turnering under två olika id, eftersom kontrollen mot dubbelanmälan (KRAV-04) jämför spelarens id och inte e-postadressen.

## Steg för att återskapa

1. Starta API:t på en version före rättelsen (till exempel commit `3470d4b`) och öppna Swagger.
2. Välj `POST /api/Players` → **Try it out** och skicka den här bodyn:

   ```json
   {
     "firstName": "Jill",
     "lastName": "Strong",
     "email": "Strong@test.com"
   }
   ```

3. Klicka **Execute**. Svaret blir `201 Created`.
4. Skicka **exakt samma body** en gång till.
5. Kontrollera databasen i SSMS:

   ```sql
   SELECT Email, COUNT(*) AS Antal
   FROM Players
   GROUP BY Email
   HAVING COUNT(*) > 1;
   ```

## Förväntat beteende

Det andra anropet nekas, eftersom e-postadressen redan finns (KRAV-01). Ingen ny spelare sparas, och SQL-frågan i steg 5 ger 0 rader.

## Faktiskt beteende

| Anrop | E-post | Svar |
|---|---|---|
| 1 | `Strong@test.com` | `201 Created`, id 10 |
| 2 (samma body) | `Strong@test.com` | ✖ `201 Created`, id 11: dubbletten sparades |
| 3 | `ronnie@example.com` (finns redan i startdatan) | ✖ `201 Created`, id 12 |
| 4 | `strong@test.com` (samma som anrop 1, små bokstäver) | ✖ `201 Created`, id 13 |

SQL-frågan i steg 5 gav **0 rader före** anropen och **`Strong@test.com` – 2 efter** anrop 2. Efter anrop 3 och 4 gav den `Strong@test.com` – 3 och `ronnie@example.com` – 2. SQL Server räknar `Strong@` och `strong@` som samma värde, eftersom standardsorteringen inte skiljer på versaler. Det gör C#:s `==` däremot.

## Frekvens

**Alltid.** Varje försök att registrera en e-post som redan fanns gav `201 Created` (3 av 3 dubblettförsök, anrop 2–4). Felet är deterministiskt: kontrollen saknades helt i koden, så resultatet beror inte på timing eller slump.

## Skärmbilder

Dubbletterna från anropen ovan finns kvar i utvecklingsdatabasen och syns med SQL-frågan i steg 5:

![SQL-frågan i SSMS visar Strong@test.com 3 gånger och ronnie@example.com 2 gånger](images/fr-01-ssms-dubbletter.png)

## Loggar

**Inga felloggar.** Felet är tyst: API:t kastar inget undantag och skriver inget fel i konsolen, utan svarar `201 Created` som vid en lyckad registrering. Beviset är i stället HTTP-svaret i Swagger (`201 Created`, nytt id för varje anrop) och resultatet av SQL-frågan i steg 5.

## Relevant systeminformation

| | |
|---|---|
| Version | Snooker Tournament API, commit `3470d4b` (före rättelsen) |
| Ramverk | .NET 8 (`net8.0`), ASP.NET Core Web API, EF Core 8.0.33 |
| Databas | SQL Server 2025 Developer Edition (17.0.1000.7), lokal instans (`localhost`), databasen `SnookerMatchDb` |
| Klient | Swagger UI (Swashbuckle 6.6.2) och SQL Server Management Studio |
| OS | Windows 11 |

## Orsak

`PlayerService.CreateAsync` sparade spelaren direkt via repositoryt, utan att först kontrollera om e-postadressen redan fanns.

## Rättning och verifiering

Rättat med TDD på grenen `feature/krav-01-unique-email`:

| Steg | Commit | Vad |
|---|---|---|
| RED | `eb47bee` | Test: en dubblett sparas inte |
| GREEN | `c40ae93` | `PlayerService` kontrollerar `EmailExistsAsync` innan spelaren sparas |
| RED → GREEN | `1b6a9fc` → `5aa2fc4` | `CreatePlayerResult` och `409 Conflict` i controllern |
| RED → GREEN | `31f4dd1` → `e3e7008` | E-post sparas och jämförs med små bokstäver (`ToLowerInvariant`) |

**Automatiska tester som skyddar mot felet:** 4 enhetstester i `PlayerServiceTests` och 2 integrationstester i `PlayersIntegrationTests` (409 för dubblett, 201 för ny e-post). Se testfallen TC-01–TC-06 i testplanen.

**Manuell verifiering 2026-12-09:** samma anrop som ovan ger nu `409 Conflict` med meddelandet *"E-postadressen finns redan. Försök igen med en icke redan registrerad e-postadress."*, och SQL-frågan visar inga nya dubbletter. De gamla dubbletterna (id 10–13) skapades före rättelsen och finns kvar i utvecklingsdatabasen.
