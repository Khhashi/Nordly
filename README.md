<img src="docs/screenshots/readme/logo.svg" width="72" alt="Nordly-logo med en flettet veske på lys grønn bakgrunn" />

# Nordly

[![Release](https://img.shields.io/github/v/release/Khhashi/Nordly)](https://github.com/Khhashi/Nordly/releases)
[![CI](https://github.com/Khhashi/Nordly/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Khhashi/Nordly/actions/workflows/ci.yml)
[![CodeQL](https://github.com/Khhashi/Nordly/actions/workflows/codeql.yml/badge.svg?branch=main)](https://github.com/Khhashi/Nordly/actions/workflows/codeql.yml)
![.NET 10](https://img.shields.io/badge/.NET_10-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-4169E1?logo=postgresql&logoColor=white)
![Stripe](https://img.shields.io/badge/Stripe-635BFF?logo=stripe&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-2496ED?logo=docker&logoColor=white)

Nordly er en nettbutikkdemo. Du kan finne varer, legge dem i handlekurven og betale med Stripe i testmodus. Butikken er laget med .NET 10, Razor Pages og PostgreSQL. Prosjektet viser hvordan appen er delt inn i mindre deler, og hvordan vi passer på at én betaling bare gir én ordre.

**[Live demo ↗](https://ordermanager-8ym2.onrender.com)** | **[Arkitektur](docs/ARCHITECTURE.md)** | **[Tester](docs/TESTING.md)** | **[Utrulling](docs/DEPLOYMENT.md)** | **[Bidrag](CONTRIBUTING.md)**

Dette er bare en demo. Ingen varer selges eller sendes. Ikke bruk ekte person- eller kortopplysninger.

## Se butikken

Forhåndsvisningen på nett viser en kort video. Klikk på den for å åpne hele videoen. Mobilbildet åpner butikken i nettleseren.

<table>
  <tr><th width="50%">Nett</th><th width="50%">Mobil</th></tr>
  <tr>
    <td align="center"><a href="https://github.com/Khhashi/Nordly/raw/refs/heads/main/docs/screenshots/readme/nett-omvisning.mp4"><img src="docs/screenshots/readme/nett-omvisning-preview.gif" alt="Nordly vist på en stor skjerm" width="100%" /></a></td>
    <td align="center"><a href="https://ordermanager-8ym2.onrender.com"><img src="docs/screenshots/readme/mobil-omvisning.gif" alt="Nordly vist på mobil" width="240" /></a></td>
  </tr>
</table>

Demoen kan bruke litt tid på å starte, særlig om kvelden og i helgene.

## Dette kan du gjøre

**Uten innlogging**
- Se, søke etter, filtrere og sortere varer.
- Åpne handlekurven fra siden og endre antall.
- Søke og filtrere hele vareutvalget i handlekurven.
- Se pris, frakt og hvor mye som mangler for å få fri frakt.
- Gå rett til betaling fra en vare eller handlekurven.
- Bruke fraktkalkulatoren og lese vanlige spørsmål.
- Få ordrebekreftelse på e-post.
- Melde deg på eller av nyhetsbrevet.

**Med innlogging**
- Logge inn med en engangskode på e-post. Du trenger ikke passord.
- Se dine egne ordre, med bilder, status og totalpris.

## Teknologi

C#, .NET 10 og Razor Pages · PostgreSQL og Entity Framework Core · Stripe Checkout · ASP.NET Core Identity · Brevo · NUnit og Playwright · GitHub Actions, CodeQL og Dependabot · Docker, Render og Neon

## Kjør Nordly på din maskin

Du trenger .NET 10 SDK og Docker.

### Start butikken

Start databasen og lagre tilkoblingen:

```bash
docker compose up -d
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=nordly;Username=postgres;Password=postgres" --project Nordly.Web
```

Lag databasetabellene:

```bash
dotnet tool install --global dotnet-ef --version 10.0.16
ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=nordly;Username=postgres;Password=postgres" dotnet ef database update --project Nordly.Infrastructure --startup-project Nordly.Web
```

Start appen:

```bash
dotnet run --project Nordly.Web
```

### Betaling og e-post

Appen starter også uten disse verdiene, men da virker ikke betaling, innlogging eller nyhetsbrev. Lagre dem i User Secrets eller miljøvariabler. Ikke legg dem i GitHub-repoet.

| Verdi | Bruk |
|---|---|
| `Stripe:SecretKey` | Betaling. Bruk bare en testnøkkel som starter med `sk_test_`. |
| `Stripe:WebhookSecret` | Sjekker at betalingsbekreftelsen kommer fra Stripe. |
| `Email:BrevoApiKey` og `Email:FromAddress` | Sender innloggingskoder, nyhetsbrev og ordrebekreftelser. |

I produksjon må begge Stripe-verdiene være satt.

### Kjør testene

```bash
dotnet test
```

Tester som trenger database eller nettleser, kjøres bare når du har satt opp en egen testdatabase. Se [testguiden](docs/TESTING.md). GitHub Actions kjører testene på hver pull request.

## Sikkerhet

- Stripe godtar bare testbetalinger.
- Stripe sender en signert bekreftelse. En unik ID hindrer at samme betaling lager flere ordre.
- Innlogging skjer med en kode som lagres som hash. Koden varer i 10 minutter, og antall forsøk er begrenset.
- Kunden kan bare se ordre som hører til den bekreftede e-postadressen.
- Nettleseren får bare laste inn butikkens egne skript. Andre nettsteder kan ikke vise butikken i en ramme.
- Kontoer, ordre og nyhetsbrevdata slettes etter 30 dager.
- CodeQL ser etter sikkerhetsfeil. CI stopper hvis den finner sårbare pakker.

Se [sikkerhetspolicyen](SECURITY.md) for flere detaljer.

## Dokumentasjon

- [Arkitektur](docs/ARCHITECTURE.md): hvordan delene i appen henger sammen
- [Testguide](docs/TESTING.md): hvordan du kjører testene
- [Utrulling](docs/DEPLOYMENT.md): hvordan du oppdaterer databasen og setter appen i drift
- [Bidra til Nordly](CONTRIBUTING.md)
- [Retningslinjer for god oppførsel](CODE_OF_CONDUCT.md)
- [Sikkerhetspolicy](SECURITY.md)
- [Endringslogg](CHANGELOG.md)
- [MIT-lisens på norsk](LICENSE) ([engelsk original](LICENSE.en.md))
- [Bildekilder](docs/IMAGE-SOURCES.md): produktbilder og skrifttype
