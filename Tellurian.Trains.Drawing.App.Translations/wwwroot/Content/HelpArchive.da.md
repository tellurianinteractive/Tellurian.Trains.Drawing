# Filer

Menuen *Filer* er i menulinjen over tegningen, ved siden af tegningens navn. Den viser tegningens navn og type, filen den blev åbnet fra eller sidst gemt i, og om filen har dine seneste ændringer.

Meddelelser fra gemning, f.eks. en fejl eller endeprofiler, der ikke er i dit katalog, vises lige under menulinjen, hvor de bliver stående, når menuen lukkes. <registry>Det gør de fra upload til Modulregistret også, og valget af, hvad tegningen er der.</registry>

## Knapper

- **Gem** gemmer tegningen i dens fil; første gang vælger du hvor. Browsere, der ikke kan gemme direkte i filen, som Firefox og Safari, viser i stedet **Gem (download)**: en ny fil downloades. Hvor den havner, bestemmer browseren, ikke Modultegneren. Vil du vælge mappen hver gang, og den gamle fil for at erstatte den, ændrer du browserens indstillinger:
  - **Safari** på en Mac: vælg *Safari ▸ Indstillinger ▸ Generelt*, og sæt **Placering af hentet arkiv** til **Spørg ved hver overførsel**.
  - **Firefox**: sæt flueben ved **Spørg mig, hvor filer skal gemmes, inden de hentes** i indstillingerne.
- **Gem som…** gemmer tegningen i en anden fil, og du fortsætter i den fil.
- **Gem i mit katalog**, for endeprofiler, tilføjer endeprofilen til dit katalog, så dine moduler kan bruge den. En lokaletegning gemmes som tegningen af dens lokale i dit katalog.
- <registry>**Upload til Modulregistret**, for en endeprofil, der er registrets, gemmer tegningen der som en ny revision, og i dit katalog. Det kræver din API-nøgle i *Indstillinger*, og registret skal tillade dig at administrere endeprofiler. Hvis nogen har uploadet en nyere tegning, afviser registret din: hent kataloget fra registret og sammenlign først.</registry>
- <registry>**Upload til Modulregistret**, for en lokaletegning af et af registrets mødelokaler, gemmer tegningen der som en ny revision, og i dit katalog. Registret skal tillade dig at redigere lokalet.</registry>
- <registry>**Upload til Modulregistret**, for et modul, der er registrets, gemmer tegningen der som en ny revision. Registret skal tillade dig at redigere modulet.</registry>
- <registry>**Gem i Modulregistret som…**, når tegningen ikke siger, hvad den er af, lader dig vælge en endeprofil, et mødelokale eller et af dine moduler, der findes der. Tegningen tilføjes, eller erstatter den, der er, og får dens navn. Knappen vises, når du har en API-nøgle i *Indstillinger*.</registry>
- **Udskriv** udskriver tegningen på én side.
- **Kassér kladden** fjerner kladden fra denne browser og går tilbage til startsiden. Filen påvirkes ikke. Er der ikke-gemte ændringer, bliver du spurgt først.

## Et modul i en anlægstegning

Når du åbner et modul fra en anlægstegning, viser menuen hvilken, og har en knap, der tager dine ændringer tilbage dertil. <registry>Et modul, der kommer fra Modulregistret, gemmes da først der og læses tilbage.</registry>

## Kladder og filer

Mens du arbejder, gemmes hver ændring i denne browser som en kladde; teksten ved siden af tegningens navn i menulinjen viser, hvornår det er sket. En kladde er igangværende arbejde: gem tegningen i en fil for at beholde den og dele den. *Ikke-gemte ændringer* betyder, at filen endnu ikke har dine seneste ændringer.

## Endeprofiler i moduler

En modulfil har sin egen kopi af hver endeprofil, den bruger, så andre kan tegne den. Når du åbner et modul, og en endeprofil, det bruger, er ændret i dit katalog, får modulet den nye version, og en meddelelse under menulinjen viser, hvilke endeprofiler der er opdateret. Gem modulet for at beholde dem i dets fil.

<registry>At uploade til Modulregistret er frivilligt. At gemme til en fil er altid nok: filen kan deles på enhver måde og åbnes eller importeres af andre.</registry>
