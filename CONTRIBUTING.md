# Bidra til Nordly

Takk for at du vil bidra! Her er det du trenger for å komme i gang.

## Kom i gang

1. Lag en fork av repoet på GitHub.
2. Klon din egen fork:

   ```bash
   git clone https://github.com/DITT-BRUKERNAVN/Nordly.git
   cd Nordly
   ```

3. Følg [Kjør lokalt](README.md#kjør-lokalt) i README.

## Slik jobber vi

1. Finn eller opprett en issue som beskriver hva som skal endres.
2. Lag en egen gren:

   ```bash
   git checkout -b feature/kort-beskrivelse
   ```

3. Gjør endringen, og legg til tester for ny funksjonalitet.
4. Kjør testene. Se [testguiden](docs/TESTING.md) for testdatabase og nettleser:

   ```bash
   dotnet test
   ```

5. Åpne en pull request som lukker issuen.

## Pull requests

- Én issue per pull request
- Hold endringen liten, helst under 300 linjer
- Skriv hva som er endret og hvorfor
- Oppdater dokumentasjonen når noe endrer seg
- Alle sjekkene i GitHub Actions må være grønne

## Kode

- Forretningsregler hører hjemme i `Nordly.Domain`, uten database eller nettverk
- Farger og hjørner settes som variabler i `base.css`
- Handlekurv og betaling skal virke uten JavaScript
- Animasjoner skal være av for brukere som har valgt redusert bevegelse
- Forklar det som ikke er opplagt, ikke det koden allerede sier

## Commits

Skriv korte meldinger på norsk som sier hva endringen gjør:

```
Legg til Kjøp nå på produktsiden
Hindre negativt antall i handlekurven
```

## Feil og forslag

Sjekk om det finnes en issue fra før. Ta med hva som skjedde, hva du ventet og hvordan feilen gjenskapes. Sårbarheter meldes etter [sikkerhetspolicyen](SECURITY.md), ikke i en offentlig issue.
