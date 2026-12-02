## Context

Zie proposal.md - Why. Nu bestaat `/api/v1` uit één `ApiCaller`-policy met alleen het JwtBearer-schema. Gebruikers hebben geen
eigen tabel: identiteit (`sub`, `name`, `personId`) en rollen komen uit het token of de sessie; permissies worden per request
uit de rollen afgeleid door `PermissionClaimsTransformation`, dat permissie-claims van buiten verwijdert.
Modules verwijzen alleen via `.Contracts` of events naar elkaar; `Doctrina.Infrastructure` kent geen modules.

## Goals / Non-Goals

**Goals:** zelfbediening voor ontwikkelaars, veilig opgeslagen, nooit meer rechten dan de maker, geen botsing met SIS-data.
**Non-Goals:** admin-beheer van andermans keys, scopes per endpoint, rate limiting, keys buiten `/api/v1`.

## Decisions

### D1: Eigen module ApiKeys met een interface in Core
Module `ApiKeys` (schema `ApiKeys`, `ApiKeysDbContext`, migraties) bewaart de keys. `Doctrina.Core` krijgt een
interface `IApiKeyValidator`, die de module implementeert. De authenticatie-handler in Infrastructure roept die aan als er
een implementatie is. Staat de module uit, dan geeft elke `dck_`-token een 401.

### D2: Eén bearer-header, twee schema's
Een policy-scheme (`ApiToken`) kiest op het voorvoegsel: begint het bearer-token met `dck_`, dan wordt het schema `ApiKey`
(eigen `AuthenticationHandler`) gebruikt, anders JwtBearer. `ApiCaller` gebruikt dat policy-scheme. Dit is hoe Canvas het
doet (één Bearer-header) en voorkomt een tweede header. JWT-gedrag blijft ongewijzigd.

### D3: Key-formaat en opslag
`dck_` + 43 tekens base64url van 32 willekeurige bytes (`RandomNumberGenerator`). Opgeslagen: SHA-256 van de hele key
(unieke index), de eerste 8 tekens als voorvoegsel voor de lijst, naam, `OwnerSubject`, `OwnerName`, `PersonId`,
momentopname van de rollen, gekozen permissies, `DateCreated`, `ExpiresOn`, `DateRevoked`, `LastUsedOn`. Een snelle hash
volstaat omdat de key 256 bits entropie heeft (het is geen wachtwoord). Primaire sleutel: `uniqueidentifier`, door EF
gegenereerd. Het is geen uitwisselbare entiteit, dus geen `ExternalId`/`Source`. `LastUsedOn` wordt hooguit eens per uur bijgewerkt.

### D4: Rollen als momentopname, permissies afgeleid
De handler bouwt een principal met `sub`, `name`, `personId`, de opgeslagen rollen (claim `roles`) en de claims
`doctrina:api_key` (key-id) en `doctrina:api_key_permissions` (de subset). `PermissionClaimsTransformation` leidt daar
zoals altijd permissies uit af en snijdt ze bij een key-claim met de subset. Zo kan een key nooit meer dan de maker hadden,
en blijft er één plek die permissies bepaalt. `ApiKeys.Manage` zelf wordt nooit aan een key gegeven.
Compromis: neemt de maker later rollen af in de IdP, dan behoudt de key die rechten tot de vervaldatum. Daarom maximaal
365 dagen, standaard 90, en de maker kan intrekken. Een admin-overzicht om andermans keys in te trekken is bewust buiten scope.

### D5: Bron voor schrijfacties
`ApiSource.For` (Academic) krijgt: bij de key-claim de waarde `Api:Sources:doctrina-api-key`, anders `ApiKey`. Zo overschrijft
een persoonlijke key nooit `SIS`-records; de bestaande `OtherSource`-regels doen de rest.

### D6: Pagina
`/profile/api-keys` (Blazor, InteractiveServer, `RequirePermission(ApiKeys.Manage)`), `Dc*`-componenten, Engelse teksten,
bereikbaar via een link op het profiel. De key staat na het aanmaken één keer in het geheugen van het circuit, nooit in
opslag of logs. Foutcodes `ApiKeys.Key.Invalid` en `ApiKeys.Key.NotFound`.

### D7: OpenAPI
Het bestaande `Bearer`-schema krijgt in de beschrijving dat ook een `dck_`-key mag; geen extra schema.

## Risks / Trade-offs

- Een gelekte key geeft toegang tot de vervaldatum; mitigatie: hash-only opslag, intrekken, korte standaardduur, geen key in logs of URL's.
- De rollen-momentopname loopt achter op de IdP (D4); bewust geaccepteerd.
- `LastUsedOn` kost een schrijfactie bij gebruik; daarom hooguit per uur.
