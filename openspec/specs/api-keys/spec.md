# api-keys Specification

## Purpose
Persoonlijke API-keys waarmee een ontwikkelaar of script namens zichzelf `/api/v1` aanroept, met hooguit de eigen
permissies en zonder tussenkomst van de IdP-beheerder.

## Requirements

### Requirement: Een gebruiker maakt een API-key aan
Een gebruiker met de permissie `ApiKeys.Manage` SHALL op de pagina "API keys" een key kunnen aanmaken met een verplichte
naam (het doel, maximaal 100 tekens), een vervaldatum en optioneel een subset van de eigen permissies. De vervaldatum
SHALL in de toekomst liggen, standaard 90 dagen vooruit, en maximaal 365 dagen. Doctrina SHALL de key één keer tonen,
daarna alleen een voorvoegsel, en SHALL alleen een hash van de key opslaan. De key SHALL niet in logs voorkomen.

#### Scenario: Key aanmaken
- **GIVEN** een gebruiker met `ApiKeys.Manage` en `Academic.Read`
- **WHEN** de gebruiker een key "Grades script" aanmaakt met de standaard vervaldatum
- **THEN** toont de pagina de volledige key één keer, begint die met "dck_", staat de key in de lijst met voorvoegsel en vervaldatum, en bevat de database alleen een hash

#### Scenario: Onmogelijke vervaldatum
- **GIVEN** een gebruiker met `ApiKeys.Manage`
- **WHEN** de gebruiker een key aanmaakt met een vervaldatum in het verleden of meer dan 365 dagen vooruit
- **THEN** blijft het formulier open met een foutmelding bij de vervaldatum en is er geen key aangemaakt

#### Scenario: Subset van permissies
- **GIVEN** een gebruiker met `ApiKeys.Manage`, `Academic.Read` en `Academic.Write`
- **WHEN** de gebruiker een key aanmaakt met alleen `Academic.Read`, en een andere keer een permissie kiest die de gebruiker zelf niet heeft
- **THEN** krijgt de eerste key alleen `Academic.Read` en wordt de tweede geweigerd met een foutmelding

#### Scenario: Geen permissie
- **GIVEN** een ingelogde gebruiker zonder `ApiKeys.Manage`
- **WHEN** de gebruiker de pagina "API keys" opent
- **THEN** krijgt de gebruiker de pagina "Access denied" met status 403

### Requirement: De key is makkelijk te kopiëren en de pagina te vinden
De pagina "API keys" SHALL een nieuwe key direct onder het formulier tonen, met een knop die hem naar het klembord
kopieert. Het hoofdmenu SHALL onder "My profile" een item "API keys" tonen aan wie `ApiKeys.Manage` heeft.

#### Scenario: Key kopiëren
- **GIVEN** een gebruiker met `ApiKeys.Manage` die net een key heeft aangemaakt
- **WHEN** de gebruiker op "Copy key" klikt, direct onder het formulier
- **THEN** staat de volledige key op het klembord en toont de knop "Copied"

#### Scenario: Menu-item
- **GIVEN** een ingelogde gebruiker met `ApiKeys.Manage` en een zonder
- **WHEN** zij het hoofdmenu bekijken
- **THEN** ziet alleen de eerste het item "API keys", direct onder "My profile"

### Requirement: Een key werkt namens de maker met beperkte permissies
Een geldige key SHALL op `/api/v1` een beller opleveren met de identiteit van de maker (`sub`, naam, `personId`) en met
de permissies die de maker bij het aanmaken had, beperkt tot de gekozen subset. Een key SHALL nooit meer permissies geven
dan de maker op het moment van aanmaken had, en SHALL zelf geen keys kunnen aanmaken of intrekken.

#### Scenario: Key met leesrechten
- **GIVEN** een key met alleen `Academic.Read` van een gebruiker die ook `Academic.Write` heeft
- **WHEN** een client `GET /api/v1/courses` en `POST /api/v1/courses` aanroept met die key
- **THEN** is het antwoord op de `GET` 200 en op de `POST` 403 met foutcode `Auth.Forbidden`

#### Scenario: Onbekende key
- **WHEN** een client `/api/v1/courses` aanroept met een bearer-token "dck_onbekend"
- **THEN** is het antwoord 401

### Requirement: Een key kan verlopen of worden ingetrokken
Een verlopen of ingetrokken key SHALL op `/api/v1` een 401 geven. De maker SHALL een eigen key kunnen intrekken, waarna
de key onmiddellijk niet meer werkt. Een gebruiker SHALL alleen zijn eigen keys zien en intrekken.

#### Scenario: Ingetrokken key
- **GIVEN** een werkende key van een gebruiker
- **WHEN** de gebruiker de key intrekt en de key daarna opnieuw gebruikt
- **THEN** is het antwoord 401 en staat de key als "Revoked" in de lijst

#### Scenario: Verlopen key
- **GIVEN** een key waarvan de vervaldatum is verstreken
- **WHEN** een client de key gebruikt
- **THEN** is het antwoord 401

#### Scenario: Alleen eigen keys
- **GIVEN** twee gebruikers met `ApiKeys.Manage`, elk met een key
- **WHEN** de ene gebruiker de pagina "API keys" opent en probeert de key van de ander in te trekken
- **THEN** ziet de gebruiker alleen de eigen key en is het intrekken van de andere key niet mogelijk
