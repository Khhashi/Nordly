<img src="docs/screenshots/readme/logo.svg" width="72" alt="Logoen til Nordly: en flettet veske på lysegrønn bakgrunn" />

# Nordly

[![Release](https://img.shields.io/github/v/release/Khhashi/Nordly)](https://github.com/Khhashi/Nordly/releases)
[![CI](https://github.com/Khhashi/Nordly/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Khhashi/Nordly/actions/workflows/ci.yml)
[![CodeQL](https://github.com/Khhashi/Nordly/actions/workflows/codeql.yml/badge.svg?branch=main)](https://github.com/Khhashi/Nordly/actions/workflows/codeql.yml)
![.NET 10](https://img.shields.io/badge/.NET_10-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-4169E1?logo=postgresql&logoColor=white)
![Stripe](https://img.shields.io/badge/Stripe-635BFF?logo=stripe&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-2496ED?logo=docker&logoColor=white)

Nettbutikk der du finner varer, legger dem i handlekurven og betaler med Stripe i testmodus. Bygget med .NET 10, Razor Pages og PostgreSQL. Jeg laget den for å lære lagdelt arkitektur og sikre at én betaling gir nøyaktig én ordre.

**[Live demo ↗](https://ordermanager-8ym2.onrender.com)** | **[Arkitektur](docs/ARCHITECTURE.md)** | **[Tester](docs/TESTING.md)** | **[Utrulling](docs/DEPLOYMENT.md)** | **[Bidrag](CONTRIBUTING.md)**

Nordly er en demo. Ingen varer selges eller sendes, så ikke oppgi ekte person- eller kortopplysninger.

## Grensesnitt

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/readme/homepage.jpg" alt="Forsiden til Nordly med flettet veske på lysegrønn bakgrunn" width="100%" /><br />Forside</td>
    <td width="50%"><img src="docs/screenshots/readme/product.jpg" alt="Produktside for Alba keramikk kopp med Legg i handlekurv og Kjøp nå" width="100%" /><br />Produktside</td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/readme/cart.jpg" alt="Handlekurven åpnet i et panel fra siden, med fraktlinje og Alba keramikk kopp" width="100%" /><br />Handlekurv fra siden</td>
    <td width="50%"><img src="docs/screenshots/readme/checkout.jpg" alt="Stripe Checkout med ordreoppsummering" width="100%" /><br />Stripe Checkout</td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/readme/login.jpg" alt="Innlogging med felt for e-postadresse på lysegrønn bakgrunn" width="100%" /><br />Innlogging uten passord</td>
    <td width="50%"><img src="docs/screenshots/readme/orders.jpg" alt="Ordrene dine med bilder av varene, status og totalsum" width="100%" /><br />Egne ordre</td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/readme/delivery.jpg" alt="Levering og retur med fraktkalkulator som viser 79 kr i frakt" width="100%" /><br />Levering og frakt</td>
    <td width="50%"><img src="docs/screenshots/readme/support.jpg" alt="Kundeservice med bilder for levering, ordre og produkter" width="100%" /><br />Kundeservice</td>
  </tr>
</table>

### På mobil

<p align="center">
  <img src="docs/screenshots/readme/mobil-omvisning.gif" width="280" alt="Nordly på mobil: blar på forsiden og i kategoriene, søker etter kopp, filtrerer og sorterer, åpner et produkt, legger to i handlekurven og åpner handlekurven fra siden" />
</p>

Demoen kan bruke litt tid på å starte på kvelder og i helger.

## Funksjoner

**For alle**
- Se, søke i, filtrere og sortere varer
- Åpne handlekurven fra siden og endre antall uten å forlate varene
- Se total med frakt og hvor mye som gjenstår til gratis levering
- Betale med ett trykk fra produktsiden
- Regne ut frakten og finne svar på vanlige spørsmål
- Få ordrebekreftelse på e-post
- Melde seg på og av nyhetsbrevet

**Med innlogging**
- Logge inn med engangskode på e-post, uten passord
- Se egne ordre med bilder, status og sum

## Teknologi

C#, .NET 10, Razor Pages · PostgreSQL, Entity Framework Core · Stripe Checkout · ASP.NET Core Identity · Brevo · NUnit, Playwright · GitHub Actions, CodeQL, Dependabot · Docker, Render, Neon

## Kjør lokalt

Krever .NET 10 SDK og Docker.

### Start butikken

Start databasen og lagre tilkoblingen:

```bash
docker compose up -d
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=nordly;Username=postgres;Password=postgres" --project Nordly.Web
```

Opprett tabellene:

```bash
dotnet tool install --global dotnet-ef --version 10.0.16
ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=nordly;Username=postgres;Password=postgres" dotnet ef database update --project Nordly.Infrastructure --startup-project Nordly.Web
```

Start appen:

```bash
dotnet run --project Nordly.Web
```

### Betaling og e-post

Butikken starter uten disse verdiene, men da er betaling, innlogging og nyhetsbrev av. Legg dem i User Secrets eller miljøvariabler, aldri i repoet.

| Verdi | Brukes til |
|---|---|
| `Stripe:SecretKey` | Betaling. Må være en testnøkkel som starter med `sk_test_` |
| `Stripe:WebhookSecret` | Bekreftelse fra Stripe når en betaling er fullført |
| `Email:BrevoApiKey` og `Email:FromAddress` | Innloggingskoder, nyhetsbrev og ordrebekreftelser |

Utenfor Development må begge Stripe-verdiene være satt.

### Tester

```bash
dotnet test
```

Tester som trenger database eller nettleser, hoppes over uten egen testdatabase. Se [testguiden](docs/TESTING.md) for oppsett. GitHub Actions kjører alle testene på hver pull request.

## Sikkerhet og arkitektur

- **Én betaling, én ordre** – Signert webhook og unik Checkout-ID hindrer doble ordre
- **Bare testbetaling** – Appen avviser Stripe-nøkler som ikke er testnøkler
- **Innlogging uten passord** – Koden lagres som hash, varer i 10 minutter og har grense for forsøk
- **Egne ordre** – Kunden ser bare ordre som hører til den bekreftede e-postadressen
- **Content-Security-Policy** – Nettleseren laster bare egne skript, og butikken kan ikke vises i en ramme
- **Kort lagringstid** – Kontoer, ordre og nyhetsbrevdata slettes etter 30 dager
- **Automatiske sjekker** – CodeQL leter etter sårbarheter i koden, og sårbare pakker stopper i CI

Les mer i [sikkerhetspolicyen](SECURITY.md).

Se [arkitekturdokumentet](docs/ARCHITECTURE.md) for systemdiagrammer, betalingsflyt og designvalg.

## Ressurser

- **[Arkitektur](docs/ARCHITECTURE.md)** – Lagdeling, betalingsflyt og datamodell
- **[Testguide](docs/TESTING.md)** – Lokal kjøring og CI
- **[Utrulling](docs/DEPLOYMENT.md)** – Migreringer og produksjonssetting
- **[Bidragsguide](CONTRIBUTING.md)** – Hvordan bidra til prosjektet
- **[Sikkerhetspolicy](SECURITY.md)** – Rapporter sårbarheter
- **[Endringslogg](CHANGELOG.md)** – Versjonshistorikk
- **[Lisens](LICENSE)** – MIT
- **[Bildekilder](docs/IMAGE-SOURCES.md)** – Produktbilder fra Pexels og skrift
