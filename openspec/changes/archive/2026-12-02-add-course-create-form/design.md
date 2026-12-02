## Context

Zie proposal.md - Why. De REST-`POST` (`AcademicEndpoints.CreateAsync`) controleert op een dubbel `courseId` en roept dan
`type.UpsertAsync(db, source, fields, ct)` aan; die service valideert en schrijft. CSV-import roept dezelfde `UpsertAsync` aan.

## Goals / Non-Goals

**Goals:** een formulier dat exact dezelfde validatie en dezelfde duplicaatcontrole gebruikt als `POST /api/v1/courses`.

**Non-Goals:** bewerken/verwijderen, andere typen, een generiek formulier voor alle typen.

## Decisions

### D1: Duplicaatcontrole en opslaan naar een gedeelde methode
De logica "controleer duplicaat, dan `UpsertAsync`" zit nu privé in `AcademicEndpoints.CreateAsync`. Die verhuist naar een
`internal` methode op `AcademicType` (of een kleine statische helper in `Application/`) die `Result<UpsertOutcome>` teruggeeft;
het endpoint en het formulier roepen die aan. Zo is er geen gedupliceerde validatie (huisregel 12). Alternatief
(het formulier laat de `PUT`-upsert doen) is verworpen: dat zou een bestaande cursus stilzwijgend overschrijven.

### D2: Veldfouten in het formulier
`Error.Details` (veldnaam naar meldingen, zoals de API ze als ProblemDetails `errors` teruggeeft) wordt per veld naast het
invoerveld getoond met bestaande `Dc*`-formuliercomponenten. Geen nieuwe UI-componenten tenzij `Doctrina.UI` iets mist.

### D3: Bron en route
`Source` is vast "Doctrina" voor records uit de beheerschermen; een configureerbare bron is niet nodig en `ApiSource.For`
hoort bij API-clients. Het formulier staat op `/academic/courses/new`, met `RequirePermission(Academic.Write)` zoals de andere
pagina's in de module. Deze route moet vóór een eventuele `/academic/courses/{id}`-route matchen; de bestaande `List.razor`
routes worden bij de implementatie gecontroleerd.

### D4: Geen migratie
Het datamodel verandert niet.

## Risks / Trade-offs

- Mensen kunnen handmatig aangemaakte cursussen later via de CSV overschrijven? Nee: de bron verschilt ("Doctrina" versus
  de importbron), en records van een andere bron zijn per bestaande regel `Academic.Record.OtherSource`.
- Assumptie: `organizationId` is een `ExternalId` van een bestaande organisatie, net als in REST/CSV; een tekstveld volstaat nu.
