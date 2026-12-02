# Proposal

## Why

Cursussen (`courses`) kunnen nu alleen via de CSV-import of de REST-API worden aangemaakt; de Academic-beheerschermen
zijn alleen-lezen. Een beheerder die één cursus wil toevoegen moet daarvoor een CSV maken of de API aanroepen.

## What Changes

- De cursuslijst in de Academic-beheerschermen krijgt een knop "New course" voor gebruikers met `Academic.Write`.
- Die knop opent een formulier (`courseId`, `name`, `abbreviation`, `description`, `studyLoad`, `organizationId`) dat een
  cursus aanmaakt via dezelfde validatie en upsert-service als REST en CSV (huisregel 12).
- Validatiefouten uit de service worden bij het betreffende veld getoond; bij succes volgt de detailpagina van de cursus.
- De requirement "De beheerschermen zijn alleen-lezen" wordt versmald: alleen het aanmaken van cursussen mag via de UI.
- Buiten scope: bewerken en verwijderen van cursussen, aanmaken van andere typen (uitvoeringen, personen, enz.),
  een REST-wijziging, en een eigen bron-instelling (de bron is vast, zie design).

## Capabilities

### New Capabilities

### Modified Capabilities
- `academic-admin`: de requirement "De beheerschermen zijn alleen-lezen" laat het aanmaken van een cursus toe voor
  gebruikers met `Academic.Write`; er komt een requirement voor het aanmaakformulier.

## Impact

- `Doctrina.Modules.Academic`: nieuwe Blazor-pagina `CourseCreate.razor` en een knop in `List.razor`; een dunne
  applicatiemethode die `CourseType.UpsertAsync` aanroept (geen nieuwe validatie).
- Geen migraties, geen nieuwe permissies (`Academic.Write` bestaat), geen nieuwe packages.
- Tests: bUnit/integratietests voor het formulier; bestaande scenario "Geen bewerkknoppen" blijft gelden voor andere typen.
