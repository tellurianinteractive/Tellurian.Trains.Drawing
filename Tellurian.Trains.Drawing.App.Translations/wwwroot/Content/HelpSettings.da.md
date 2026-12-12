# Indstillinger

Dine indstillinger gemmes i denne browser, aldrig i tegningsfiler.

- **Brugernavn** skrives i revisionsloggen for de tegninger, du gemmer.
- **Land** og **Skala** afgør, hvilke standarder og endeprofiler der tilbydes.
- **API-nøgle til Modulregistret** skal bruges til at hente fra Modulregistret og til at uploade tegninger dertil. Uden den vises knapperne til det ikke. Modulregistret er frivilligt: alt andet virker uden nøgle.

## Sådan får du en API-nøgle

API-nøglen kommer fra [Modulregistret](https://moduleregistry.azurewebsites.net):

1. Du skal have en konto i Modulregistret. Har du ikke en, så spørg en landeadministrator for registret i dit land.
2. En landeadministrator skal give din konto API-adgang (*Er API-adgang tilladt?* på din person i registret).
3. Log ind i Modulregistret, og åbn dine *Brugerindstillinger*. Din *API-nøgle* vises der, når du har fået API-adgang.
4. Kopiér nøglen, indsæt den i **API-nøgle til Modulregistret** her, og gem.

Nøglen er personlig: det, du uploader, sker som dig, og registret afgør, hvad du må. <registry>For at uploade en endeprofil skal du have ret til at administrere endeprofiler, og for at uploade en lokaletegning ret til at redigere lokalet.</registry>

## Er nøglen gyldig?

Når du gemmer indstillingerne, kontrolleres nøglen med Modulregistret, og siden viser resultatet. Intet, der bruger Modulregistret, vises, før nøglen har vist sig gyldig. Kan registret ikke nås, kontrolleres nøglen, næste gang du starter appen, eller når du trykker på **Kontrollér nøglen**.

Modulregistret spærrer den, der bliver ved med at prøve med forkerte nøgler: to forsøg spærrer dig i en uge. En nøgle, der ikke accepteres, prøves derfor først igen, når du beder om det.

## Indstillingsfil

Eksportér dine indstillinger til en fil, og importér dem igen, hvis browseren har glemt dem, eller i en anden browser. Om browseren beholder dine data, vises på velkomstsiden.
