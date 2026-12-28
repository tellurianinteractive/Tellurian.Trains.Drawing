# Kontur

Med verktyget *Kontur* ritas modulens kontur som en polygon, med hörnen som kvadrater.

- Klicka på en **linje** i konturen för att markera den. **Lägg till hörn** lägger ett hörn mitt på den, att dra eller skriva in; ett hörn mellan två raka linjer kan flyttas och tas bort. En sidas ändar stannar vid ändplattorna, och en kurvad linjes ändar stannar där de är.
- Dra ett **hörn**, eller markera det och skriv dess **X** och **Y**, i millimeter från hörnet som är valt i **Mät från**. **Ta bort hörn**, eller Delete-tangenten, tar bort det; dess linjer blir en.
- **Lägg till ändplatta** gör den markerade raka linjen till en ändplatta, även en sned: plattan är linjen, från hörn till hörn, så den är alltid en del av konturen. För en platta på en del av en linje lägger du först till hörn där den ska börja och sluta, och markerar sedan linjen mellan dem. Plattan vetter ut från modulen och har ännu ingen ändprofil: välj en i panelen *Ändar*, där den placeras med sitt avstånd från övre kanten som på vilken platta som helst.

Lägg till en ände i den här ordningen: markera en linje i konturen, gör den till en ändplatta, välj dess ändprofil i panelen *Ändar* och rita spåret från den med verktyget *Spår*.

Sektionerna skärs om från den nya konturen. En ändring som en sektionsgräns inte passar görs inte: flytta gränsen först. När konturen är ritad för hand ritas modulen inte längre om från sin mall; ångra ger tillbaka det.

Två hörn kan ligga på samma ställe medan du ritar. Linjen mellan dem har ingen längd, vilket listas i problemlistan i det övre fältet och markeras med en streckad cirkel tills du flyttar eller tar bort ett av hörnen.
