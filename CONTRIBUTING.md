# Bidra til Nordly

Takk for at du vil bidra. Slik kommer du i gang.

## Kom i gang

1. Lag en fork av repoet på GitHub.
2. Klon din egen fork:

   ```bash
   git clone https://github.com/DITT-BRUKERNAVN/Nordly.git
   cd Nordly
   ```

3. Følg [veiledningen for å kjøre appen lokalt](README.md#kjør-nordly-på-din-maskin).

## Slik jobber du

1. Finn en issue som beskriver oppgaven, eller lag en ny.
2. Lag en egen gren:

   ```bash
   git checkout -b feature/kort-beskrivelse
   ```

3. Gjør endringen. Legg til tester for ny funksjonalitet.
4. Kjør testene med `dotnet test`. Se [testguiden](docs/TESTING.md) for oppsett av database og nettlesertester.
5. Åpne en pull request som viser til issuen.

## Pull requests

- Hold hver pull request til én issue når det passer.
- Hold endringen liten, helst under 300 linjer.
- Skriv hva du endret og hvorfor.
- Oppdater dokumentasjonen når det trengs.
- Sørg for at GitHub Actions-sjekkene består.

## Kode

- Regler for ordre og frakt hører hjemme i `Nordly.Domain`. Denne delen skal ikke bruke database eller nettverk.
- Farger og hjørner settes i `base.css`.
- Handlekurv og betaling skal virke uten JavaScript.
- Slå av animasjoner for brukere som har valgt mindre bevegelse.
- Kommenter bare kode som trenger ekstra forklaring.

## Commit-meldinger

Skriv korte meldinger på norsk som forklarer endringen:

```
Legg til Kjøp nå på produktsiden
Hindre negativt antall i handlekurven
```

## Feil og forslag

Søk etter en eksisterende issue før du lager en ny. Skriv hva som skjedde, hva du ventet skulle skje og hvordan feilen kan gjenskapes.

Meld sikkerhetsfeil etter [sikkerhetspolicyen](SECURITY.md). Ikke legg slike detaljer i en offentlig issue.
