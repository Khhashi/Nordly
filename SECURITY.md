# Sikkerhet

## Meld fra om en sikkerhetsfeil

Ikke legg detaljer om feilen i en offentlig issue.

1. Hvis du kan, bruk **Report a vulnerability** under [Security](https://github.com/Khhashi/Nordly/security).
2. Hvis valget ikke vises, opprett en issue og be om privat kontakt. Ikke beskriv feilen der.

Fortell hva som kan skje, hvordan feilen kan gjenskapes, og gjerne hvordan den kan løses.

## Slik beskytter Nordly appen

### Betaling
- Kunden skriver inn kortopplysninger hos Stripe. Nordly får dem aldri.
- Appen godtar bare Stripe-testnøkler.
- Stripe-bekreftelser godtas bare når signaturen er gyldig.
- Serveren regner ut pris og frakt.
- En unik Checkout-ID hindrer at samme betaling lager flere ordre.

### Innlogging og tilgang
- Kunden logger inn med en kode på e-post. Appen lagrer ikke passord.
- Koden lagres som hash, varer i 10 minutter og kan prøves høyst fem ganger.
- Fra én IP-adresse kan det gjøres høyst 10 innloggingsforsøk på 15 minutter.
- Kunden kan bare se ordre som hører til den bekreftede e-postadressen.

### Data
- Kontoer, ordre og nyhetsbrevdata slettes når de er eldre enn 30 dager.
- Handlekurven utløper etter to timer uten aktivitet.
- Nyhetsbrev krever samtykke. Avmeldingslenken er beskyttet.

### Nettleser og nettverk
- `Content-Security-Policy` tillater bare Nordlys egne skript. Andre nettsteder kan ikke vise butikken i en ramme.
- Appen bruker også `X-Content-Type-Options: nosniff`, `Referrer-Policy` og `Strict-Transport-Security`.
- Skjemaene er beskyttet mot falske forespørsler (CSRF).
- JavaScript kan ikke lese sesjons-cookien.

### Pakker og bygging
- CI stopper hvis NuGet finner kjente pakker med høy eller kritisk risiko.
- CodeQL leter etter sikkerhetsfeil ved hver pull request og hver uke.
- Dependabot foreslår pakkeoppdateringer hver uke.
- GitHub Actions bruker faste versjoner.

### Docker
- Appen kjører som en vanlig bruker, ikke som administrator.
- `.env`-filer er ikke med i Docker-imaget.

## Tjenester som brukes

| Tjeneste | Bruk | Hvilke data tjenesten får |
|---|---|---|
| Stripe | Betaling i testmodus | Varer, navn, e-post, telefon, adresse og kortopplysninger |
| Brevo | Ordrebekreftelser, innloggingskoder og nyhetsbrev | E-postadresse og innhold i e-posten |
| Render og Neon | Drift og database | Appens data |

## Før produksjon

- Sett `Stripe:SecretKey` og `Stripe:WebhookSecret`. Appen starter ikke uten dem.
- Legg hemmeligheter i miljøvariabler, aldri i repoet.
- Kjør databasemigreringene før du starter ny appversjon. Se [utrullingsguiden](docs/DEPLOYMENT.md).

## Versjoner

| Versjon | Status |
|---|---|
| 1.x | Får sikkerhetsoppdateringer |
