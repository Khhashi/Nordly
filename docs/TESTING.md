# Test Nordly

**[README](../README.md)** | **[Arkitektur](ARCHITECTURE.md)** | **[Utrulling](DEPLOYMENT.md)**

Denne guiden viser hvordan du kjører testene på din maskin. GitHub Actions kjører de samme testene når du åpner en pull request.

## Du trenger

- .NET 10 SDK
- PostgreSQL for database- og nettlesertestene
- PowerShell 7 (`pwsh`) for å installere Chromium til Playwright

## Kjør testene lokalt

Start PostgreSQL og lag en egen testdatabase. Dette gjør du én gang:

```bash
docker compose up -d
docker compose exec postgres createdb -U postgres nordly_test
```

Bygg testprosjektet og installer Chromium:

```bash
dotnet build Nordly.sln
pwsh Nordly.Tests/bin/Debug/net10.0/playwright.ps1 install chromium
```

Kjør testene med testdatabasen:

```bash
NORDLY_TEST_MIGRATION_CONNECTION="Host=localhost;Port=5432;Database=nordly_test;Username=postgres;Password=postgres" \
NORDLY_BROWSER_TEST_CONNECTION="Host=localhost;Port=5432;Database=nordly_test;Username=postgres;Password=postgres" \
dotnet test Nordly.sln
```

## Hva testene sjekker

- **NUnit:** Regler for varer og ordre, handlekurv, frakt, betaling, migreringer og PostgreSQL.
- **Playwright:** Produktsøk, filter, handlekurv, endring av antall, retur fra betaling, fraktkalkulator, kundeservice-lenker og innlogging.

Nettlesertestene gjennomfører ikke en Stripe-betaling. Når du endrer «Kjøp nå» eller «Betal», må du prøve dem for hånd med en Stripe-testnøkkel som starter med `sk_test_`. Innloggingens e-postkode må også prøves for hånd. Det krever en Brevo-nøkkel.

Playwright starter appen i Development-modus og bruker en egen testdatabase. Testene blokkerer eksterne HTTPS-kall. De bruker ikke ekte betalinger, sender ikke e-post og trenger ikke Stripe- eller e-postnøkler.

## Bruk en egen testdatabase

Bruk bare en database som er laget for testing. Bruk aldri produksjonsdatabasen.

- `NORDLY_TEST_MIGRATION_CONNECTION` brukes av PostgreSQL-testene. Hver test får sitt eget midlertidige skjema.
- `NORDLY_BROWSER_TEST_CONNECTION` brukes av Playwright. Den bruker databasens vanlige skjema.

Begge verdiene kan peke på `nordly_test`. PostgreSQL-testene bruker egne skjemaer. Nettlesertestene bruker standardskjemaet.

## GitHub Actions

`.github/workflows/ci.yml` kjører på hver pull request og på `main`. Den kjører NUnit- og nettlesertestene med PostgreSQL 17 og Chromium, sjekker NuGet-pakker og bygger Docker-imaget. Bygget stopper hvis en pakke har en kjent sårbarhet med høy eller kritisk risiko.

`.github/workflows/codeql.yml` ser etter sikkerhetsfeil i C#, JavaScript og workflowene. Dependabot foreslår oppdateringer av NuGet-pakker hver uke og av GitHub Actions hver måned.

Hvis du ikke har satt opp en testdatabase, hoppes database- og nettlesertestene over.
