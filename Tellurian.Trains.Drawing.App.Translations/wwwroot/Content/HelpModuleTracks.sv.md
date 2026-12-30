# Spår

Rutan *Spår* listar de spår på modulen som tåg planeras på, så som en tidtabellsplanerare ser dem. Varje modul har minst ett: ett genomgående spår eller ett spår som slutar. En modul som ritats från en mall får sina spår i listan av sig själv, kallade 1, 2 och så vidare från den sida du tittar från.

- **Lägg till spår** lägger till ett spår i listan. **Ta bort spår** tar bort det markerade; dess spårelement finns kvar i ritningen.
- Klicka på ett spårs beteckning för att se och ändra dess egenskaper.

## Ett spårs egenskaper

- **Beteckning**: vad spåret heter, t.ex. *1* eller *2a*. Varje spår på modulen har sin egen.
- **Längd**: den längd ett tåg kan använda, i meter. Den räknas ut från ritningen: vid en växel slutar spåret där ett tåg på det andra spåret fortfarande kan passera fritt, inte vid växeltungorna. Avmarkera **Längd från ritningen** för att skriva en annan längd.
- **Plattformslängd**: i meter; 0 när spåret inte har någon plattform.
- **Riktning**: den riktning tågen går på spåret, från modulens ena ände till den andra, eller båda.
- **Hastighetsgräns** och **Användning**: frivilliga.
- **Huvudspår**, **Tidtabellslagt** (tåg planeras använda spåret) och **Låsbart**.
- **Stickspår**: ett spår som bara kan nås från ena änden. Det räknas ut från ritningen: ett spår med en ände som inte är ansluten till något och inte ligger vid en av modulens ändar. Avmarkera **Stickspår från ritningen** för att välja själv.

## Spårelement

Varje spårelement i ritningen är en del av ett spår i listan, eller av inget. Välj spår för varje element; peka på en rad för att se elementet i ritningen. Raden för ett spår som är markerat i ritningen framhävs, och panelerna rullas till den. För att ge bara en del av ett element till ett spår använder du verktyget *Spårdel*. En växel delas av de spår som möts i den: ge den till ett av dem, vanligen huvudspåret. Spåret på var sida om växlarna kan också vara en del av huvudspåret; det läggs inte till längden.

Avståndet där tåg passerar fritt kommer från modulens standard, och anges i katalogen.
