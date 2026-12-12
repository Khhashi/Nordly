# Hvordan Nordly er bygget

Dette dokumentet viser appens deler og hvordan de jobber sammen. Det tar også for seg betaling, data, tester og ting som fortsatt mangler.

**[README](../README.md)** | **[Testguide](TESTING.md)** | **[Utrulling](DEPLOYMENT.md)**

## 1. Hva appen skal løse

Nordly er en nettbutikk der kunden legger varer i handlekurven, betaler med Stripe og får en ordrebekreftelse på e-post.

**Mål**
- Én betaling skal alltid gi nøyaktig én ordre, også om kunden lukker nettleseren etter betaling.
- Forretningsreglene (ordre, frakt) skal kunne testes uten database eller nettverk.
- Systemet skal kunne driftes gratis.

**Utenfor omfang**
- Ekte betaling. Stripe kjører i testmodus.
- Admin-panel og lagerstyring.

## 2. Dette skal appen kunne gjøre

| Type | Krav |
|---|---|
| Funksjonelt | Kunden kan legge varer i handlekurven (maks 10 per produkt) og betale |
| Funksjonelt | Betalt ordre lagres med kunde, adresse, varer og frakt |
| Funksjonelt | Kunden får ordrebekreftelse på e-post |
| Funksjonelt | Kunden kan logge inn med en e-postkode og se ordre knyttet til verifisert e-post |
| Funksjonelt | Fri frakt fra 800 kr, ellers 79 kr |
| Funksjonelt | Kunden ser total med frakt og beløpet som gjenstår til fri frakt mens hen handler |
| Funksjonelt | Kunden kan åpne hele produktutvalget i sidekurven og søke eller filtrere på kategori uten å forlate siden |
| Funksjonelt | Kunden kan gå rett til betaling fra produktsiden og fra kurvlinjen |
| Funksjonelt | Kunden kan melde seg på nyhetsbrev med dokumentert samtykke og får én velkomst-e-post med avmeldingslenke |
| Funksjonelt | Avmelding krever bekreftelse, og en tidligere avmeldt kunde kan melde seg på igjen med nytt samtykke |
| Teknisk krav | Samme betaling skal aldri lage mer enn én ordre |
| Teknisk krav | Ingen hemmeligheter i koden, kun miljøvariabler |
| Teknisk krav | Webhooks fra Stripe må være signert og verifisert |
| Teknisk krav | Nettleseren får bare laste skript og stilark fra Nordly, og butikken kan ikke vises i en ramme på andre nettsteder |
| Teknisk krav | `/health` viser om appen når databasen, og `/ping` svarer uten å røre databasen |
| Teknisk krav | Containeren kjører uten root, og Docker-imaget bygges i CI |
| Teknisk krav | Handlekurv og betaling virker uten JavaScript, og animasjoner følger brukerens valg om redusert bevegelse |
| Teknisk krav | Nøklene som krypterer cookies og skjemaer overlever omstart |

## 3. Appen og tjenestene rundt den

```mermaid
flowchart LR
    Kunde([Kunde]) -->|nettleser| Nordly[Nordly<br/>ASP.NET Core]
    Nordly -->|Checkout Session| Stripe[(Stripe<br/>testmodus)]
    Stripe -->|signert webhook| Nordly
    Nordly -->|EF Core| DB[(PostgreSQL<br/>Neon)]
    Nordly -->|HTTPS-API| Mail[Brevo]
    Cron[cron-job.org] -->|GET /ping| Nordly
```

## 4. Delene i appen

```mermaid
flowchart TB
    subgraph Web[Nordly.Web]
        Pages[Razor Pages]
        Cart[Cart<br/>handlekurv i sesjonen]
        Summary[CartSummary<br/>tekst til kurvlinjen]
        Account[Account/Login og Index]
        Login[PasswordlessLoginService]
        LoginEmail[PasswordlessLoginEmailSender]
        Webhook[Stripe webhook]
        Processor[CheckoutOrderProcessor]
        Email[OrderConfirmationEmailSender]
        Newsletter[Nyhetsbrev<br/>påmelding og avmelding]
    end
    subgraph Domain[Nordly.Domain]
        Entities[Order, OrderLine, Product]
        Services[OrderService, ShippingPolicy]
        IRepo[IOrderRepository]
    end
    subgraph Infra[Nordly.Infrastructure]
        Repo[OrderRepository]
        Ctx[OrderDbContext<br/>også DataProtection-nøkler]
        Identity[ASP.NET Core Identity]
    end
    Pages --> Cart
    Pages --> Summary
    Summary --> Cart
    Summary --> Services
    Account --> Login
    Login --> Identity
    Login --> LoginEmail
    LoginEmail --> Brevo[Brevo]
    Account --> Services
    Pages --> Processor
    Pages --> Newsletter
    Webhook --> Processor
    Processor --> Services
    Processor --> Email
    Services --> Entities
    Services --> IRepo
    Repo -.implementerer.-> IRepo
    Repo --> Ctx
    Identity --> Ctx
```

| Lag | Ansvar | Avhenger av |
|---|---|---|
| **Domain** | Entiteter, forretningsregler og grensesnitt | Ingenting |
| **Infrastructure** | Databasetilgang med EF Core og PostgreSQL | Domain |
| **Web** | Sider, handlekurv, webhook, Stripe, e-post og oppsett | Domain og Infrastructure |

Domain kjenner ikke til database, Stripe eller ASP.NET. Derfor kan reglene testes isolert. For eksempel validerer `Order` at antall er større enn null, og `ShippingPolicy` regner ut frakt.

### Grensesnittet

Sidene lages på serveren med Razor Pages. `wwwroot/js/site.js` legger på søk, filtrering, kurvpanel, fraktkalkulator og animasjoner. Kalkulatoren får grensen og prisen fra `ShippingPolicy`, så den følger det kunden faktisk betaler. `_InfoNav.cshtml` er den felles menyen på informasjonssidene. Det finnes ikke noe byggesteg for CSS eller JavaScript.

| Fil i `wwwroot/css` | Innhold |
|---|---|
| `base.css` | Skrift, fargevariabler, meny, bunn, knapper og meldinger |
| `storefront.css` | Forside, kategorifelt, katalog og varekort |
| `product.css` | Produktside |
| `cart.css` | Handlekurv, kurvpanel og kurvlinje |
| `content.css` | Informasjonssider, innlogging, egne ordre, kvittering og feilside |
| `motion.css` | Animasjoner, bak `prefers-reduced-motion` |

Farger og hjørner settes bare som variabler øverst i `base.css`.

`CartSummary` regner ut antall, total med frakt og fremdrift mot fri frakt. Den brukes både når siden lages og i JSON-svaret når en vare legges i kurven, så tallene er like begge steder. Kurvpanelet henter innholdet fra `/Cart`. Når kunden velger «Se alle produkter», viser `site.js` hele sortimentet i samme panel. Søkefeltet filtrerer på navn, kategori og beskrivelse, og kategorifilteret virker sammen med søket. Etter at en vare legges til, lastes kurvinnholdet på nytt mens søket, kategorien og den åpne produktlisten beholdes. Dette utvidede produktutvalget krever JavaScript; den vanlige handlekurvsiden på `/Cart` er fortsatt tilgjengelig uten JavaScript.

## 5. Slik går en betaling

Betalingen kan startes fra handlekurven, kurvpanelet, kurvlinjen og «Kjøp nå». Alle bruker `OnPostCheckout` på `/Cart`. «Kjøp nå» legger varen i kurven først og sender kunden videre med 307, slik at forespørselen fortsatt er en POST. Varer som allerede ligger i kurven, blir med i betalingen. Kan ikke Stripe starte, får kunden beskjed i handlekurven.

Kunden kan komme tilbake til Success-siden, og Stripe sender i tillegg en webhook. Begge veiene kan komme i hvilken som helst rekkefølge, eller samtidig. Derfor går begge gjennom samme `CheckoutOrderProcessor`.

```mermaid
sequenceDiagram
    actor Kunde
    participant Web as Nordly.Web
    participant Stripe
    participant P as CheckoutOrderProcessor
    participant DB as PostgreSQL
    participant Mail as Brevo

    Kunde->>Web: Gå til kassen
    Web->>Stripe: Opprett Checkout Session (varer i metadata)
    Stripe-->>Kunde: Betalingsside
    Kunde->>Stripe: Betaler
    par Kunden kommer tilbake
        Stripe-->>Kunde: Redirect til /Checkout/Success
        Kunde->>Web: session_id
        Web->>P: ProcessPaidSessionAsync
    and Stripe varsler serveren
        Stripe->>Web: Webhook (signert)
        Web->>P: ProcessPaidSessionAsync
    end
    P->>DB: Finnes ordre med denne session ID?
    alt Finnes allerede
        P-->>Web: Returner eksisterende ordre
    else Ny
        P->>DB: Lagre ordre
        P->>Mail: Send ordrebekreftelse
    end
```

**Slik sikres nøyaktig én ordre**
1. Processor ignorerer sesjoner som ikke har status `paid`.
2. Den slår opp ordren på `StripeCheckoutSessionId` først.
3. Databasen har en unik indeks på `StripeCheckoutSessionId`. Om to forespørsler lagrer samtidig, feiler den ene.
4. Den som feiler fanger `DbUpdateException` og henter ordren den andre lagret. Finnes det ingen ordre, er det en ekte databasefeil. Da kastes feilen videre, webhooken svarer 500, og Stripe prøver på nytt.
5. E-post sendes bare av den som faktisk opprettet ordren.

Webhooken håndterer `checkout.session.completed` og `checkout.session.async_payment_succeeded`.
Fordi Nordly er en demo, avviser appen Stripe-hemmeligheter uten `sk_test_`-prefiks i alle miljøer. Utenfor Development må både testnøkkel og webhook-hemmelighet være konfigurert.

## 6. Innlogging uten passord og kundens ordre

Kunden ber om en innloggingskode ved å oppgi e-postadressen sin. `PasswordlessLoginService` normaliserer adressen, lagrer en hashet engangskode i `PasswordlessLoginChallenges` og sender koden gjennom Brevo sitt API. Koden utløper etter 10 minutter, kan sendes på nytt etter ett minutt og godtas maksimalt fem ganger. En IP-basert rate-limit-policy tillater opptil 10 forespørsler per 15 minutter. En bakgrunnstjeneste rydder utløpte utfordringer omtrent hver time.

Kontoen opprettes eller bekreftes først etter at koden er godkjent. ASP.NET Core Identity håndterer kontoen, og innloggingen bruker en ikke-persistent applikasjonscookie. Min konto-siden krever autentisering og viser bare ordre som matcher kontoens bekreftede e-postadresse. Tidligere gjestekjøp med samme e-post kan derfor vises; kjøp krever fortsatt ikke at kunden har konto.

```mermaid
sequenceDiagram
    actor Kunde
    participant Web as Account/Login
    participant DB as PostgreSQL
    participant Mail as Brevo
    participant Identity as ASP.NET Core Identity
    participant Orders as OrderService

    Kunde->>Web: Ber om kode med e-postadresse
    Web->>DB: Lagre hash, utløp og feilteller
    Web->>Mail: Send engangskode
    Mail-->>Kunde: Kode
    Kunde->>Web: Send kode
    Web->>DB: Kontroller kode og slett utfordring
    Web->>Identity: Opprett/bekreft konto og logg inn
    Kunde->>Orders: Åpne Min konto
    Orders->>DB: Hent ordre for bekreftet e-post
    DB-->>Kunde: Kundens ordre
```

## 7. Data som lagres

```mermaid
erDiagram
    ORDER ||--|{ ORDER_LINE : har
    PRODUCT ||--o{ ORDER_LINE : "finnes i"
    ORDER {
        guid Id
        datetime CreatedAt
        string PaymentStatus
        string CustomerName
        string CustomerEmail
        string ShippingAddress
        decimal ShippingCost
        string StripeCheckoutSessionId "unik"
        string StripePaymentIntentId
    }
    ORDER_LINE {
        guid Id
        guid OrderId
        guid ProductId
        int Quantity
    }
    PRODUCT {
        guid Id
        string Name
        decimal Price
    }
    NEWSLETTER_SUBSCRIBER {
        guid Id
        string Email "unik"
        datetime SubscribedAt
        bool IsSubscribed
        datetime ConsentGivenAt
        string ConsentText
        datetime UnsubscribedAt
        guid UnsubscribeVersion
    }
    DATA_PROTECTION_KEY {
        int Id
        string FriendlyName
        string Xml
    }
    AspNetUsers {
        string Id
        string Email
        bool EmailConfirmed
    }
    PasswordlessLoginChallenges {
        string NormalizedEmail "primærnøkkel"
        string CodeHash
        datetime CreatedAt
        datetime ExpiresAt
        int FailedAttempts
    }
```

Identity bruker i tillegg ASP.NET Core Identity-tabeller for brukere og tilhørende autentiseringsdata. Ordrehistorikk ligger fortsatt i ordre-tabellene og knyttes til kontoen gjennom den bekreftede e-postadressen; ordre inneholder ikke en Identity-bruker-ID.

## 8. Slik virker nyhetsbrevet

Påmeldingsskjemaet krever aktivt samtykke. E-postadressen normaliseres før lagring, og databasen håndhever at hver adresse bare finnes én gang. Ved ny påmelding eller reaktivering lagres tidspunktet og teksten for samtykket, og det opprettes en ny abonnementsversjon.

```mermaid
sequenceDiagram
    actor Kunde
    participant Web as Nordly.Web
    participant DB as PostgreSQL
    participant Mail as Brevo

    Kunde->>Web: Sender e-post og aktivt samtykke
    Web->>DB: Lagre aktivt abonnement, samtykke og ny versjon
    Web->>Web: Lag beskyttet token fra abonnent-ID og versjon
    Web->>Mail: Send velkomst-e-post med avmeldingslenke
    Mail-->>Kunde: Velkomst-e-post
    Kunde->>Web: Åpne lenken
    Web-->>Kunde: Vis bekreftelse, uten å endre abonnementet
    Kunde->>Web: Bekreft avmelding
    Web->>DB: Deaktiver abonnement og fjern aktiv versjon
    Web-->>Kunde: Vis bekreftelse på avmelding
```

Tokenet beskyttes med ASP.NET Core Data Protection. Avmeldingssiden endrer ikke abonnementet ved GET; kunden må bekrefte med POST. Tokenet kan bare brukes mens abonnenten er aktiv og versjonen fortsatt stemmer. En ny påmelding får en ny versjon, slik at eldre lenker ikke kan melde av det nye abonnementet. Hvis velkomst-e-posten ikke kan sendes, deaktiveres påmeldingen slik at kunden kan prøve igjen.

## 9. Slik testes appen

- **NUnit:** Tester domeneregler, handlekurv, ordrebehandling og PostgreSQL-integrasjon. PostgreSQL-testene isolerer databasetilstanden i egne skjemaer.
- **Playwright:** Chromium tester produktsøk og filtrering, handlekurv gjennom navigasjon og gjenoppretting fra Checkout-retur-URL. Testappen kjører i Development mot en dedikert testdatabase uten Stripe- eller e-posthemmeligheter.
- **CI:** GitHub Actions kjører NUnit- og nettlesertestene mot PostgreSQL, ser etter pakker med kjente sårbarheter og bygger Docker-imaget. Render bygger imaget på nytt ved deploy.

Se [testguiden](TESTING.md) for oppsett, kommandoer og testdatabasekrav.

## 10. Hvorfor appen er bygget slik

**ADR-1: Lagdelt arkitektur (Web, Domain, Infrastructure)**
- *Valg:* Tre prosjekter der Domain ikke avhenger av noe.
- *Alternativ:* Alt i ett prosjekt.
- *Hvorfor:* Forretningsreglene kan testes uten database, og databasen kan byttes uten å røre reglene.

**ADR-2: Webhook i tillegg til Success-siden**
- *Valg:* Ordren opprettes fra begge steder.
- *Alternativ:* Bare Success-siden.
- *Hvorfor:* Lukker kunden nettleseren etter betaling, kommer de aldri til Success-siden. Webhooken sørger for at ordren likevel blir lagret.

**ADR-3: Idempotens med Stripe session ID og unik indeks**
- *Valg:* Session ID er nøkkelen, og databasen håndhever at den er unik.
- *Alternativ:* Bare sjekke i koden før lagring.
- *Hvorfor:* En sjekk i koden alene stopper ikke to samtidige forespørsler. Den unike indeksen gjør det.

**ADR-4: Neon i stedet for Render Postgres**
- *Valg:* Gratis PostgreSQL hos Neon.
- *Alternativ:* Render sin gratis database.
- *Hvorfor:* Render sin gratis database slettes etter en periode. Neon er permanent og skalerer til null når den ikke brukes.

**ADR-5: cron-job.org mot kaldstart**
- *Valg:* cron-job.org kaller `/ping` hvert 10. minutt på hverdager fra kl. 06:00 til 20:50 Oslo-tid (`*/10 6-20 * * 1-5`).
- *Alternativ:* Betalt plan hos Render.
- *Hvorfor:* Render sin gratisplan sover etter 15 minutter uten innkommende trafikk. Pingen holder normalt appen våken til rundt kl. 21 på hverdager, men gir ingen oppetidsgaranti. Kontroller forbruket: dette bruker omtrent 320–330 timer i måneden, av den delte gratisrammen på 750 timer. `/ping` rører ikke databasen. Da kan Neon sove mellom pingene, og pingen slipper å vente på at databasen våkner.

**ADR-6: E-post via Brevo sitt HTTP-API**
- *Valg:* Ordrebekreftelser og velkomst-e-post for nyhetsbrevet sendes med Brevo sitt API over HTTPS. SMTP-senderen brukes bare når ingen API-nøkkel er satt, for eksempel lokalt.
- *Alternativ:* SMTP direkte fra appen.
- *Hvorfor:* Render sin gratisplan blokkerer utgående SMTP-porter (25, 465, 587). Begge senderne implementerer samme grensesnitt, så resten av koden merker ikke forskjell.

**ADR-7: Nøkler for databeskyttelse i Postgres**
- *Valg:* ASP.NET Core sine nøkler for å kryptere cookies og skjema-tokens lagres i tabellen `DataProtectionKeys` i Postgres.
- *Alternativ:* Standard lagring på disk i containeren.
- *Hvorfor:* Containeren hos Render mister disken ved hver omstart og deploy. Da ble nøklene nye, og skjemaer som var åpne i nettleseren feilet med 400. Med nøklene i databasen overlever de omstart.

**ADR-8: Kurvpanelet bygger på `/Cart`**
- *Valg:* Panelet henter den vanlige handlekurvsiden og viser innholdet fra den. JavaScript håndterer åpning av hele produktutvalget, søk og kategorifilter i panelet.
- *Alternativ:* Et eget API og en separat handlekurvvisning i JavaScript.
- *Hvorfor:* Handlekurvdata og visning finnes bare ett sted i koden. Hvis hentingen feiler, kan kunden fortsatt bruke `/Cart`. Den vanlige handlekurven og betalingen virker uten JavaScript; den utvidede produktlisten i panelet krever JavaScript.

**ADR-9: Skriften ligger i prosjektet**
- *Valg:* Schibsted Grotesk serveres fra `wwwroot/fonts`.
- *Alternativ:* Google Fonts.
- *Hvorfor:* Nettleseren slipper å kontakte en ekstern tjeneste for å vise siden, og skriften virker også når eksterne forespørsler er blokkert, som i nettlesertestene.

## 11. Dette mangler eller kan bli bedre

- **Kaldstart:** Gratisplanen kan fortsatt gi kaldstart hvis ping-jobben feiler, tjenesten restartes eller gratisrammen er brukt opp.
- **Databaseskjema:** Skjemaet versjoneres med EF Core-migreringer. Se [utrullingsguiden](DEPLOYMENT.md) før du starter appinstanser med nye migreringer.
- **Ingen admin:** Ordrer kan bare ses direkte i databasen.
- **Kundekontoer:** Passordfri innlogging krever konfigurert Brevo API-nøkkel og avsenderadresse (`Email:BrevoApiKey` og `Email:FromAddress`). Utfordringer med engangskoder lagres i PostgreSQL; ordretilgang styres av bekreftet e-postadresse.
- **Demodata:** Kontoer, ordre og nyhetsbrevopplysninger slettes når de er eldre enn 30 dager. En periodisk bakgrunnstjeneste kjører oppryddingen omtrent hver time; leverandørenes eventuelle egne kopier og logger omfattes ikke av denne oppryddingen.
- **Ingen kø for e-post:** Feiler utsendingen, logges det, men e-posten sendes ikke på nytt.
- **Gjestekurv:** ASP.NET-sesjonen lagres i en Postgres-basert distribuert cache og overlever derfor omstarter og nye appinstanser. Ubrukte entries utløper etter sesjonens to timers inaktivitet og ryddes periodisk.
