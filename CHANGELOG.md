# Endringslogg

Viktige endringer i Nordly samles her. Formatet bygger på [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), og versjonene følger [semantisk versjonering](https://semver.org/lang/no/).

## [Unreleased]

## [1.0.0] - 2026-12-10

Første versjon med eget versjonsnummer.

### Lagt til
- Nytt design i hvitt og lysegrønt på alle sidene
- Bildefelt for hver kategori på forsiden
- Handlekurv som åpnes fra siden, uten å forlate varene
- Kurvlinje med total, frakt og hvor mye som gjenstår til gratis levering
- «Kjøp nå» på produktsiden
- Nyheter og Tilbud som filtre, også på mobil
- Animasjoner som respekterer innstillingen for mindre bevegelse

### Endret
- Skriften ligger i prosjektet i stedet for å hentes fra Google
- README og dokumentasjonen beskriver det nye designet

### Rettet
- Beløp over tusen vises med norsk tusenskille
- Rabattmerkene regnes ut fra prisene
- Kunden får beskjed når betalingen ikke kan starte
- Raske trykk i handlekurven overskriver ikke hverandre
- Antall i handlekurven kan ikke bli negativt

### Sikkerhet
- Content-Security-Policy og andre sikkerhetshoder er slått på
- CodeQL, Dependabot og kontroll av sårbare pakker

### Drift
- GitHub Actions kjører alle testene og bygger Docker-imaget på hver pull request

[Unreleased]: https://github.com/Khhashi/Nordly/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/Khhashi/Nordly/releases/tag/v1.0.0
