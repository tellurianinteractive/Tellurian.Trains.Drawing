# Arkiv

Menyn *Arkiv* finns i menyraden ovanför ritningen, bredvid ritningens namn. Den visar ritningens namn och typ, filen den öppnades från eller senast sparades i, och om filen har dina senaste ändringar.

Meddelanden från sparandet, som ett fel eller ändprofiler som inte finns i din katalog, visas strax under menyraden, där de står kvar när menyn stängs. <registry>Det gör också de från uppladdning till Modulregistret, och valet av vad ritningen är där.</registry>

## Knappar

- **Spara** sparar ritningen i dess fil; första gången väljer du var. Webbläsare som inte kan spara direkt i filen, som Firefox och Safari, visar i stället **Spara (ladda ner)**: en ny fil laddas ner. Var den hamnar bestämmer webbläsaren, inte Modulritaren. Vill du välja mapp varje gång, och den gamla filen för att ersätta den, ändrar du webbläsarens inställningar:
  - **Safari** på en Mac: välj *Safari ▸ Inställningar ▸ Allmänt*, och ställ in **Filhämtningsplats** på **Fråga för varje hämtning**.
  - **Firefox**: kryssa för **Fråga var du vill spara filerna innan du hämtar** i inställningarna.
- **Spara som…** sparar ritningen i en annan fil, och du fortsätter i den filen.
- **Spara i min katalog**, för ändprofiler, lägger till ändprofilen i din katalog, så att dina moduler kan använda den. För en lokalritning sparas ritningen som ritningen av dess lokal i din katalog.
- <registry>**Ladda upp till Modulregistret**, för en ändprofil som är registrets, sparar ritningen där som en ny revision, och i din katalog. Det kräver din API-nyckel i *Inställningar*, och registret måste tillåta dig att hantera ändprofiler. Om någon har laddat upp en nyare ritning avvisar registret din: hämta katalogen från registret och jämför först.</registry>
- <registry>**Ladda upp till Modulregistret**, för en lokalritning av en av registrets möteslokaler, sparar ritningen där som en ny revision, och i din katalog. Registret måste tillåta dig att redigera lokalen.</registry>
- <registry>**Ladda upp till Modulregistret**, för en modul som är registrets, sparar ritningen där som en ny revision. Registret måste tillåta dig att redigera modulen.</registry>
- <registry>**Spara i Modulregistret som…**, när ritningen inte säger vad den är av, låter dig välja en ändprofil, en möteslokal eller en av dina moduler som finns där. Ritningen läggs till den, eller ersätter den som finns, och får dess namn. Knappen visas när du har en API-nyckel i *Inställningar*.</registry>
- **Skriv ut** skriver ut ritningen på en sida.
- **Släng utkastet** tar bort utkastet från den här webbläsaren och går tillbaka till startsidan. Filen påverkas inte. Finns det osparade ändringar får du frågan först.

## En modul i en banritning

När du öppnar en modul från en banritning visar menyn vilken, och har en knapp som tar dina ändringar tillbaka dit. <registry>En modul som kommer från Modulregistret sparas då först där, och läses tillbaka.</registry>

## Utkast och filer

Medan du arbetar sparas varje ändring i den här webbläsaren som ett utkast; texten bredvid ritningens namn i menyraden visar när det har skett. Ett utkast är pågående arbete: spara ritningen i en fil för att behålla den och dela den. *Osparade ändringar* betyder att filen ännu inte har dina senaste ändringar.

## Ändprofiler i moduler

En modulfil har en egen kopia av varje ändprofil som den använder, så att andra kan rita den. När du öppnar en modul och en ändprofil som den använder har ändrats i din katalog, får modulen den nya versionen, och ett meddelande under menyraden visar vilka ändprofiler som har uppdaterats. Spara modulen för att behålla dem i dess fil.

<registry>Att ladda upp till Modulregistret är frivilligt. Att spara till en fil räcker alltid: filen kan delas på vilket sätt som helst och öppnas eller importeras av andra.</registry>
