# Innstillinger

Innstillingene dine lagres i denne nettleseren, aldri i tegningsfiler.

- **Brukernavn** skrives inn i revisjonsloggen for tegningene du lagrer.
- **Land** og **Skala** avgjør hvilke standarder og endeprofiler som tilbys.
- **API-nøkkel for Modulregisteret** trengs for å hente fra Modulregisteret og for å laste opp tegninger dit. Uten den vises ikke knappene for det. Modulregisteret er frivillig: alt annet fungerer uten nøkkel.

## Slik får du en API-nøkkel

API-nøkkelen kommer fra [Modulregisteret](https://moduleregistry.azurewebsites.net):

1. Du trenger en konto i Modulregisteret. Har du ikke det, spør en landsadministrator for registeret i landet ditt.
2. En landsadministrator må gi kontoen din API-tilgang (*Er API-tilgang tillatt?* på personen din i registeret).
3. Logg inn i Modulregisteret og åpne *Brukerinnstillinger*. *API-nøkkelen* din vises der når du har fått API-tilgang.
4. Kopier nøkkelen, lim den inn i **API-nøkkel for Modulregisteret** her, og lagre.

Nøkkelen er personlig: det du laster opp, gjøres som deg, og registeret avgjør hva du kan gjøre. <registry>For å laste opp en endeprofil trenger du retten til å administrere endeprofiler, og for å laste opp en lokaletegning retten til å redigere lokalet.</registry>

## Er nøkkelen gyldig?

Når du lagrer innstillingene, kontrolleres nøkkelen med Modulregisteret, og siden viser resultatet. Ingenting som bruker Modulregisteret, vises før nøkkelen har vist seg gyldig. Kan registeret ikke nås, kontrolleres nøkkelen neste gang du starter appen, eller når du trykker på **Kontroller nøkkelen**.

Modulregisteret sperrer den som fortsetter å prøve med feil nøkler: to forsøk sperrer deg i en uke. En nøkkel som ikke godtas, prøves derfor ikke igjen før du ber om det.

## Innstillingsfil

Eksporter innstillingene til en fil, og importer dem igjen hvis nettleseren har glemt dem, eller i en annen nettleser. Om nettleseren beholder dataene dine, vises på velkomstsiden.
