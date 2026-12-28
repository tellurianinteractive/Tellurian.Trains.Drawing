# Fil

Menyen *Fil* er i menylinjen over tegningen, ved siden av tegningens navn. Den viser tegningens navn og type, filen den ble åpnet fra eller sist lagret i, og om filen har de siste endringene dine.

Meldinger fra lagring, f.eks. en feil eller endeprofiler som ikke er i katalogen din, vises rett under menylinjen, der de blir stående når menyen lukkes. <registry>Det gjør også de fra opplasting til Modulregisteret, og valget av hva tegningen er der.</registry>

## Knapper

- **Lagre** lagrer tegningen i filen sin; første gang velger du hvor. Nettlesere som ikke kan lagre direkte i filen, som Firefox og Safari, viser i stedet **Lagre (last ned)**: en ny fil lastes ned. Hvor den havner, bestemmer nettleseren, ikke Modultegneren. Vil du velge mappen hver gang, og den gamle filen for å erstatte den, endrer du innstillingene i nettleseren:
  - **Safari** på en Mac: velg *Safari ▸ Innstillinger ▸ Generelt*, og sett **Plassering for filnedlasting** til **Spør for hver nedlasting**.
  - **Firefox**: kryss av for **Spør hvor filer skal lagres før nedlasting** i innstillingene.
- **Lagre som…** lagrer tegningen i en annen fil, og du fortsetter i den filen.
- **Lagre i min katalog**, for endeprofiler, legger endeprofilen til i katalogen din, slik at modulene dine kan bruke den. En lokaletegning lagres som tegningen av lokalet sitt i katalogen din.
- <registry>**Last opp til Modulregisteret**, for en endeprofil som er registerets, lagrer tegningen der som en ny revisjon, og i katalogen din. Det krever API-nøkkelen din i *Innstillinger*, og registeret må tillate deg å administrere endeprofiler. Hvis noen har lastet opp en nyere tegning, avviser registeret din: hent katalogen fra registeret og sammenlign først.</registry>
- <registry>**Last opp til Modulregisteret**, for en lokaletegning av et av registerets møtelokaler, lagrer tegningen der som en ny revisjon, og i katalogen din. Registeret må tillate deg å redigere lokalet.</registry>
- <registry>**Last opp til Modulregisteret**, for en modul som er registerets, lagrer tegningen der som en ny revisjon. Registeret må tillate deg å redigere modulen.</registry>
- <registry>**Lagre i Modulregisteret som…**, når tegningen ikke sier hva den er av, lar deg velge en endeprofil, et møtelokale eller en av modulene dine som finnes der. Tegningen legges til, eller erstatter den som er der, og får navnet dens. Knappen vises når du har en API-nøkkel i *Innstillinger*.</registry>
- **Skriv ut** skriver ut tegningen på én side.
- **Forkast utkastet** fjerner utkastet fra denne nettleseren og går tilbake til startsiden. Filen påvirkes ikke. Er det ulagrede endringer, blir du spurt først.

## En modul i en anleggstegning

Når du åpner en modul fra en anleggstegning, viser menyen hvilken, og har en knapp som tar endringene dine tilbake dit. <registry>En modul som kommer fra Modulregisteret, lagres da først der og leses tilbake.</registry>

## Utkast og filer

Mens du arbeider, lagres hver endring i denne nettleseren som et utkast; teksten ved siden av tegningens navn i menylinjen viser når det har skjedd. Et utkast er pågående arbeid: lagre tegningen i en fil for å beholde den og dele den. *Ulagrede endringer* betyr at filen ennå ikke har de siste endringene dine.

## Endeprofiler i moduler

En modulfil har sin egen kopi av hver endeprofil den bruker, slik at andre kan tegne den. Når du åpner en modul og en endeprofil den bruker, er endret i katalogen din, får modulen den nye versjonen, og en melding under menylinjen viser hvilke endeprofiler som er oppdatert. Lagre modulen for å beholde dem i filen.

<registry>Å laste opp til Modulregisteret er frivillig. Å lagre til en fil er alltid nok: filen kan deles på alle måter og åpnes eller importeres av andre.</registry>
