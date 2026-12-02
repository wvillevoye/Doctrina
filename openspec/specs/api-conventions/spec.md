# api-conventions Specification

## Purpose

Geeft de API van elke module dezelfde geversioneerde adresruimte, machineleesbare documentatie, foutopmaak en
operationele endpoints, zodat externe systemen op één consistente manier met alle modules kunnen koppelen.

## Requirements

### Requirement: Module-endpoints staan geversioneerd onder /api/v1
De eigen API-endpoints die modules leveren SHALL onder het padprefix `/api/v1` worden aangeboden. Een module die een
externe standaard-API implementeert (zoals OOAPI) MAY die onder het prefix aanbieden dat die standaard voorschrijft
(bv. `/ooapi/v5`), mits de endpoints dezelfde bearer-only beveiliging hebben als `/api/v1`: geen sessiecookie en geen
redirects.

#### Scenario: Module-endpoint onder het versieprefix
- **GIVEN** een ingeschakelde module levert endpoint `GET samples`
- **WHEN** een client `GET /api/v1/samples` aanroept met een geldig token
- **THEN** het endpoint van de module handelt het verzoek af

#### Scenario: Standaard-API onder eigen prefix
- **GIVEN** een ingeschakelde module die een standaard-API onder `/ooapi/v5` aanbiedt
- **WHEN** een client een endpoint daarvan aanroept met een geldig token
- **THEN** handelt de module het verzoek af, en geeft dezelfde aanroep met alleen een sessiecookie status 401

### Requirement: De API is gedocumenteerd met OpenAPI
De host SHALL een OpenAPI-document publiceren dat alle endpoints van ingeschakelde modules beschrijft, inclusief hun
beveiligingseisen, en SHALL een interactieve Scalar-referentiepagina aanbieden. Beide SHALL beschikbaar zijn in
Development en SHALL buiten Development alleen aan staan als `Api:Documentation:Enabled` true is.

#### Scenario: OpenAPI-document toont module-endpoints
- **GIVEN** de omgeving Development en ingeschakelde module `Sample`
- **WHEN** een client het OpenAPI-document opvraagt
- **THEN** het beschrijft de endpoints van `Sample` onder `/api/v1` met het bearer-beveiligingsschema

#### Scenario: Documentatie standaard verborgen in productie
- **GIVEN** de omgeving Production zonder `Api:Documentation:Enabled`
- **WHEN** een client het OpenAPI-document of de Scalar-pagina opvraagt
- **THEN** de responsestatus is 404

### Requirement: Verwachte fouten worden als ProblemDetails teruggegeven
Een verwachte fout SHALL worden teruggegeven als RFC 9457 ProblemDetails-response met mediatype
`application/problem+json`, de status die bij het fouttype hoort en de stabiele foutcode in het extensieveld `code`.

#### Scenario: Fouttype bepaalt de status
- **WHEN** een endpoint faalt met fouttype Validation, Unauthorized, Forbidden, NotFound, Conflict of Failure
- **THEN** de responsestatus is respectievelijk 400, 401, 403, 404, 409 of 500 en `code` bevat de foutcode

#### Scenario: Validatiefouten per veld
- **GIVEN** een validatiefout met details voor de velden `email` en `givenName`
- **WHEN** een endpoint die fout teruggeeft
- **THEN** de ProblemDetails-body heeft status 400 en een veld `errors` met de meldingen per veld

### Requirement: Fouttitels zijn vertaald
De ProblemDetails-`title` SHALL de Nederlandse of Engelse vertaling van de foutcode zijn, gekozen op basis van de
`Accept-Language` van het verzoek met Nederlands als standaard. Als er geen vertaling bestaat, SHALL de eigen melding
van de fout gebruikt worden.

#### Scenario: Engelse titel gevraagd
- **GIVEN** foutcode `Sample.Item.NotFound` heeft een Nederlandse en een Engelse vertaling
- **WHEN** een client aanroept met `Accept-Language: en` en die fout krijgt
- **THEN** de `title` is de Engelse vertaling

#### Scenario: Ontbrekende vertaling valt terug op de melding
- **GIVEN** een foutcode zonder vertalingen en met melding "Item not found"
- **WHEN** een client die fout krijgt
- **THEN** de `title` is "Item not found"

### Requirement: Onverwachte fouten lekken geen details
Een onafgehandelde exception tijdens een API-verzoek SHALL status 500 opleveren met een generieke ProblemDetails-body
met een trace-id en code `Server.Unexpected`. Buiten Development SHALL NOT de body exceptionmeldingen of stacktraces
bevatten. De exception SHALL gelogd worden met dezelfde trace-id en zonder persoonsgegevens.

#### Scenario: Onafgehandelde exception in productie
- **GIVEN** de omgeving Production en een endpoint dat een exception gooit
- **WHEN** een client het aanroept
- **THEN** de response is 500 met `code` "Server.Unexpected" en een `traceId`, zonder exceptionmelding of stacktrace

### Requirement: Liveness- en readiness-endpoints
De host SHALL `/health/live` aanbieden, dat gezond meldt zolang het proces draait, en `/health/ready`, dat alleen
gezond meldt als de database en de checks van alle ingeschakelde modules gezond zijn. Beide SHALL zonder authenticatie
aanroepbaar zijn en SHALL NOT persoonsgegevens of connection strings tonen.

#### Scenario: Liveness terwijl de database onbereikbaar is
- **GIVEN** de database is onbereikbaar
- **WHEN** een client `/health/live` aanroept
- **THEN** de responsestatus is 200

#### Scenario: Readiness terwijl de database onbereikbaar is
- **GIVEN** de database is onbereikbaar
- **WHEN** een client `/health/ready` aanroept
- **THEN** de responsestatus is 503

### Requirement: De API accepteert persoonlijke API-keys
De endpoints onder `/api/v1` SHALL naast JWT-tokens van de inlogdienst een geldige persoonlijke API-key accepteren als
`Authorization: Bearer dck_…`. Een bearer-token dat met "dck_" begint SHALL alleen als key worden beoordeeld; elk ander
token als JWT. Het OpenAPI-document SHALL beschrijven dat de bearer-token ook een key mag zijn.

#### Scenario: JWT blijft werken
- **GIVEN** een geldig JWT van een systeemclient met `doctrina.courses.read`
- **WHEN** de client `GET /api/v1/courses` aanroept
- **THEN** is het antwoord 200, ongeacht of de module ApiKeys aanstaat

#### Scenario: Key zonder module
- **GIVEN** de module ApiKeys staat uit
- **WHEN** een client `/api/v1/courses` aanroept met een bearer-token dat met "dck_" begint
- **THEN** is het antwoord 401

### Requirement: Scalar kan zelf een token ophalen
Als `Api:Documentation:TokenUrl` is ingesteld, SHALL het OpenAPI-document naast het `Bearer`-schema een OAuth2-schema
met de flow client credentials en die token-URL bevatten, en SHALL elke beveiligde operatie Bearer of OAuth2 toestaan.
Scalar SHALL in Development client-id en client-secret voorinvullen uit `Api:Documentation:ClientId` en
`Api:Documentation:ClientSecret`. Buiten Development SHALL het OpenAPI-document en Scalar nooit een client-secret
bevatten, ook niet als dat is geconfigureerd.

#### Scenario: OAuth2-schema in het OpenAPI-document
- **GIVEN** de omgeving Development met `Api:Documentation:TokenUrl` "http://localhost:8080/realms/doctrina/protocol/openid-connect/token"
- **WHEN** een client het OpenAPI-document opvraagt
- **THEN** bevat het naast `Bearer` een schema `OAuth2` met flow client credentials en die token-URL, en staat het bij een beveiligde operatie als alternatief naast `Bearer`

#### Scenario: Geen OAuth2-schema zonder token-URL
- **GIVEN** de omgeving Development zonder `Api:Documentation:TokenUrl`
- **WHEN** een client het OpenAPI-document opvraagt
- **THEN** bevat het alleen het schema `Bearer`

#### Scenario: Client-secret alleen in Development
- **GIVEN** de omgeving Production met `Api:Documentation:Enabled` true, een `TokenUrl` en een `ClientSecret`
- **WHEN** een client het OpenAPI-document en de Scalar-pagina opvraagt
- **THEN** komt de waarde van `ClientSecret` in geen van beide voor
