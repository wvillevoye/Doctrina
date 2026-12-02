## 1. Documentatie

- [x] 1.1 `ApiDocumentation.cs`: schema `OAuth2` (client credentials, `TokenUrl` uit `Api:Documentation:TokenUrl`) in de document-transformer, alleen als de waarde is ingesteld
- [x] 1.2 Operation-transformer: Bearer of OAuth2 als alternatieven
- [x] 1.3 Scalar-opties: in Development client-id en -secret voorinvullen; buiten Development nooit een secret meegeven
- [x] 1.4 Configuratie: `TokenUrl` en `ClientId` in `appsettings.Development.json`; `ClientSecret` in `appsettings.Secrets.example.json`
- [x] 1.5 Korte uitleg (Engels) in `docs/doctrina-integratie.md` bij het stukje over het ophalen van een token

## 2. Tests

- [x] 2.1 `Scalar kan zelf een token ophalen` / `OAuth2-schema in het OpenAPI-document`
- [x] 2.2 Idem: `Geen OAuth2-schema zonder token-URL`
- [x] 2.3 Idem: `Client-secret alleen in Development`

## 3. Afronden

- [x] 3.1 `openspec validate add-scalar-oauth-login --strict`, `dotnet build` en `dotnet test` zonder warnings
- [x] 3.2 Handmatig: in Scalar op "Authorize" klikken en `GET /api/v1/courses` aanroepen
