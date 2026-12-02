## ADDED Requirements

### Requirement: Schrijven met een API-key gebruikt een eigen bron
Records die een beller met een persoonlijke API-key schrijft SHALL de bron hebben die `Api:Sources:doctrina-api-key`
configureert, en anders `ApiKey`; nooit de standaardbron `SIS`. Een key SHALL alleen records van die bron kunnen wijzigen of verwijderen.

#### Scenario: Key schrijft met bron ApiKey
- **GIVEN** een key met `Academic.Write` en geen waarde voor `Api:Sources:doctrina-api-key`
- **WHEN** de client een cursus aanmaakt met `POST /api/v1/courses`
- **THEN** heeft de cursus als `source` "ApiKey"

#### Scenario: Key wijzigt geen SIS-records
- **GIVEN** een cursus met bron "SIS" en een key met `Academic.Write`
- **WHEN** de client die cursus probeert te wijzigen met `PATCH /api/v1/courses/{id}`
- **THEN** is het antwoord 403 met foutcode `Academic.Record.OtherSource`
