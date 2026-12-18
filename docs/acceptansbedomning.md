# Acceptansbedömning: SnookerTournamentAPI

| | |
|---|---|
| **Bedömd version** | `main`, commit `6b6f515` |
| **Datum** | 2026-12-18 |
| **Underlag** | Kravspecifikationen KRAV-01–KRAV-07, automatiska tester och manuella tester i Swagger |
| **Resultat** | Alla sju krav godkända |

## Så har bedömningen gjorts

Varje krav har bedömts mot **kravtexten** i kravspecifikationen. Testfallen (TC-01–TC-34) beskrivs i testfallstabellen i `testplan.md`. Underlaget är:

1. **Automatiska tester:** 34 testfall (TC-01–TC-34, där TC står för testfall, *test case*) på två nivåer, 25 enhetstestfall och 9 integrationstester. Två av enhetstestfallen är `[Theory]` med fyra testdata var, vilket ger **40 testkörningar**. Alla var gröna på `main` (`6b6f515`).
2. **Manuell mutationstestning (*manual mutation testing*):** varje testfall har setts bli rött. De drivande testerna blev röda i RED-steget i TDD, innan koden fanns. För de skyddande testerna lades en medveten bugg in i den kod som testet skyddar. Testet blev rött som förväntat, och sedan togs buggen bort. Det visar att testerna faktiskt fångar fel och inte bara är gröna.
3. **Manuella tester:** anrop i Swagger 2026-12-09–2026-12-15, med kontroll av databasen i SQL Server Management Studio där det behövdes.

**Bedömningsnivåer:**
- **Godkänd:** kravet uppfylls, och det finns testresultat som visar det.
- **Ej godkänd:** kravet uppfylls inte, eller det går inte att visa att det uppfylls.

Det som inte bryter mot något krav redovisas som **observationer** och påverkar inte resultatet.

## Bedömning per krav

| Krav | Resultat | Kommentar |
|---|---|---|
| **KRAV-01** Registrera spelare, unik e-post | Godkänd | Spelare kan registreras, och en e-postadress som redan finns nekas med `409 Conflict`, även när bara versalerna skiljer. **Grund:** 6 testfall: 4 enhetstester (TC-01–TC-04) och 2 integrationstester (TC-05–TC-06). Manuellt test i Swagger 2026-12-09 (201 för ny e-post, 409 för dubbletter). Felet FR-01 (FR = felrapport; dubbletter kunde sparas) hittades och rättades under arbetet, se `felrapport-FR-01.md`. Kravet säger att en spelare ska *innehålla* Id, FirstName, LastName och Email, vilket `Player` gör. Att fälten är ifyllda och att e-posten har rätt format kontrolleras inte, se observation O6 och O7. |
| **KRAV-02** Hämta spelare | Godkänd | Alla spelare och en enskild spelare via id kan hämtas. Ett id som inte finns ger `404 Not Found`. **Grund:** 5 testfall: 4 enhetstester (TC-07–TC-10) och 1 integrationstest (TC-11). Manuellt test i Swagger 2026-12-09 (200 för listan, 200 för en spelare, 404 för okänt id). |
| **KRAV-03** Anmälan till turnering | Godkänd | En registrerad spelare kan anmälas. En spelare eller turnering som inte finns ger `404 Not Found`, och ingen anmälan sparas. **Grund:** 6 testfall: 5 enhetstester (TC-12–TC-16) och 1 integrationstest (TC-17). Manuellt test i Swagger 2026-12-10 (200, 404, 404). |
| **KRAV-04** Ingen dubbelanmälan | Godkänd | Ett nytt försök att anmäla samma spelare till samma turnering nekas med `409 Conflict`. Samma spelare kan fortfarande anmälas till en annan turnering. **Grund:** 4 testfall: 3 enhetstester (TC-18–TC-20) och 1 integrationstest (TC-21). Manuellt test i Swagger efter rättelsen (409, 200, 409). Regeln saknades från början: före rättelsen kunde samma spelare anmälas två gånger (Swagger + SQL). Den byggdes med TDD (RED `2ce79d0` → GREEN `9b67d22`). |
| **KRAV-05** Max 16 spelare | Godkänd | Den 16:e spelaren kan anmälas, och den 17:e nekas med `409 Conflict`. **Grund:** 4 testfall med gränsvärdesanalys: 3 enhetstester (TC-22–TC-24, 16 tillåts och 17 nekas) och 1 integrationstest (TC-25, 16 spelare anmäls i en loop och nummer 17 nekas). Kravet testades inte manuellt i Swagger, eftersom det kräver 17 anmälningar. Integrationstestet går igenom samma flöde via HTTP. |
| **KRAV-06** Hämta anmälda spelare | Godkänd | Alla anmälda spelare till en turnering kan hämtas, och bara de spelarna. **Grund:** 3 testfall: 2 enhetstester (TC-26–TC-27) och 1 integrationstest (TC-28, med två turneringar: rätt spelare finns med och fel spelare saknas). Manuellt test i Swagger 2026-12-14. Se observation O1. |
| **KRAV-07** Lottning | Godkänd | Med minst 8 spelare och ett jämnt antal lottas spelarna slumpvis i matcher två och två, och varje spelare förekommer en gång. Färre än 8 och udda antal nekas med `400 Bad Request`, och inga matcher sparas. **Grund:** 6 testfall: 4 enhetstester (TC-29–TC-32, varav två `[Theory]` med 6, 7, 9 och 11 spelare) och 2 integrationstester (TC-33–TC-34). Manuellt test i Swagger 2026-12-15. Före rättelsen gav lottning med för få spelare `500 Internal Server Error`. Slumpen testas genom egenskaper (antal matcher och att alla spelare finns med en gång), inte genom ordningen. Se observation O2 och O3. |

## Observationer

Observationerna bryter inte mot något krav. De lämnas som förbättringsförslag till beställaren.

| # | Gäller | Observation | Förslag |
|---|---|---|---|
| O1 | KRAV-06 | `GET /api/Tournaments/{id}/players` för en turnering som inte finns ger `200 OK` med en tom lista. Det går inte att skilja på "turneringen finns inte" och "turneringen har inga anmälda". | Svara `404 Not Found` när turneringen inte finns. |
| O2 | KRAV-07 | När lottningen nekas säger felmeddelandet inte hur många spelare som är anmälda. I dag syns antalet bara via `GET /api/Tournaments/{id}/players`. | Visa antalet anmälda i meddelandet, till exempel "Anmälda: 3". |
| O3 | KRAV-07 | Kravets exempel visar spelarnamn i matcherna (*"Ronnie O'Sullivan – Robert Johansson"*), men API:t returnerar spelarnas id (`Player1Id`, `Player2Id`). Exemplet är ett exempel och inget krav. | Returnera spelarnas namn i lottningssvaret, om beställaren vill det. |
| O4 | Utanför kraven | `GET /api/Tournaments/{id}` visar alltid en tom lista med anmälningar (`registrations: []`), även när spelare är anmälda. | Ta med anmälningarna när turneringen hämtas, eller ta bort fältet ur svaret. |
| O5 | KRAV-01, KRAV-04 | Utvecklingsdatabasen (`SnookerMatchDb`) innehåller fortfarande dubbletter från tiden före rättelserna. Det är gammal data och inget fel i koden. | Rensa dubbletterna innan databasen används på riktigt. |
| O6 | KRAV-01 | En spelare kan registreras med tomt eller saknat förnamn eller efternamn (`201 Created`). Ett fält som saknas i JSON får startvärdet `string.Empty`, och ramverkets automatiska validering kontrollerar bara `null`. Upptäckt genom utforskande test i Swagger 2026-12-18. Kravet säger att spelaren ska *innehålla* fälten, inte att de ska vara ifyllda. | Neka tomma namn, till exempel med ett uttryckligt `[Required]` på modellen (som också nekar tom text) eller en regel i `PlayerService`. |
| O7 | KRAV-01 | E-postens format kontrolleras inte: `abc` godtas (`201 Created`). Unikhetsregeln fungerar ändå: `abc` och `ABC` en andra gång ger `409 Conflict`. Upptäckt i Swagger 2026-12-18. | Kontrollera formatet, till exempel med `[EmailAddress]`. |

## Begränsningar i testningen

- **KRAV-05** testades inte manuellt (se ovan), men täcks av integrationstestet TC-25.
- **Samtidiga anrop** har inte testats, till exempel två registreringar med samma e-post i exakt samma ögonblick. Kontrollerna sker i koden och inte med unika index i databasen, så risken finns kvar.
- Testerna har bara körts **lokalt**, mot SQL Server 2025 Developer på Windows 11.

## Sammanfattande bedömning

**Underlag.** Bedömningen bygger på 40 automatiska testkörningar (34 testfall), som alla är gröna, och på manuella tester i Swagger. Varje krav har tester på både enhets- och integrationsnivå, och alla testfall har setts bli röda, antingen i RED-steget i TDD eller med en medveten bugg (manuell mutationstestning).

**Resultat.** Alla sju krav (KRAV-01–KRAV-07) är **godkända**. Under arbetet hittades och rättades tre fel: dubbletter av e-postadresser (FR-01), dubbelanmälan till samma turnering och en krasch vid lottning med för få spelare. Alla tre är omtestade både automatiskt och manuellt.

**Observationer.** Sju observationer (O1–O7) påverkar inte kravuppfyllnaden, men de rekommenderas som förbättringar i en senare version.

**Slutsats.** Systemet uppfyller kravspecifikationen och **kan godkännas**.
