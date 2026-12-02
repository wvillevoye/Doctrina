## ADDED Requirements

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
