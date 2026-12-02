# Proposal

## Why

Om de API in Scalar uit te proberen moet je nu met curl een token bij Keycloak ophalen en in Scalar plakken; het token
verloopt na ongeveer 5 minuten en dan begint het opnieuw. Scalar kan zelf een token ophalen en verversen met OAuth2
client credentials.

## What Changes

- Het OpenAPI-document krijgt naast het bestaande `Bearer`-schema een OAuth2-schema `OAuth2` (flow client credentials) met
  de `tokenUrl` uit `Api:Documentation:TokenUrl`. Alleen als die waarde is ingesteld.
- Scalar vult in Development client-id en client-secret voor uit configuratie (`Api:Documentation:ClientId` en
  `Api:Documentation:ClientSecret`), zodat een ontwikkelaar op "Authorize" kan klikken zonder iets te plakken.
- Operaties accepteren beide schema's (Bearer of OAuth2); bestaande clients en de `Bearer`-beschrijving veranderen niet.
- Buiten scope: een gebruikersflow (authorization code), tokens voor LTI/OOAPI-endpoints, en het wijzigen van de
  authenticatie van de API zelf. Het gaat alleen om de documentatie.

## Capabilities

### New Capabilities

### Modified Capabilities
- `api-conventions`: de requirement "De API is gedocumenteerd met OpenAPI" krijgt het OAuth2-schema en het voorinvullen in Development.

## Impact

- `src/Doctrina.Infrastructure/Api/ApiDocumentation.cs`; `appsettings.Development.json` (`TokenUrl`, `ClientId`);
  `appsettings.Secrets.example.json` (`ClientSecret`).
- Geen migraties, geen nieuwe packages (Scalar en OpenAPI zijn al aanwezig).
- Tests: uitbreiding van de bestaande OpenAPI-/Scalar-tests.
