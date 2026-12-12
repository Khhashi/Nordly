# Sett Nordly i drift

**[README](../README.md)** | **[Arkitektur](ARCHITECTURE.md)** | **[Testguide](TESTING.md)**

## Oppdater databasen

Databasemigreringene ligger i `Nordly.Infrastructure/Migrations`. Appen kjører ikke migreringer når den starter. Hvis databasen ikke er oppdatert, stopper appen.

Kjør migreringene før du starter den nye appversjonen.

Den første migreringen legger til tabeller og kolonner som mangler. Den sletter ikke data. Den virker både på en tom database og på en database som ble laget med `EnsureCreated` eller oppstarts-SQL.

## Publiser en ny versjon

1. Kjør [workflowen for produksjonsmigreringer](../.github/workflows/production-migrations.yml) fra `main`.
2. Bekreft migreringen. Legg `NORDLY_PRODUCTION_CONNECTION_STRING` i GitHub-miljøet `production`. Vi anbefaler at noen godkjenner dette steget.
3. Workflowen bygger valgt commit fra `main` og oppdaterer databasen. Den publiserer ikke appen.
4. Når migreringen er ferdig, publiser samme commit i Render.

Ved første oppsett kjører du workflowen mot en tom database. Ikke legg databasetilkoblingen i repoet, byggelogger eller chat.
