## Context

Zie proposal.md - Why. `ApiDocumentation.AddDoctrinaOpenApi` zet het `Bearer`-schema; `MapDoctrinaApiDocumentation` mapt
`MapOpenApi` en `MapScalarApiReference`. Keycloak draait lokaal op `http://localhost:8080/realms/doctrina`; de client
`doctrina-sis-sync` heeft client credentials aan.

## Goals / Non-Goals

**Goals:** "Authorize" in Scalar werkt zonder handmatig token in Development.
**Non-Goals:** een gebruikersflow, andere clients, wijzigingen aan de authenticatie van de API.

## Decisions

### D1: OAuth2-schema erbij, Bearer blijft
Een tweede schema `OAuth2` (`OpenApiOAuthFlows.ClientCredentials` met `TokenUrl`) wordt in dezelfde document-transformer
gezet, alleen als `Api:Documentation:TokenUrl` is ingesteld. De operation-transformer voegt twee losse
`OpenApiSecurityRequirement`s toe (Bearer óf OAuth2). Alternatief (Bearer vervangen) is verworpen: externe tools en
bestaande documentatie gaan uit van Bearer.

### D2: Voorinvullen via Scalar-opties
`MapScalarApiReference` krijgt `options.AddPreferredSecuritySchemes("OAuth2").AddClientCredentialsFlow("OAuth2", flow => ...)`
met client-id en secret, alleen als de omgeving Development is. Precieze API-namen worden bij het bouwen gecontroleerd
tegen de geïnstalleerde `Scalar.AspNetCore`-versie.

### D3: Secret volgens huisregels
Het secret staat niet in `appsettings.Development.json` maar in `appsettings.Secrets.json`
(`Api:Documentation:ClientSecret`); het voorbeeld komt in `appsettings.Secrets.example.json`. `TokenUrl` en `ClientId`
zijn geen geheimen en staan in `appsettings.Development.json`. Zonder secret toont Scalar het veld leeg.

## Risks / Trade-offs

- `/scalar` is anoniem; in Development staat het secret dus in de pagina voor iedereen die erbij kan. Dat is
  acceptabel voor het lokale demo-secret van de dev-realm, en daarom wordt het buiten Development nooit meegegeven.
- Assumptie: de dev-realm gebruikt alleen `doctrina-sis-sync`; andere clients vul je zelf in Scalar in.
