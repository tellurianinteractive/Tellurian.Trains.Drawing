# Importera modul från DXF

En modul som är ritad i ett CAD-program kan göras till en modulritning: välj modulens **standard** och sedan **Välj DXF-fil**. Ritningen läses bara utifrån sina linjer, så hur den är ritad spelar roll. Granska resultatet, ge ändplattorna deras ändprofiler och tryck på **Skapa**; modulen öppnas då i redigeraren som vilken annan modul som helst.

## SketchUp-filer utan export: skp2module

På en Windows-dator med SketchUp installerat gör **skp2module** modulritningar direkt av SketchUp-filer, en hel mapp åt gången, utan export till DXF. Ladda ner det med länken på den här sidan; inget annat behöver installeras.

1. Packa upp `skp2module.exe` ur den nedladdade filen.
2. Släpp en SketchUp-fil, eller en mapp med sådana, på `skp2module.exe`, eller kör `skp2module "C:\Mina moduler"` i ett kommandofönster. Varje SketchUp-fil i mappen och dess undermappar blir en modulritning (`.module.json`) bredvid den, och `skp2module-report.txt` berättar vad som hittades i var och en. I ett kommandofönster kan du lägga till `--catalogue` och en katalogfil, sparad med *Exportera din katalog…* under *Katalog*, så får ändplattorna också sina ändprofiler. `skp2module --help` visar de andra valen.
3. Öppna ritningarna här med *Öppna…*, kontrollera dem och ge de ändprofiler som saknas.

Filerna läses så som beskrivs nedan. Bara synliga linjer läses, så dölj det som inte är modulen, som i steg 4 nedan; kamera, ytstil och exportinställningar spelar ingen roll.

## Innan du exporterar från SketchUp

De här stegen ger bäst resultat:

1. **En modul per fil.** Dölj de andra modulerna innan du exporterar. Där två moduler är ritade tillsammans går skarven mellan dem inte att skilja från en sektionsgräns.
2. **Vy ovanifrån och parallellprojektion**: *Kamera → Standardvyer → Ovanifrån* och *Kamera → Parallellprojektion* (på engelska *Camera → Standard Views → Top* och *Camera → Parallel Projection*).
3. **Trådmodell**: *Visa → Ytstil → Trådmodell* (*View → Face Style → Wireframe*). När ytorna visas lämnas linjer bakom dem, t.ex. spår bakom text, utanför exporten.
4. **Dölj det som inte är modulen**: text, mått, ben, byggnader, räler och landskap, t.ex. genom att lägga dem på en tagg som du stänger av. Text över spåren hanteras, men det är den osäkraste delen.
5. **Exportera** med *Arkiv → Exportera → 2D-grafik* (*File → Export → 2D Graphic*), filtyp *DXF*, och i dess alternativ *Full skala (1:1)* (*Full scale*) och millimeter.

## Hur ritningen läses

- **Spår** ritas som en linje per spår, deras mittlinjer. Växlar är linjer som möts i en punkt; de importeras som raka linjer som de är ritade, och du kan rita dem som växlar efteråt.
- Ett spår som når modulens **kant** slutar vid en ändplatta; ett som slutar 3 mm eller mindre från kanten räknas som att det når den. Ett spår som slutar längre in får en **stoppbock**.
- **Sektionsgränser** är raka linjer tvärs över modulen från kant till kant, som spåren korsar.
- En **operatörsyta** är en sluten yta bredvid modulen, som delar en kant med den, utan spår. En linje tvärs över den delar den i två.
- Allt utanför modulen och dess operatörsytor, t.ex. mått, utelämnas, och likaså slutna figurer som bokstäver. En cirkel med ett spår genom sig rapporteras: den kan vara en vändskiva, som du ritar för hand.
- Modulen ligger som den är ritad, med origo vid sin vänstra ändplatta. Vänd den i redigeraren om operatörssidan ska vara åt andra hållet.

## Ändprofiler

Varje rak sträcka av konturen där spår når kanten blir en **ändplatta**, numrerad i ritningen. Spåren utan ändprofil numreras också, där de når plattan, och spåren för ändprofilen som är vald i listan är ifyllda. Under **Ändprofiler** ger du varje platta dess ändprofiler:

- Bara ändprofiler i standardens skala vars spår möter spåren som är ritade till plattan erbjuds, placerade där de passar. De som möter flest spår kommer först, sedan de som ryms på plattan. *Spegelvänd* betyder att ändprofilen bara passar med andra sidan utåt; *bredare än ändplattan* att den når utanför plattan.
- En platta kan ha flera ändprofiler. **Lägg till ändprofil** lägger till den valda; ytterligare en erbjuds för spåren som är kvar.
- Ett spår kan lämnas utan ändprofil, t.ex. ett som fortsätter in i en modul som alltid står bredvid.

Ändprofiler kan också ges eller ändras senare, i panelen *Ändar* i redigeraren.
