# Spår

Panelen *Spår* visar det markerade spåret, ritat som en polylinje: dess längd och dess punkter.

- **Punkter**: X och Y för varje punkt, i millimeter från hörnet som är valt i **Mät från** i panelen *Redigera*, det nedre vänstra om du inte väljer ett annat, räknat in i modulen. Skriv dem på bråkdelen av en millimeter, eller dra punkterna i ritningen. Klicka på ett nummer för att markera den punkten.
- **Lägg till punkt** lägger till en punkt mitt på linjen efter den markerade punkten; flytta den för att få spåret att bryta. **Ta bort punkt** tar bort den markerade punkten; ett spår har alltid minst två.
- **Dela** gör spåret till egna spår, delat vid varje ställe där något möter det: dess punkter, där andra spår grenar av från det, enkla och dubbla korsningsväxlar, och där det korsar modulens kontur. Inte vid spårkorsningar, där båda spåren fortsätter. Delarna förblir sammanfogade ände mot ände, så att du kan ge dem olika spårvidder eller stationsspår.
- **Parallellt spår**: ange **c/c-avstånd** och välj **Kopiera till vänster** eller **Kopiera till höger** för att lägga till ett spår parallellt med det här, sett från punkt 1 mot den sista. Avståndet hålls längs varje linje, även i brytpunkterna. Dess ändar är fria, så anslut dem efter behov.
- **Spårvidd**: spårets spårvidder, bland dem som är vanliga i modulens skala, till exempel H0, H0m och H0e. Kryssa i två för ett spår med blandad spårvidd, normal- och smalspår på tre räler. Smalspår ritas i en ljusare ton, och ett spår med blandad spårvidd med en ljus linje längs det.
- **Framtida utbyggnad** markerar att spårets ände vid ändplattan inte kopplas till andra moduler, t.ex. för att modulen det fortsätter på inte är byggd än. Spåret finns och ritas som vanligt, med ett kryss vid den änden. Där behövs ingen ändprofil, ändprofiler passas inte mot det, och det räknas inte när modulen kopplas till en annan i en banritning.
- **Ta bort spår** tar bort spåret.

Högerklicka på ett spår för dess meny: **Dela**, som ovan, och **Spår…**, som visar den här panelen.

## Rita spår

Välj verktyget *Spår* och klicka spårets punkter. De fästs mot spårens ändar, markerade med ringar, som den inre änden av det raka spåret från en ändplatta; mot andra spårs punkter och linjer; och mot ändprofilernas spårlägen. Ett dubbelklick, eller Enter, avslutar spåret, Backsteg tar bort den sista punkten och Escape överger det.

Ett spår som börjar eller slutar på ett annat spår, i en av dess punkter eller mellan dem, grenar av från det där: det är en växel. När du flyttar en punkt följer ändarna på spår som är anslutna där med, och ett spår som grenar av mellan punkten och dess grannar behåller sin plats längs den linjen.

När en modul har ett spår som ritats eller ändrats för hand ritas den inte längre om från sin mall, så dess ändprofiler och kurva kan inte ändras i panelen *Ändar*; ångra ger tillbaka det.
