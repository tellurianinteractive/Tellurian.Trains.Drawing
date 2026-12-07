# Importer modul fra DXF

En modul som er tegnet i et CAD-program, kan gjøres til en modultegning: velg modulens **standard** og deretter **Velg DXF-fil**. Tegningen leses bare ut fra linjene sine, så det betyr noe hvordan den er tegnet. Se over resultatet, gi endeplatene endeprofilene sine og trykk på **Opprett**; modulen åpnes da i editoren som alle andre.

## Før du eksporterer fra SketchUp

Disse trinnene gir best resultat:

1. **Én modul per fil.** Skjul de andre modulene før du eksporterer. Der to moduler er tegnet sammen, kan skjøten mellom dem ikke skilles fra en seksjonsgrense.
2. **Sett ovenfra og parallellprojeksjon**: *Kamera → Standardvisninger → Topp* og *Kamera → Parallellprojeksjon* (på engelsk *Camera → Standard Views → Top* og *Camera → Parallel Projection*).
3. **Trådmodell**: *Vis → Flatestil → Trådmodell* (*View → Face Style → Wireframe*). Når flatene vises, utelates linjer bak dem, f.eks. spor bak tekst, fra eksporten.
4. **Skjul det som ikke er modulen**: tekst, mål, ben, bygninger, skinner og landskap, f.eks. ved å legge dem på en tagg som du slår av. Tekst over sporene håndteres, men det er den mest usikre delen.
5. **Eksporter** med *Fil → Eksporter → 2D-grafikk* (*File → Export → 2D Graphic*), filtype *DXF*, og i alternativene *Full skala (1:1)* (*Full scale*) og millimeter.

## Slik leses tegningen

- **Spor** tegnes som én linje per spor, midtlinjene deres. Sporveksler er linjer som møtes i et punkt; de importeres som rette linjer slik de er tegnet, og du kan tegne dem som sporveksler etterpå.
- Et spor som når **kanten** av modulen, slutter ved en endeplate; et som slutter 3 mm eller mindre fra kanten, regnes som at det når den. Et spor som slutter lenger inne, får en **sporstopper**.
- **Seksjonsgrenser** er rette linjer på tvers av modulen fra kant til kant, som sporene krysser.
- Et **operatørområde** er et lukket område ved siden av modulen, som deler en kant med den, uten spor. En linje på tvers av det deler det i to.
- Alt utenfor modulen og operatørområdene, f.eks. mål, utelates, og det samme gjør lukkede figurer som bokstaver. En sirkel med et spor gjennom meldes: den kan være en svingskive, som du tegner for hånd.
- Modulen ligger slik den er tegnet, med origo ved den venstre endeplaten. Snu den i editoren hvis operatørsiden skal vende den andre veien.

## Endeprofiler

Hver rett strekning av omrisset der spor når kanten, blir en **endeplate**, nummerert i tegningen. Sporene uten endeprofil nummereres også, der de når platen, og sporene til endeprofilen som er valgt i listen, er fylt ut. Under **Endeprofiler** gir du hver plate endeprofilene sine:

- Bare endeprofiler i standardens skala der sporene møter sporene som er tegnet til platen, tilbys, plassert der de passer. De som møter flest spor, kommer først, deretter de som får plass på platen. *Speilvendt* betyr at endeprofilen bare passer med den andre siden ut; *bredere enn endeplaten* at den når utenfor platen.
- En plate kan ha flere endeprofiler. **Legg til endeprofil** legger til den valgte; enda en tilbys for sporene som er igjen.
- Et spor kan stå uten endeprofil, f.eks. et som fortsetter inn i en modul som alltid står ved siden av.

Endeprofiler kan også gis eller endres senere, i panelet *Ender* i editoren.
