## 1. Basis

- [x] 1.1 `Doctrina.Core`: `IApiKeyValidator` en resultaattype (maker, rollen, permissies, key-id)
- [x] 1.2 `Doctrina.Infrastructure`: `ApiKeyAuthenticationHandler`, policy-scheme `ApiToken` op het voorvoegsel `dck_`, `ApiCaller` gebruikt het; claims `doctrina:api_key` en `doctrina:api_key_permissions` in `DoctrinaClaimTypes`
- [x] 1.3 `PermissionClaimsTransformation`: bij een key-claim de afgeleide permissies snijden met de subset
- [x] 1.4 OpenAPI: de beschrijving van het `Bearer`-schema vermeldt de key

## 2. Module ApiKeys

- [x] 2.1 Projecten `Doctrina.Modules.ApiKeys` en `.Contracts`, `ApiKeysModule`, permissie `ApiKeys.Manage`, `ApiKeysDbContext` (schema `ApiKeys`) en migratie
- [x] 2.2 `ApiKeyService`: aanmaken (validatie van naam, vervaldatum, subset), hash, lijst, intrekken, alleen eigen keys, `LastUsedOn` hooguit per uur
- [x] 2.3 `ApiKeyValidator` (implementeert `IApiKeyValidator`): hash opzoeken, verlopen of ingetrokken weigeren
- [x] 2.4 Foutcodes met `ApiKeys.`-prefix en titels in de resources

## 3. UI en bron

- [x] 3.1 Pagina `/profile/api-keys` met formulier, lijst en intrekken; link vanaf het profiel; Engelse teksten, alleen `Dc*`-componenten
- [x] 3.2 `ApiSource.For`: key-claim geeft `Api:Sources:doctrina-api-key` of `ApiKey`

## 4. Tests

- [x] 4.1 `api-keys` / `Een gebruiker maakt een API-key aan`: `Key aanmaken`, `Onmogelijke vervaldatum`, `Subset van permissies`, `Geen permissie`
- [x] 4.2 `Een key werkt namens de maker met beperkte permissies`: `Key met leesrechten`, `Onbekende key`
- [x] 4.3 `Een key kan verlopen of worden ingetrokken`: `Ingetrokken key`, `Verlopen key`, `Alleen eigen keys`
- [x] 4.4 `api-conventions` / `De API accepteert persoonlijke API-keys`: `JWT blijft werken`, `Key zonder module`
- [x] 4.5 `academic-api` / `Schrijven met een API-key gebruikt een eigen bron`: `Key schrijft met bron ApiKey`, `Key wijzigt geen SIS-records`
- [x] 4.6 Architectuurtest: ApiKeys verwijst niet naar andere modules; de key komt niet in logs voor

- [x] 4.7 Copy-knop en menu-item "API keys": scenario's `Key kopiëren` en `Menu-item`

## 5. Afronden

- [x] 5.1 Documentatie (Engels) in `docs/doctrina-integratie.md`; `ApiKeys` in `Modules:Enabled` van Development
- [x] 5.2 `openspec validate add-developer-api-keys --strict`, `dotnet build` en `dotnet test` zonder warnings
