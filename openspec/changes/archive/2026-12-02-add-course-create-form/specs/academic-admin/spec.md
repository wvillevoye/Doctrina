## MODIFIED Requirements

### Requirement: De beheerschermen zijn alleen-lezen
De beheerschermen SHALL geen formulieren of knoppen hebben om records te wijzigen of te verwijderen, en SHALL alleen
voor cursussen een formulier hebben om een record aan te maken (zie "Beheerders kunnen een cursus aanmaken").
Wijzigingen SHALL verder via de bron lopen (de CSV-import, REST).

#### Scenario: Geen bewerkknoppen
- **WHEN** een gebruiker met alle permissies de detailpagina van een persoon of een cursus opent
- **THEN** staat er geen knop of formulier om het record te wijzigen of te verwijderen

## ADDED Requirements

### Requirement: Beheerders kunnen een cursus aanmaken
De cursuslijst SHALL voor `Academic.Write` een knop "New course" tonen naar een formulier met `courseId`, `name`,
`abbreviation`, `description`, `studyLoad` en `organizationId`. Opslaan SHALL dezelfde validatie en upsert-service
gebruiken als REST en CSV-import, met fouten bij het veld, en SHALL een bestaande cursus (zelfde `courseId` en bron)
niet overschrijven. Zonder `Academic.Write` SHALL de knop ontbreken en het formulier geweigerd worden.

#### Scenario: Cursus aanmaken
- **GIVEN** een gebruiker met `Academic.Write`
- **WHEN** de gebruiker "New course" kiest en `courseId` "C100" en `name` "Statistics" invult en opslaat
- **THEN** bestaat er een cursus "Statistics" met `Source` van de beheerschermen en toont de gebruiker de detailpagina van die cursus

#### Scenario: Ongeldige invoer
- **GIVEN** een gebruiker met `Academic.Write`
- **WHEN** de gebruiker opslaat zonder `name`
- **THEN** blijft het formulier open, staat bij het veld `name` een foutmelding en is er geen cursus aangemaakt

#### Scenario: Dubbel courseId
- **GIVEN** een bestaande cursus met `courseId` "C100" uit dezelfde bron
- **WHEN** een gebruiker met `Academic.Write` opnieuw een cursus met `courseId` "C100" opslaat
- **THEN** toont het formulier de foutmelding dat de cursus al bestaat en blijft de bestaande cursus ongewijzigd

#### Scenario: Geen schrijfpermissie
- **GIVEN** een gebruiker met `Academic.Read` maar zonder `Academic.Write`
- **WHEN** de gebruiker de cursuslijst opent en het formulier rechtstreeks probeert te openen
- **THEN** staat er geen knop "New course" en krijgt de gebruiker bij het formulier de pagina "Access denied" met status 403
