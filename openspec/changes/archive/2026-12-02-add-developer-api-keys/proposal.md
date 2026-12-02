# Proposal

## Why

Wie de API wil uitproberen of een eigen script wil schrijven, heeft nu een systeemclient (client credentials) in de
inlogdienst nodig, en die regelt een beheerder. Canvas laat ontwikkelaars zelf een persoonlijke access token aanmaken in
hun profiel. Doctrina krijgt hetzelfde: een developer API-key namens jezelf, zonder tussenkomst van de IdP-beheerder.

## What Changes

- Nieuwe module `ApiKeys` (eigen schema, DbContext en migraties) met de permissie `ApiKeys.Manage`.
- Een pagina "API keys" (vanuit het profiel) waar een gebruiker met `ApiKeys.Manage` een key aanmaakt met naam/doel,
  vervaldatum en optioneel een subset van zijn eigen permissies, de lijst van zijn keys ziet, en keys intrekt.
  De key wordt één keer getoond; alleen een SHA-256-hash wordt opgeslagen.
- `/api/v1` accepteert een key als `Authorization: Bearer dck_…`, naast de bestaande JWT-tokens. De key werkt namens de
  maker, met hooguit de permissies die de maker bij het aanmaken had (en de gekozen subset).
- Schrijven met een key krijgt een eigen bron (`ApiKey`, of `Api:Sources:doctrina-api-key`) in plaats van `SIS`, zodat
  een persoonlijke key nooit records van de SIS-koppeling overschrijft.
- Buiten scope: keys beheren voor andere gebruikers (ook geen admin-overzicht of massaal intrekken), OAuth-scopes per
  endpoint, een key die zelf keys maakt, rate limiting, en keys voor LTI/OOAPI-provider-endpoints buiten `/api/v1`.

## Capabilities

### New Capabilities
- `api-keys`: aanmaken, tonen, gebruiken, verlopen en intrekken van persoonlijke API-keys.

### Modified Capabilities
- `api-conventions`: `/api/v1` accepteert een geldige API-key als bearer-token.
- `academic-api`: schrijven met een API-key gebruikt een eigen bron.

## Impact

- Nieuw: `src/Modules/ApiKeys/Doctrina.Modules.ApiKeys` (+ `.Contracts`), migraties, pagina's, tests.
- `Doctrina.Infrastructure`: authenticatie-handler voor `dck_`-tokens, een policy-scheme dat JWT of key kiest voor
  `ApiCaller`, en een kleine aanpassing in `PermissionClaimsTransformation` (snijden met de key-subset).
- `Doctrina.Modules.Academic`: `ApiSource` kent de key-claim.
- Host: module aan in `Modules:Enabled`; link in het profiel.
- Geen nieuwe packages. Documentatie: `docs/doctrina-integratie.md`.
