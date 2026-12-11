# Importér modul fra DXF

Et modul, der er tegnet i et CAD-program, kan gøres til en modultegning: vælg modulets **standard** og derefter **Vælg DXF-fil**. Tegningen læses kun ud fra sine linjer, så det betyder noget, hvordan den er tegnet. Gennemgå resultatet, giv endepladerne deres endeprofiler, og tryk på **Opret**; modulet åbnes så i editoren som ethvert andet.

## SketchUp-filer uden eksport: skp2module

På en Windows-pc med SketchUp installeret laver **skp2module** modultegninger direkte af SketchUp-filer, en hel mappe ad gangen, uden eksport til DXF. Hent det med linket på denne side; intet andet skal installeres.

1. Pak `skp2module.exe` ud af den hentede fil.
2. Slip en SketchUp-fil, eller en mappe med sådanne, på `skp2module.exe`, eller kør `skp2module "C:\Mine moduler"` i et kommandovindue. Hver SketchUp-fil i mappen og dens undermapper bliver til en modultegning (`.module.json`) ved siden af den, og `skp2module-report.txt` fortæller, hvad der blev fundet i hver. I et kommandovindue kan du tilføje `--catalogue` og en katalogfil, gemt med *Eksportér dit katalog…* under *Katalog*, så får endepladerne også deres endeprofiler. `skp2module --help` viser de andre valg.
3. Åbn tegningerne her med *Åbn…*, kontrollér dem, og giv de endeprofiler, der mangler.

Filerne læses som beskrevet nedenfor. Kun synlige linjer læses, så skjul det, der ikke er modulet, som i trin 4 nedenfor; kamera, fladestil og eksportindstillinger betyder ikke noget.

## Før du eksporterer fra SketchUp

Disse trin giver det bedste resultat:

1. **Ét modul pr. fil.** Skjul de andre moduler, før du eksporterer. Hvor to moduler er tegnet sammen, kan samlingen mellem dem ikke skelnes fra en sektionsgrænse.
2. **Set ovenfra og parallelprojektion**: *Kamera → Standardvisninger → Top* og *Kamera → Parallelprojektion* (på engelsk *Camera → Standard Views → Top* og *Camera → Parallel Projection*).
3. **Trådmodel**: *Vis → Fladestil → Trådmodel* (*View → Face Style → Wireframe*). Når fladerne vises, udelades linjer bag dem, fx spor bag tekst, fra eksporten.
4. **Skjul det, der ikke er modulet**: tekst, mål, ben, bygninger, skinner og landskab, fx ved at lægge dem på et tag, som du slår fra. Tekst over sporene håndteres, men det er den mest usikre del.
5. **Eksportér** med *Filer → Eksportér → 2D-grafik* (*File → Export → 2D Graphic*), filtype *DXF*, og i dens indstillinger *Fuld skala (1:1)* (*Full scale*) og millimeter.

## Sådan læses tegningen

- **Spor** tegnes som én linje pr. spor, deres midterlinjer. Sporskifter er linjer, der mødes i et punkt; de importeres som lige linjer, som de er tegnet, og du kan tegne dem som sporskifter bagefter.
- Et spor, der når modulets **kant**, ender ved en endeplade; et, der ender 3 mm eller mindre fra kanten, regnes for at nå den. Et spor, der ender længere inde, får en **sporstopper**.
- **Sektionsgrænser** er lige linjer på tværs af modulet fra kant til kant, som sporene krydser.
- Et **operatørområde** er et lukket område ved siden af modulet, der deler en kant med det, uden spor. En linje på tværs af det deler det i to.
- Alt uden for modulet og dets operatørområder, fx mål, udelades, og det samme gør lukkede figurer som bogstaver. En cirkel med et spor igennem meldes: den kan være en drejeskive, som du tegner i hånden.
- Modulet ligger, som det er tegnet, med origo ved sin venstre endeplade. Drej det i editoren, hvis operatørsiden skal vende den anden vej.

## Endeprofiler

Hver lige strækning af omridset, hvor spor når kanten, bliver en **endeplade**, nummereret i tegningen. Sporene uden endeprofil nummereres også, hvor de når pladen, og sporene for den endeprofil, der er valgt i listen, er udfyldt. Under **Endeprofiler** giver du hver plade dens endeprofiler:

- Kun endeprofiler i standardens skala, hvis spor møder de spor, der er tegnet til pladen, tilbydes, placeret hvor de passer. Dem, der møder flest spor, kommer først, derefter dem, der er inden for pladen. *Spejlvendt* betyder, at endeprofilen kun passer med den anden side udad; *bredere end endepladen*, at den når uden for pladen.
- En plade kan have flere endeprofiler. **Tilføj endeprofil** tilføjer den valgte; endnu en tilbydes til de spor, der er tilbage.
- Et spor kan efterlades uden endeprofil, fx et, der fortsætter ind i et modul, der altid står ved siden af.

Endeprofiler kan også gives eller ændres senere, i panelet *Ender* i editoren.
