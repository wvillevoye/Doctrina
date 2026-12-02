## 1. Gedeelde aanmaaklogica

- [x] 1.1 Verplaats "duplicaatcontrole + `UpsertAsync`" uit `AcademicEndpoints.CreateAsync` naar een `internal` methode in `Doctrina.Modules.Academic/Application` die `Result<UpsertOutcome>` geeft; laat het endpoint die aanroepen
- [x] 1.2 Bestaande API-tests (`ApiTests`, `ApiInputTests`) blijven groen

## 2. Formulier

- [x] 2.1 `Components/Pages/CourseCreate.razor` op `/academic/courses/new` met velden `courseId`, `name`, `abbreviation`, `description`, `studyLoad`, `organizationId`, `Academic.Write` vereist, `Source` "Doctrina"
- [x] 2.2 Veldfouten uit `Error.Details` bij het veld tonen; bij succes navigeren naar de detailpagina
- [x] 2.3 Knop "New course" in `List.razor` voor cursussen, alleen zichtbaar met `Academic.Write`
- [x] 2.4 Alle UI-teksten in het Engels; alleen `Doctrina.UI`-componenten en `--dc-*`-tokens

## 3. Tests

- [x] 3.1 `BeheerTests`: `Beheerders kunnen een cursus aanmaken` / `Cursus aanmaken`
- [x] 3.2 Idem: `Ongeldige invoer`
- [x] 3.3 Idem: `Dubbel courseId`
- [x] 3.4 Idem: `Geen schrijfpermissie` (knop afwezig, 403 op `/academic/courses/new`)
- [x] 3.5 `De beheerschermen zijn alleen-lezen` / `Geen bewerkknoppen` aanpassen: persoon- en cursusdetail

## 4. Afronden

- [x] 4.1 `openspec validate add-course-create-form --strict`, `dotnet build` en `dotnet test` zonder warnings
