# Sikkerhetspolicy

## Melde fra om en sårbarhet

Ikke legg detaljer om sårbarheten i en offentlig issue.

1. Bruk **Report a vulnerability** under [Security](https://github.com/Khhashi/Nordly/security), hvis valget er tilgjengelig.
2. Ellers kan du åpne en issue der du ber om privat kontakt, uten å beskrive sårbarheten.

Ta med hva som kan skje, hvordan det gjenskapes og eventuelt forslag til løsning.

## Slik er appen sikret

### Betaling
- Kortopplysninger skrives inn hos Stripe og er aldri innom Nordly
- Appen starter ikke med Stripe-nøkler som ikke er testnøkler
- Webhooks godtas bare med gyldig signatur fra Stripe
- Priser og frakt regnes ut på serveren
- En unik indeks på Checkout-ID hindrer at én betaling gir flere ordre

### Innlogging og tilgang
- Kunden logger inn med engangskode på e-post. Appen lagrer ingen passord
- Koden lagres som hash, varer i 10 minutter og tåler høyst fem forsøk
- Høyst 10 innloggingsforespørsler per IP-adresse på 15 minutter
- Kunden ser bare ordre som hører til den bekreftede e-postadressen

### Data
- Kontoer, ordre og nyhetsbrevdata slettes når de er eldre enn 30 dager
- Handlekurven utløper etter to timer uten aktivitet
- Nyhetsbrev krever aktivt samtykke, og avmeldingslenken er beskyttet

### Nettleser og nettverk
- `Content-Security-Policy` tillater bare Nordlys egne skript, og butikken kan ikke vises i en ramme
- `X-Content-Type-Options: nosniff`, `Referrer-Policy` og `Strict-Transport-Security`
- Skjemaer er beskyttet mot forfalskede forespørsler (CSRF)
- Sesjonscookien kan ikke leses av JavaScript

### Avhengigheter
- CI stopper ved NuGet-pakker med kjente sårbarheter av høy eller kritisk alvorlighet
- CodeQL leter etter sårbarheter i koden på hver pull request og hver uke
- Dependabot foreslår oppdateringer av pakker hver uke
- Actions i CI og CodeQL er låst til en bestemt commit

### Docker
- Appen kjører som en vanlig bruker, ikke administrator
- `.env`-filer er utelatt fra imaget

## Eksterne tjenester

| Tjeneste | Brukes til | Får se |
|---|---|---|
| Stripe | Betaling i testmodus | Varer, navn, e-post, telefon, adresse og kortopplysninger |
| Brevo | Ordrebekreftelser, innloggingskoder og nyhetsbrev | E-postadressen og innholdet i e-posten |
| Render og Neon | Drift og database | Appens data |

## Før produksjon

- Sett `Stripe:SecretKey` og `Stripe:WebhookSecret`. Appen starter ikke uten dem
- Legg hemmeligheter i miljøvariabler, aldri i repoet
- Kjør databasemigreringene først. Se [utrullingsguiden](docs/DEPLOYMENT.md)

## Versjoner

| Versjon | Status |
|---|---|
| 1.x | Får sikkerhetsoppdateringer |
