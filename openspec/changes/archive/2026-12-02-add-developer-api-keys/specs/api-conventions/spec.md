## ADDED Requirements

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
