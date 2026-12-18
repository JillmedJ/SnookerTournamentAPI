# Snooker Tournament API

Individuell examination i kursen **Testdriven utveckling (TDD)**, YH-utbildningen Systemutvecklare .NET.

Projektet är ett **ASP.NET Core Web API** för att hantera spelare, snookerturneringar, anmälningar och lottning. Det bygger på [startprojektet från Systementor AB](https://github.com/robertjohansson-sys/SnookerTournamentAPI). Jag har testat den befintliga funktionaliteten och byggt de affärsregler som saknades med testdriven utveckling.

## Tekniker

- .NET 8 / ASP.NET Core Web API
- Entity Framework Core med SQL Server (Code First och migrations)
- Dependency Injection, controllers, services och repositories
- Swagger för manuell testning
- xUnit och Moq för enhetstester
- `WebApplicationFactory` och en separat testdatabas för integrationstester

## Förutsättningar

- .NET 8 (projekten använder `net8.0`)
- Visual Studio, eller ett .NET SDK som kan läsa lösningsfilen `.slnx` (.NET SDK 9.0.200 eller senare)
- En lokalt installerad och **startad SQL Server** som nås via `localhost`
- Behörighet att skapa databaser med Windows-autentisering

## Kom igång

1. Klona repositoryt:

   ```bash
   git clone https://github.com/JillmedJ/SnookerTournamentAPI.git
   ```

2. Öppna `SnookerTournamentAPI.slnx` i Visual Studio.
3. Kontrollera att **SnookerTournamentAPI** är startprojekt. Visual Studio kan välja testprojektet första gången lösningen öppnas. Högerklicka i så fall på **SnookerTournamentAPI** i Solution Explorer och välj **Set as Startup Project**.
4. Välj profilen `http` eller `https` i listan bredvid den gröna startknappen och starta.
5. Öppna Swagger. Med `http`-profilen är adressen:

   **http://localhost:5233/swagger**

Anslutningssträngen i `SnookerTournamentAPI/appsettings.json` är:

```text
Server=localhost;Database=SnookerMatchDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True
```

Vid uppstart kör `DataInitializer` Entity Framework Cores `MigrateAsync()`. Databasen `SnookerMatchDb` skapas och migreras då automatiskt, så inget manuellt `Update-Database` behövs. Ingen kod behöver ändras.

## Köra testerna

**I terminalen**, i mappen där `SnookerTournamentAPI.slnx` ligger:

```bash
dotnet test
```

Förväntat resultat: **40 gröna testkörningar** (34 testfall, varav två `[Theory]` som körs fyra gånger var).

Med ett äldre .NET SDK som inte kan läsa `.slnx` kan testprojektet köras direkt:

```bash
dotnet test SnookerTournamentAPI.Tests
```

**I Visual Studio:** öppna **Test Explorer** (Test → Test Explorer) och välj **Run All**. Med **Group By → Traits** grupperas testerna per krav.

**Köra testerna för ett enskilt krav:** varje test är märkt med `[Trait("Requirement", "KRAV-0X")]`.

```bash
dotnet test --filter "Requirement=KRAV-05"
```

**Om testdatabasen:**
- Integrationstesterna använder en egen databas, `SnookerMatchDb_Test`. Den skapas automatiskt första gången testerna körs.
- Tabellerna töms före varje integrationstest, så varje test börjar från ett känt läge.
- Testerna läser och ändrar aldrig utvecklingsdatabasen `SnookerMatchDb`.
- **SQL Server måste vara igång.** Annars misslyckas alla integrationstester, fast koden är rätt.

## Projektets struktur

| Mapp | Innehåll |
|---|---|
| `SnookerTournamentAPI/` | Applikationen: controllers, services, repositories, modeller och migrations |
| `SnookerTournamentAPI.Tests/Unit/` | Enhetstester av affärsreglerna i services (med Moq) |
| `SnookerTournamentAPI.Tests/Integration/` | Integrationstester via HTTP mot testdatabasen |
| `docs/` | Testplan, acceptansbedömning och felrapport |

## Grunddata

Vid första uppstart skapas bland annat turneringen **Karlstad Snooker Open** och nio spelare, till exempel Ronnie O'Sullivan, Judd Trump och Mark Selby. Spelarna är inte anmälda till turneringen från början.

Grunddatan är till för manuell testning i Swagger. De automatiska testerna skapar sin egen testdata.

## API-endpoints

| Metod | Endpoint | Krav | Svar |
|---|---|---|---|
| POST | `/api/players` | KRAV-01 | 201 Created, eller 409 Conflict om e-postadressen redan finns (även med andra versaler) |
| GET | `/api/players` | KRAV-02 | 200 OK med alla spelare |
| GET | `/api/players/{id}` | KRAV-02 | 200 OK, eller 404 Not Found |
| POST | `/api/tournaments/{id}/registrations` | KRAV-03, 04, 05 | 200 OK, 404 om spelaren eller turneringen inte finns, 409 om spelaren redan är anmäld eller turneringen är full (16) |
| GET | `/api/tournaments/{id}/players` | KRAV-06 | 200 OK med turneringens anmälda spelare |
| POST | `/api/tournaments/{id}/draw` | KRAV-07 | 200 OK med matcherna, eller 400 Bad Request vid färre än 8 eller ett udda antal spelare |
| GET | `/api/tournaments` | – | 200 OK med alla turneringar |
| GET | `/api/tournaments/{id}` | – | 200 OK, eller 404 Not Found |

Vid anmälan tar `POST /api/tournaments/{id}/registrations` emot ett **heltal** (`playerId`) som JSON i request body, till exempel `1`, och inte ett objekt som `{ "playerId": 1 }`.

## Vad jag har gjort

**Byggt med TDD** (affärsreglerna saknades i startprojektet):
- **KRAV-01:** samma e-postadress kan inte registreras två gånger, oavsett versaler.
- **KRAV-04:** samma spelare kan inte anmälas två gånger till samma turnering.
- **KRAV-05:** högst 16 deltagare per turnering.
- **KRAV-07:** lottning med minst 8 spelare och ett jämnt antal. Spelarna slumpas och paras två och två.

Varje regel har en commit för RED (ett test som misslyckas) och en för GREEN (koden som får testet att gå igenom), så arbetsgången syns i Git-historiken.

**Testat som befintlig kod:** KRAV-02, KRAV-03 och KRAV-06.

**Testerna i siffror:** 34 testfall, 25 enhetstester och 9 integrationstester. Alla krav har tester på båda nivåerna. Varje test har setts misslyckas minst en gång, antingen i RED-steget eller med en medvetet inlagd bugg.

## Dokumentation

| Dokument | Innehåll |
|---|---|
| [Testplan](docs/testplan.md) (engelska) | Vad som testas, hur, testmiljö, risker, acceptanskriterier och alla testfall |
| [Acceptansbedömning](docs/acceptansbedomning.md) | Bedömning av KRAV-01–KRAV-07 utifrån testresultaten |
| [Felrapport FR-01](docs/felrapport-FR-01.md) | Samma e-postadress kunde registreras flera gånger (rättad) |

## Kända begränsningar

Alla krav är godkända. Några saker bryter inte mot något krav men kan förbättras, till exempel att en turnering som inte finns ger en tom lista i stället för 404. Se *Observationer* och *Begränsningar i testningen* i [acceptansbedömningen](docs/acceptansbedomning.md) och *Risks* i [testplanen](docs/testplan.md).
