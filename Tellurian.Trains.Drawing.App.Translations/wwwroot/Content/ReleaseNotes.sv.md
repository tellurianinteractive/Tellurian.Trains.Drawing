# Versionsinformation

## Version 0.32.2
Utgiven 2026-12-31
- En layoutritning med flera linjer som inte är anslutna till varandra går att öppna igen. Vissa gav ett fel när de öppnades, beroende på vilka moduler som hade namnet i en etikett bredvid; inget i dem har gått förlorat.
- En importerad modul som är en raksträcka följd av en kurva, eller tvärtom, får sina mått (längd, rakt, radie, vinkel och bredd) när spåren följer den formen.

## Version 0.32.1
Utgiven 2026-12-30
- När du markerar ett spår i ritningen rullas panelerna till dess framhävda rad i panelen *Spår*.

## Version 0.32.0
Utgiven 2026-12-30
- **En del av ett spår kan göras till ett stationsspår**, var du vill, även på ett långt spår som inget möter och som **Dela** inte kan dela. Välj det nya verktyget **Spårdel**, eller högerklicka på spåret och välj **Markera en del…**, markera var tåg kan stå, eller skriv avstånden, och välj spår. Resten av spåret förblir anslutet till det.
- Spåret som är markerat i ritningen framhävs i panelen *Spår*.

## Version 0.31.1
Utgiven 2026-12-30
- En kurvmodul kan öppnas igen efter att dess sektioner har ändrats eller den har ritats om. Vissa sparades men gick sedan inte att öppna utan gav ett fel; nu går de att öppna som de är, och inget har gått förlorat.

## Version 0.31.0
Utgiven 2026-12-29
- På sidan *Ny modul* kan ände B vara **Ingen: ingen ändplatta**, för en modul där linjen slutar. Den ritas med en ändplatta bara i ände A, och spåren slutar vid stoppbockar.

## Version 0.30.1
Utgiven 2026-12-29
- **Lägg till ändplatta** i panelen *Kontur* gör den markerade linjen i konturen till ändplatta, från hörn till hörn, i stället för att fråga efter läge och bredd. För en smalare platta lägger du först till hörn där den ska börja och sluta.
- En ändplatta som flyttas eller görs bredare stannar vid hörnet där dess linje slutar, så den kan inte längre hamna utanför modulens kontur.

## Version 0.30.0
Utgiven 2026-12-28
- **Rapporter ▸ Moduler per ansvarig person** ersätter *Moduler per ägare*: den grupperas per person som tar med modulerna till träffen, vilket inte alltid är ägaren. Ägarna visas för varje modul.
- **Ansvarig person** kan anges för varje modul i en banritning, under *Vald modul*. <registry>För moduler från en träff i Modulregistret fylls den deltagare i som modulen är anmäld på; hämta träffens moduler igen för att fylla i den för dem du redan har.</registry>

## Version 0.29.2
Utgiven 2026-12-28
- I Safari och Firefox talar menyn *Arkiv* och dess hjälp om hur du väljer mapp när en fil sparas: det är en inställning i webbläsaren.

## Version 0.29.1
Utgiven 2026-12-28
- Välkomstsidan berättar vad Modulritaren kan göra nu, även banritningar och spår på moduler, och länkar till en ny sida, *Varför Modulritaren?*

## Version 0.29.0
Utgiven 2026-12-28
- **Modulgrupper**: moduler som följer på varandra i en linje, t.ex. en stations, kan göras till en grupp med ett namn. Flytta eller vänd någon av dem, så följer hela gruppen med som ett stycke. En grupp har en egen rad i *Linjer*, och ett färgat band och sitt namn i ritningen.
- Flera moduler i en banritning väljs med Ctrl (Cmd på en Mac) eller Skift och ett klick, i *Linjer* och i ritningen. De tas ut tillsammans, och flyttas och vänds som ett stycke när de följer på varandra i en linje.
- **Rapporter ▸ Moduler per ägare** listar modulerna som är placerade i banan per ägare, på A4-sidor att skriva ut.
- En zons hörn har numrerade handtag att dra i ritningen, och ett hörn du klickar på väljs också i listan över hörn. Detsamma gäller inredning och spärrade ytor i en lokalritning.

## Version 0.28.4
Utgiven 2026-12-23
- I Safari kunde **Arkiv ▸ Öppna** vänta för evigt efter att en fil valts eller dialogen avbrutits. Samma rättning gäller överallt där filer väljs, t.ex. vid import.

## Version 0.28.3
Utgiven 2026-12-18
- En zons text håller sig inom den även när zonen är formad som ett L, och blir aldrig större än vad som får plats. Zonens yta i kvadratmeter skrivs under, och visas i panelen *Zon*. Lokalens spärrade ytor visar också sin yta.

## Version 0.28.2
Utgiven 2026-12-18
- En zon i en banritning flyttas genom att dra den där ingen modul står. Dess mått kan sedan skrivas in utifrån där den är.
- Medan gångvägar läggs till längs modulernas sidor tar ett klick till på en sida bort dess gångväg.

## Version 0.28.1
Utgiven 2026-12-18
- **Rita ▸ Gångvägar genom duck-under** lägger till en gångväg genom varje duck-under på redan placerade moduler som saknar en, till exempel i banritningar gjorda före 0.28.0.

## Version 0.28.0
Utgiven 2026-12-18
- I en banritning följs modulernas ändbokstäver av namnen på deras ändprofiler, längre in på modulen. De kan stängas av med **Visa ändprofilernas namn** under *Egenskaper*. Meddelandena om ändar som inte passar, och panelerna för skarvar och koppling, nämner båda ändarna med sina ändprofiler.
- En banritning har en meny **Rita**, efter *Egenskaper*, med **Gångvägar** och **Zoner**. Panelen för det som ritas kommer först i sidopanelen.
- **Zoner** för träffen: en *reserverad yta*, till exempel för en annan bana, och en *publik yta*, där besökare får vara. De ritas med sina hörn eller läggs till efter mått. Deras text skrivs så stor som får plats i dem, och deras mått bredvid dem, liksom för lokalens spärrade ytor. En modul på en reserverad yta är ett fel, på en publik yta en varning.
- **Gångvägar längs modulernas sidor**: ett klick nära en sida av en modul lägger till en gångväg längs den, utanför operatörsytorna. Den ritas som ett band, utan mittlinje, följer modulen när banan ändras, och en modul som kopplas eller sätts in bredvid får en gångväg längs samma sida. Gångvägar kan fortfarande ritas fritt.
- En modul med **duck-under** får en gångväg genom den, i rät vinkel mot spåret, när den placeras. Den ritas också svagt över modulen, så att det syns var man går under.

## Version 0.27.3
Utgiven 2026-12-17
- Gångvägar är lika breda som sin bredd i ritningen vid varje zoomnivå och vid utskrift. De var lika många bildpunkter breda på skärmen som sin bredd i millimeter.
- En gång mellan två moduler mäts mellan själva modulerna, inte från deras operatörsytor. En operatörsyta som ligger på en annan modul eller överlappar en annan moduls pekas fortfarande ut.

## Version 0.27.2
Utgiven 2026-12-17
- Underhållsuppdatering.

## Version 0.27.1
Utgiven 2026-12-17
- <registry>När du väljer *Vems moduler* du arbetar med i Modulregistret kommer appen ihåg valet och väljer samma igen nästa gång, också efter att appen har stängts. De moduler som senast hämtades för en ägare visas direkt medan de hämtas på nytt, och också när Modulregistret inte kan nås.</registry>
- Menyn **Senaste** börjar med **Rensa senaste…**, som frågar hur många av de senaste filerna som ska behållas (10 om du inte ändrar det), och **Ta bort utkast…**, som tar bort de utkast som är sparade, och även de med osparade ändringar bara om du kryssar i det.
- Minsta gångbredd och gångvägarnas bredd anges i centimeter, inte meter. En bredd på 2 m eller mer i en sparad banritning eller lokalritning, inskriven i centimeter i meterfältet, läses som centimeter: 80 m blir 80 cm.
- Medan gångvägar ritas tar Delete-tangenten bort gångvägen som just ritats. För att välja en gångväg och ta bort den med Delete-tangenten slutar du först rita.
- I modulredigeraren har ett spår en meny när du högerklickar på det: **Dela** delar det i egna spår vid dess punkter, där andra spår grenar av från det, vid enkla och dubbla korsningsväxlar och där det korsar modulens kontur, men inte vid spårkorsningar; **Spår…** visar panelen *Spår*. **Dela** finns också i panelen *Spår*. Delarna förblir sammanfogade, så att de kan få olika spårvidder eller stationsspår.

## Version 0.27.0
Utgiven 2026-12-17
- Gångvägar för lokförarna kan ritas i en banritning: klicka på **Gångvägar** i toppraden och klicka sedan på gångvägens hörn. En gångväg fäster med sin kant mot modulernas kanter, och mot andra gångvägar, så att gångvägarna hänger ihop.
- En gångväg är lika bred som minsta fria avstånd mellan modulerna och följer med när det ändras, om den inte får en egen bredd; en gångväg smalare än minsta fria avstånd är en varning under *Kontroller*. Klicka på en gångväg för att ändra dess bredd eller etikett, eller ta bort den.

## Version 0.26.2
Utgiven 2026-12-16
- En utskriven ritning fyller det papper som väljs vid utskrift, t.ex. A1 eller A0, inte bara A4; i en banritning växer spåren med papperet som allt annat.

## Version 0.26.1
Utgiven 2026-12-16
- Menyerna i toppraden är vanlig text som Start, Katalog och Inställningar bredvid dem, utan pilar, och deras val är vanliga rader, inte knappar; en meny är lika bred som sitt bredaste val.
- En ny meny **Senaste** i toppraden visar utkasten, det senast ändrade först, och de senast öppnade filerna: ritningen du arbetade med senast, till exempel en layoutritning, är ett val bort från varje sida. De senaste filerna har flyttat dit från startsidan.
- Menyn **Arkiv** finns i toppraden på varje sida, med **Öppna…** och undermenyerna **Ny** (modul, ändprofil, lokalritning, banritning) och **Importera** (modul eller ändprofil från DXF<registry>, moduler från Modulregistret</registry>); en redigerare lägger till det som gäller dess ritning under dem. Knapparna på startsidan är borta.
- **Rensa senaste filer** i menyn *Senaste* glömmer de senast öppnade filerna, utan att röra dem.
- **Släng alla utkast**, i menyn *Senaste* och på startsidan, slänger alla utkast på en gång; den frågar först om några har osparade ändringar.
- <registry>Modulregistrets val i menyn *Arkiv* visas också utan giltig API-nyckel, men kan inte väljas förrän nyckeln har godtagits.</registry>
- <registry>En ritning som sparats i Modulregistret räknas som sparad, också när den öppnades från en fil.</registry>
- I en banritning ritas spåren en pixel breda på skärmen, och vid utskrift så tunna som skalan kräver för att en stations spår ska gå att skilja åt i stället för att bli ett blått band: ju större lokal, desto tunnare, ner till ungefär 0,08 mm.
- I en banritnings listor kallas en modul så som den skrivs på den: dess namn med beteckningen efter, t.ex. *Tellby SFjä 7900*.

## Version 0.26.0
Utgiven 2026-12-16
- En moduls namn skrivs på den, med prefix och nummer, t.ex. *SFjä 7900*, under namnet i stället för ägarna; utan prefix står ägarna under som förut. Ett namn som skulle nå utanför en böjd eller oregelbunden modul görs mindre så att det stannar på den.
- I en banritning skrivs ett namn som inte kan läsas på sin modul i en etikett bredvid den, med en linje till modulen, där den inte täcker någon modul, något hinder eller någon annan etikett. Dra en etikett dit den passar bäst; den följer sedan sin modul. I rutan *Vald modul* väljer **Namnet skrivs** mellan på modulen, i en etikett och där det får plats, och **Placera etiketten på nytt** sätter tillbaka en flyttad etikett. Etiketternas textstorlek finns i banritningens *Egenskaper*.
- En böjd modul kan ritas med raka långsidor, från ändplattans hörn till ändplattans hörn, under **Långsidor** på sidan *Ny modul*. En sida som kommer för nära ett spår noteras.
- En modul som inte ritats från mått, t.ex. en station som ritats för hand eller importerats, får sin längd mätt längs spåret från den ena ändplattan till den andra, utan att backa eller svänga skarpt, och namnet centreras på det spåret.

## Version 0.25.2
Utgiven 2026-12-15
- I en banritning finns en sökruta ovanför modulerna som begränsar listan till dem vars namn, beteckning, paket, ägare eller station innehåller varje ord du skriver, oavsett versaler och med eller utan accenter. En modul med beteckning listas med den, så "Salsborg" hittar "HLin 0001 Salsborg förgrening".
- I modulredigeraren kan en markerad ändplatta flyttas längs sin linje genom att dra den, göras bredare eller smalare genom att dra ett hörn eller med **Plattans bredd** i panelen *Ändar*, och tas bort med **Ta bort ändplattan**. Sidorna följer plattans hörn, och dess ändar blir kvar där spåren når den.

## Version 0.25.1
Utgiven 2026-12-15
- Menyerna *Arkiv* och *Egenskaper* och *Ångra* och *Gör om* finns i den blå raden överst, i ordningen Start, Arkiv, Katalog, Egenskaper, Inställningar, och ritningens namn och om den är sparad i webbläsaren står mitt i den, efter menyerna på en smal skärm. Raden under den blå raden är borta, så ritningen får mer plats.
- Ett spårelement som inte är en del av något spår i modulens lista med spår är inte längre ett problem: spår som till exempel sidospår kan utelämnas ur listan. Ett spår utan spårelement är det fortfarande.

## Version 0.25.0
Utgiven 2026-12-15
- Varje redigerare har en menyrad ovanför ritningen. *Arkiv* har det som panelen *Arkiv* hade, Spara, Spara som…, Släng utkastet och resten, och *Skriv ut*. *Egenskaper* har det du anger när du börjar på en ritning och sällan ändrar, till exempel en moduls namn och ägare eller lokalen en banritning använder. Panelen *Arkiv*, banritningens paneler *Bana* och *Placera moduler* och modulens panel *Egenskaper* är borta, så panelerna är för själva ritningen.
- I en banritning finns *Ångra* och *Gör om* i menyraden, och hur en vald skarv eller fri ände passar visas i panelen *Koppling*, som bara visas då. Linjerna kommer närmast ritningen och modulerna som inte är placerade efter dem.
- I en banritning finns en modul antingen i banan eller i listan över moduler som inte är placerade, aldrig mitt emellan. En modul som inte längre kan placeras, till exempel en som blivit ensam i en egen linje eller en vars ände försvunnit ur dess ritning, går tillbaka till listan över moduler som inte är placerade, även i en ritning som sparats tidigare. De andra står kvar där de står. Meddelandet om att en modul har förlorat sin plats finns inte längre.

## Version 0.24.1
Utgiven 2026-12-15
- Varje ände av en modul har en bokstav, A, B, C …, som skrivs vid den i modulredigeraren och i banritningar. I en banritning kallas en ände bara vid sin bokstav, till exempel *Charlottendal, C*, så du behöver inte längre gissa vilken ände som menas. En ändplatta som ett spår når får sin bokstav även innan den har en ändprofil.
- En ritning sparas aldrig i en fil för en annan sorts ritning, till exempel en banritning i en lokalritnings fil: du får frågan var den ska sparas, med ett namn av rätt sort.
- Versionsnyheterna nämner inte längre ändringar som senare ändrats igen.

## Version 0.24.0
Utgiven 2026-12-15
- En modul har ett antal ben, i sina egenskaper. Lämnas det tomt uppskattas det: inga för en duck-under eller en modul kortare än 500 mm, annars fyra.
- I en banritning är två moduler ihopkopplade med varandra som båda har färre än två ben en varning, eftersom de inte kan stå.

## Version 0.23.2
Utgiven 2026-12-15
- I modulredigeraren ligger *Ingen ändprofil* först i listan över ändprofiler för en ändplatta, där den är lätt att hitta när du vill ta bort en.
- Ett spår som är markerat som *Framtida utbyggnad* ritas som alla andra spår, med ett kryss vid sin ände vid ändplattan, som inte kopplas till andra moduler.

## Version 0.23.1
Utgiven 2026-12-14
- I en banritning kopplas moduler vid varje ändplatta som spår når, även innan ändplattorna har fått ändprofiler, som i en modul som har importerats från en ritning. Då kontrolleras i stället hur spåren ligger i linje. Tidigare kunde en sådan modul inte kopplas till något.
- När en modul inte kan placeras någonstans talar meddelandet om den verkliga orsaken.
- Moduler kopplas med spåren i linje, även när ett spår inte ligger mitt i sin ändprofil. 1F480 och 1F280, som båda har spåret 140 mm från ena sidan, passar nu ihop; förut markerades de som att de inte passade och placerades 100 mm fel i sidled.
- Två ändprofiler passar (grönt) när minst två skruvhål stämmer överens, landskapet stämmer, och spåren har samma spårvidd och c/c-avstånd. Utan landskapet är skarven gul, och utan skruvhålen behövs skruvtvingar. Två likadana asymmetriska ändprofiler som är vända mot varandra är gula.

## Version 0.23.0
Utgiven 2026-12-14
- I en banritning visar *Kopplad till* vid den valda modulen under *Linjer* vilken ände den är kopplad till, och du kan välja vilken annan fri ände som helst, t.ex. en av en stations tre ändar. Modulen flyttas genast dit, med det som sitter ihop med den.
- En modul som läggs till kopplas alltid till linjen. Rutan för att börja en separat linje ligger för sig, och varje linje har en egen ruta för att lägga till en modul sist.

## Version 0.22.0
Utgiven 2026-12-14
- I en banritning ligger listan över moduler och linjernas listor sida vid sida, och var och en rullas för sig, så att en modul bara behöver dras en kort bit från den ena till den andra.
- Dra en modul från sin linje tillbaka till listan över moduler för att ta ut den.
- Knapparna för att lägga till moduler finns under *Lägg till moduler*, som är hopfällt när det finns moduler.

## Version 0.21.0
Utgiven 2026-12-14
- En bana byggs med listor: under *Linjer* har varje linje och varje gren en lista över sina moduler. Dra in moduler från listan över moduler, upp och ner och mellan linjer, eller använd pilarna. Ritningen följer listorna.
- Moduler kan läggas i vilken ordning som helst, oavsett om de passar. Hur varje skarv passar märks bara ut, så att du kan titta på det när du vill.
- Listorna förblir som du har ordnat dem, och en station som flyttas tar med sig sina grenar.
- I ritningen drar du en modul eller ankarmärket för att flytta allt som sitter ihop med den, och den runda pilen vid ankarmodulen för att vrida det.

## Version 0.20.0
Utgiven 2026-12-14
- Dra en modul för att flytta allt som sitter ihop med den. Klicka på en skarv för att dela den eller sätta in en modul där. En placerad modul kan vändas, byta plats med sin granne eller tas ut.
- Varje skarv är märkt med hur den passar, och *Kontroller* listar vad som är fel, till exempel moduler som överlappar varandra och gångar som är för smala.
- *Modulernas ordning* listar de placerade modulerna i den ordning de är kopplade, med sina grenar.
- *Uppbyggnadsmått* talar om var en grupp av moduler ska stå, mätt från väggar eller pelare. *Skriv ut* ger lokalen med alla moduler på en sida.

## Version 0.19.0
Utgiven 2026-12-12
- I en lokalritning placeras och storleksbestäms pelare, inredning och spärrade ytor av alla former exakt genom att du skriver in deras mått. En rektangel har bredd, djup och vridning, och placeras med sin mitt eller med hörnet som du har mätt från väggarna; alla andra former har en tabell med sina hörn. Hörnen är numrerade i ritningen.
- *Lägg till med mått* lägger till en pelare, inredning eller spärrad yta utan att du klickar i ritningen.
- Tabellen över väggar visar alla siffror i X och Y.

## Version 0.18.0
Utgiven 2026-12-12
- *Ny banritning…* på startsidan: välj en lokalritning och lägg till moduler från filer, ett ZIP-arkiv eller en mapp. Välj en modul för att rätta den i modulredigeraren, och ta tillbaka ändringarna till banritningen med *Uppdatera banritningen*.
- <registry>I en banritning hämtar *Hämta från en träff…* alla moduler som är anmälda till en träff, även de utan ritning, som du kan rita. En rättad modul sparas i Modulregistret och läses tillbaka till banritningen.</registry>
- <registry>*Moduler i Modulregistret…* på startsidan: sök en ägare, öppna en moduls ritning från registret eller skapa en som saknas, och ladda upp den, utan filer däremellan.</registry>
- <registry>*Spara i Modulregistret som…* i panelen *Arkiv* sparar en egen ritning som ritningen av en ändprofil, modul eller möteslokal som finns där.</registry>
- <registry>API-nyckeln i *Inställningar* kontrolleras med Modulregistret när du sparar den. Funktioner och hjälp för registret visas bara med en giltig nyckel.</registry>
- Två hörn eller punkter i en ritning kan ligga på samma ställe, till exempel medan du skriver X och Y för ett nytt hörn ett i taget; tidigare stoppade det sidan. En linje utan längd listas i problemlistan, eller för en ändprofil under *Härledda egenskaper*, tills du flyttar eller tar bort en av dess punkter.

## Version 0.17.1
Utgiven 2026-12-11
- Ett fel på en sida stoppar inte längre appen: sidan visar *Något gick fel* och erbjuder *Rapportera problemet*. Rapporten innehåller felet och, om du vill, ritningen som den senast sparades automatiskt. Ladda ner den och skapa ett ärende på GitHub, ifyllt med felet; dra rapportfilen till det. En rapport sparas, även efter en omladdning, tills du tar bort den: felknappen i fältet överst öppnar den.

## Version 0.17.0
Utgiven 2026-12-11
- En modul vars ändprofil bara nuddar sin ändplatta, till exempel två ändprofiler som inte båda får plats på en platta, öppnas igen i stället för att stoppa appen. Problemlistan visar vilken ände som har ett spår utanför sin ändplatta.
- På en modul med ritade spår, till exempel en importerad från en DXF- eller SketchUp-fil, placeras en ändprofil du väljer, lägger till eller byter för en ändplatta där dess spår möter spåren som är ritade till plattan, även vänd om det är så den passar. Ett dubbelspår med 46 mm och ett med 57 mm på samma platta får var sin ändprofil.
- *Intern ändplatta* i panelen *Ändar*: för en platta som kopplas till en viss annan modul, till exempel nästa del av en station byggd som flera moduler, utan standardändprofil. Den behöver ingen ändprofil, och i en banritning kommer skarven att kontrolleras genom att spåren ska linjera.
- *Spårvidd* i panelen *Spår*: spårets spårvidder, till exempel H0, H0m eller H0e, och två för spår med blandad spårvidd på tre räler. Smalspår ritas i en ljusare ton.
- *Framtida utbyggnad* i panelen *Spår*: ett spår som ska fortsätta på en modul som inte är byggd än behöver ingen ändprofil där det slutar vid en ändplatta.
- Att spara en ritning vars fil har ändrats på disken, till exempel av OneDrive, försöker först spara den på samma ställe igen och frågar var den ska sparas bara om det misslyckas.
- SketchUp-användare kan ladda ner verktyget *skp2module* från sidan *Importera modul från DXF* och släppa sina SketchUp-filer på det för att få modulritningar.
- Sidans titel är på det språk du har valt, även på sidor som saknade titel, och sidan för en okänd adress är översatt.

## Version 0.16.3
Utgiven 2026-12-11
- Att spara en ritning vars fil har ändrats på disken sedan den öppnades misslyckas inte längre: appen frågar i stället var den ska sparas. Felmeddelanden för filer slutar inte längre med "undefined".

## Version 0.16.2
Utgiven 2026-12-11
- Underhållsuppdatering.

## Version 0.16.1
Utgiven 2026-12-08
- Radie och vinkel för en kurvmodul skrivs under spåret, vridna som modulens namn, så att de inte längre täcker namn och ägare.
- Ritningar sparas med tal avrundade till fyra decimaler, så 499,99999999999994 mm sparas som 500. Filer öppnas som förut, och en ändprofil som importeras från en fil sparad av den här versionen tas inte för en ändring av den i din katalog.

## Version 0.16.0
Utgiven 2026-12-07
- *Importera ändprofil från DXF…* på startsidan ritar om en ändprofil i din katalog från standardens ritning, sparad som DXF-fil: ändplattans form med dess bågar, dess spår och dess skruvhål. <registry>Ändprofilen behåller sin beteckning, standard och referens i Modulregistret, och sidan visar den bredvid ändprofilen som den är nu. Öppna den i redigeraren för att kontrollera den, och ladda upp den till Modulregistret därifrån, även för att ersätta en ritning som registret redan har.</registry>

## Version 0.15.0
Utgiven 2026-12-07
- *Importera modul från DXF…* på startsidan gör en modulritning av en modul som ritats i ett CAD-program, till exempel SketchUp, och sparats som DXF-fil: dess kontur, ändplattor, sektioner, arbetsytor och spår. Varje ändplatta får sedan sina ändprofiler, valda bland standardens ändprofiler som passar spåren som ritats fram till den.
- Där två spår korsar varandra markerar du korsningen och väljer i panelen *Korsning* om den är en vanlig korsning, en *Enkel korsningsväxel* eller en *Dubbel korsningsväxel*; *Andra sidan* flyttar en enkel korsningsväxel till den andra trubbiga vinkeln. Korsningsväxlar ritas som streck bredvid spåren.
- Vändskivor: en importerad cirkel av en vändskivas storlek som spår möter ritas som en vändskiva. Markera den för att ändra *Diameter* och *Spårvinklar*, eller dra i dess kant för att flytta den; spåren slutar vinkelrätt mot kanten.
- *Visa ändprofiler* i panelen *Redigera* ritar varje ändprofil bredvid sin ändplatta, sedd utifrån modulen, och *Ändprofil saknas* bredvid varje platta utan ändprofil, även vid utskrift, så att ritningen kan skickas till modulens ägare för att bekräftas eller rättas.
- En ändplatta utan ändprofil visas i problemlistan tills den får en.

## Version 0.14.0
Utgiven 2026-12-02
- En moduls spår ritas med verktyget *Spår*, punkt för punkt, som linjer mellan punkterna. Punkterna fäster mot spårens ändar, mot andra spårs punkter och linjer och mot ändprofilernas spårlägen; dubbelklick eller Enter avslutar spåret. Ett spår som börjar eller slutar på ett annat spår, även mellan dess punkter, grenar av från det som en växel.
- Panelen *Spår* listar det valda spårets punkter, på tiondels millimeter, där punkter kan skrivas in, läggas till och tas bort. Punkterna kan också dras i ritningen; spår som är anslutna där följer med.
- *Parallellt spår* i panelen *Spår* kopierar det valda spåret till vänster eller höger på ett angivet spåravstånd, som hålls även i brytpunkterna.
- *Fästrutnät* och *Mät från* i panelen *Redigera*: punkter fäster mot ett rutnät med vald delning, och lägen skrivs in och visas i millimeter från ett hörn av modulen, det nedre vänstra om du inte väljer ett annat.
- En moduls kontur ritas som en valfri polygon med verktyget och panelen *Kontur*: lägg till hörn, dra eller skriv in dem och ta bort dem. *Lägg till ändplatta* sätter en ändplatta på valfri rak sida, även en vinklad.
- I panelen *Ändar* placeras ändprofiler *Från övre kanten*, samma mått i båda ändarna, och flera ändprofiler kan sitta på en platta med *Lägg till ändprofil*.
- En stationsmodul kan göras utan genomgående spår: välj *Driftplats* på sidan *Ny modul*, eller bocka ur *Rita genomgående spår* i panelen *Ändar*. Varje spår i ändprofilen får då ett kort *Rakt spår från ändarna* (20 mm om du inte ändrar det), vars inre ände är där stationens spår ansluts.
- Panelen *Spårplan* visar den totala längden på modulens spår. Spåren kontrolleras: växlar som inte kan byggas, spår som slutar vid en ändplatta utanför ändprofilens spår och spår i ändprofilen som inget spår ansluter till, t.ex. *Ände B, övre spåret har inget spår anslutet*. Problemen visas i problemlistan och markeras i ritningen.
- En modul vars spår eller kontur du har ritat för hand ritas inte längre om från sin mall.
- Rälssystemet hör till varje ände av en modul, inte till ändprofilen: bocka i *Tvåräls*, *Treräls* eller båda i panelen *Ändar* för hur änden är kopplad. Ändar i äldre filer behåller vad deras ändprofil angav.
- Ändprofilredigeraren kan göra en profil *Symmetrisk från vänster* eller *Symmetrisk från höger*.
- Varje panel kan fällas ihop till sin rubrik med pilen i dess övre högra hörn och förblir ihopfälld, även i de andra redigerarna. En varningsskylt på en panel visar att det finns något att rätta i den.
- En laddningsring visas medan ditt arbete återställs när appen startar.

## Version 0.13.1
Utgiven 2026-12-01
- I ändprofilredigeraren mäter *Mät från* *RÖK och mittlinjen* i sidled från plattans mitt som den är nu, så mitten stannar i mitten när ena sidan av plattan har breddats. Höjder mäts fortfarande från RÖK.
- *Ersätt hål* i panelen *Redigera* i ändprofilredigeraren tar bort alla skruv- och styrstiftshål och lägger till dem från ändprofilen som är vald i *Hål från*, en ändprofil i samma standard. Hål som inte ryms helt inom plattan utelämnas.
- Avdelaren mellan ritningen och panelerna i redigerarna kan dras, eller flyttas med piltangenterna, för att ge panelerna mer eller mindre bredd; dubbelklick går tillbaka till standardbredden. Bredden kommer ihåg, och med mer bredd staplas panelerna i kolumner, så det blir mindre att rulla.
- En ny appikon.

## Version 0.13.0
Utgiven 2026-11-30
- Sidan *Katalog* har flikar för *Standarder* (var och en med sina tillägg under sig), *Ändprofiler* (med undantag) och *Lokaler*, och listar allt efter skala (den största först), sedan standard, sedan ändprofil eller lokal, liksom listorna att välja i på andra ställen.
- <registry>*Hämta från Modulregistret* importerar direkt, utan förhandsvisning att välja i: registret är sanningen, och fel rättas där.</registry>
- *Lagring i den här webbläsaren* finns nu på välkomstsidan i stället för i *Inställningar*, eftersom den gäller alla dina data i webbläsaren: utkast, senaste filer, katalog och inställningar.
- <registry>Katalogen har *Lokaler*: *Hämta från Modulregistret* tar också in möteslokalerna i landet i *Inställningar*, med deras lokalritningar. *Skapa ritning* ritar en lokal som saknar ritning, med dess namn, adress och referens i registret.</registry>
- <registry>En lokalritning kan sparas i din katalog med *Spara i min katalog*, och en ritning av en av registrets lokaler laddas upp med *Ladda upp till Modulregistret*, om registret tillåter dig att redigera lokalen.</registry>
- Ett skruvhål i en ändprofil är för en *skarvbult* eller en *styrpinne*, och kan markeras som *valfritt* när standarden rekommenderar men inte kräver det. Hål för styrpinnar fylls med grått och valfria hål ritas prickade. Styrpinnar i tidigare filer öppnas som hål för styrpinnar.
- En banritning räknar bara obligatoriska hål för skarvbultar när den kontrollerar om två ändar kan skruvas ihop, och nu räcker det att två hål stämmer (tidigare tre).
- Lokalritningar sparas som *.locality.json* och banritningar som *.layoutdrawing.json*. Filer som heter *.hall.json* eller *.hallplan.json* (till och med version 0.12) öppnas fortfarande och sparas under det nya namnet.
- Varje fil som Modulritaren sparar innehåller versionen av Modulritaren som sparade den.
- Den gemensamma modellen, filformatet och ritningsvyerna kommer nu från paketen Tellurian.Trains.Models, gemensamma med de andra Tellurian Trains-apparna. Filer läses och skrivs som förut.
- En ändprofil eller lokalritning som sparas med *Spara som…* med en ny beteckning eller ett nytt namn blir en ny ändprofil eller lokalritning med ett eget id, och båda visas bland de senaste filerna. <registry>Originalfilen lämnas orörd, och Modulregistret får den nya som en ny ändprofil eller lokalritning.</registry> Moduler behåller sitt id.
- En modul kan ritas med sina ändplattor innan den har ändprofiler: välj *Ingen än: bara ändplattor* på sidan *Ny modul* och ange plattornas bredd. Klicka i modulredigeraren på en ändplatta och välj dess ändprofil i panelen *Ändar*. En ändprofil får vara smalare eller bredare än sin platta: den del som ligger utanför plattan ritas inte och kontrolleras inte när moduler kopplas ihop i en banritning.
- En annan ändprofil i en ände behåller ändplattans bredd; tidigare fick modulen den nya ändprofilens bredd.
- Ett spår i en ändprofil är *Tvåräls*, *Treräls* eller *Två- och treräls*: ett trerälsspår som även tvårälsmateriel kan köra på. En banritning är tvåräls om den inte säger treräls, och en tvårälsbana tar två- och trerälsmoduler bara om den tillåter dem. Skarvar kontrolleras mot banans rälssystem i båda ändarna, och moduler som inte passar banans rälssystem rapporteras.
- Menyraden stannar överst i fönstret när du rullar en lång sida.

## Version 0.12.0
Utgiven 2026-11-28
- Ändprofilsredigeraren anger *Spårhöjd* och för varje spår dess *Höjd från spårets underkant*, i stället för plattans kanter under rälsöverkant. När spårhöjden ändras flyttas den del av plattan som spåret vilar på.
- Ändprofilsredigeraren varnar för spår som överlappar varandra (utom ett spår med dubbel spårvidd som delar en räl), skruvhål som överlappar varandra eller ett spår, och ett spår som inte vilar på plattan.
- <registry>När Modulregistret inte kan nås berättar meddelandet varför: inget nätverk, webbläsaren blockerade svaret, inget svar i tid eller ett fel från registret.</registry>
- <registry>När ändprofiler importeras är en nyare version av en profil du redan har förbockad, och profiler från Modulregistret uppdateras alltid från det.</registry>
- En ny version av filformatet, gemensam med de andra Tellurian Trains-apparna: om en modul har en duck-under, är en ändstation och vilka spårvidder den har räknas fram ur ritningen i stället för att sparas. Filer från tidigare versioner läses som förut.

## Version 0.11.1
Utgiven 2026-11-26
- Knappar som läser eller sparar data visar en snurra medan de arbetar, och sidans övriga sådana knappar väntar tills de är klara.
- <registry>Standarder från Modulregistret slås ihop med dina med samma namn, så att katalogen aldrig har två standarder med samma namn. Registrets uppgifter gäller i första hand.</registry>
- <registry>En standard som utökar en annan, t.ex. från Modulregistret, erbjuder ändprofilerna för den standard den utökar.</registry>
- En standard i din katalog har bara ett kortnamn, en skala och länder; spårvidden anges för varje spår i ändprofilerna. <registry>Efter hämtning från Modulregistret visas dess standarder inte längre som problem.</registry>
- En ny ändprofil föreslår spårvidden från standardens befintliga ändprofiler.

## Version 0.11.0
Utgiven 2026-11-26
- <registry>*Hämta från Modulregistret* på sidan *Katalog* hämtar in registrets standarder och ändprofiler för din skala och ditt land, att välja bland som när du importerar en katalogfil.</registry>
- <registry>Ändprofiler som registret saknar ritning av märks *ingen ritning*. *Skapa ritning* ritar en från mallen och behåller dess beteckning och referens i registret; till dess kan den inte användas på en modul.</registry>
- <registry>En ändprofil som du har ritat själv, med samma beteckning, standard och skala som en som registret saknar ritning av, blir registrets när du hämtar: den behåller din ritning, och moduler som använder den flyttas till den när du öppnar dem.</registry>
- <registry>*Ladda upp till Modulregistret* i panelen *Arkiv* sparar en ändprofilsritning i registret som en ny revision. Det kräver din API-nyckel i *Inställningar*, och registret måste tillåta dig att hantera ändprofiler.</registry>

## Version 0.10.0
Utgiven 2026-11-24
- Appen har inte längre någon egen katalog: katalogen är din. Importera en katalogfil (.catalogue.json) på sidan *Katalog*, t.ex. från din klubb; den tar med sig sina skalor, standarder, tillägg och kompatibilitetsundantag tillsammans med de ändprofiler du väljer. Alla poster kan ändras och tas bort.
- Ändprofiler i en modul som din katalog saknar listas i panelen *Arkiv*, där du kan spara dem i katalogen.
- Modulredigerare, panelen *Sektioner*: *Antal sektioner* delar modulen i sektioner som är lika långa längs spåret, i en kurva också med samma vinkel. *Gör lika långa* jämnar ut de sektioner modulen har. En sektionsgräns i en kurva kan också placeras med sin *Vinkel från kurvans början*.
- Bara en driftplats har spår i panelen *Spår*; en modul med linje får inga om du inte lägger till dem. Varje spårs beteckning skrivs i ritningen.
- Under en rubrik med prefix, som redan säger vem som äger modulen, utelämnas ägarnas namn.
- Kortkommandon fungerar var du än är på sidan i alla redigerare, utom när du skriver i ett fält: 1–9 väljer verktyg, 0 anpassar ritningen till vyn, Ctrl+Z och Ctrl+Y ångrar och gör om, Delete tar bort, piltangenterna flyttar markeringen 1 mm (10 mm med Shift) och Escape avbryter. Hjälpen för varje redigerare listar dem.
- En ny version av filformatet, gemensam med de andra Tellurian Trains-apparna. Filer från tidigare versioner läses som förut och sparas i den nya versionen.
- En ritning som inte kan läsas berättar varför, i stället för att stoppa redigeraren.
- Efter *Vänd kurvan* anpassas vyn till hela modulen igen.

## Version 0.9.0
Utgiven 2026-11-18
- Modulredigerare: en ny panel *Ändar*. Ge ände A eller ände B en annan ändprofil i modulens skala, så ritas modulen om med den. *Vänd* vänder en osymmetrisk ändprofils platta andra sidan ut; *Ändevändare* följer med av sig själv.
- *Vänd kurvan* i panelen *Redigera* får en kurvad modul att svänga åt andra hållet. Sektionsgränserna behåller sitt läge längs spåret; har ändplattan spåren vid sidan av mitten får du frågan först, eftersom deras brytpunkter flyttas.
- När du öppnar en modul uppdateras ändprofiler som har ändrats i din katalog. Panelen *Arkiv* visar vilka; spara modulen för att behålla dem i dess fil.
- Rubriken på en ändprofilritning utelämnar ord som upprepas, t.ex. *FREMO/H0-RE B96L* i stället för *FREMO/H0-RE H0 FREMO H0 B96L*.
- Hjälp: ett *?* på startsidan, i katalogen, i inställningarna och i varje panel i redigerarna öppnar hjälp om den, och många fält har en ledtråd under sig.
- Texterna säger *ändprofil* överallt, inte *platta*; hjälpen förklarar hur ändprofilen hänger ihop med modulgaveln.
- Informationssidan berättar vad den här förhandsversionen kan göra nu, och vad som inte är klart ännu.

## Version 0.8.0
Utgiven 2026-11-17
- Modulredigerare: dela en modul i sektioner. Välj *Sektionsgräns* och klicka där modulen delas; en rak sektionsgräns läggs till tvärs över spåret där. Sektionerna behöver inte vara lika långa, och deras längd längs spåret visas.
- Markera en sektionsgräns för att skriva dess exakta avstånd från början längs spåret, eller det exakta läget för var och en av dess punkter. Lägg till punkter för att få sektionsgränsen att bryta, och dra sektionsgränser och punkter i ritningen; ändarna stannar på modulens kant.
- Sektioner passar alltid ihop; ändprofiler jämförs bara där moduler möts i en banritning.
- Modulens identifiering ändras bredvid ritningen och kan ångras.

## Version 0.7.2
Utgiven 2026-11-17
- *Inställningar* berättar hur du får den webbläsare du använder att behålla dina inställningar och utkast, t.ex. som ett undantag i Firefox sekretessinställningar, med den här webbplatsens adress att kopiera.
- Exportera dina inställningar och ditt språk till en fil, och importera dem igen om webbläsaren har glömt dem, eller i en annan webbläsare.
- Informationssidan berättar var dina inställningar och utkast sparas.

## Version 0.7.1
Utgiven 2026-11-17
- Appen ber webbläsaren att behålla dina inställningar och utkast så fort den startar. *Inställningar* visar om webbläsaren behåller dem, och kan be den igen.

## Version 0.7.0
Utgiven 2026-11-17
- Lokalritningsredigerare: *Ny lokalritning…* på startsidan börjar med en rektangel. Rita andra väggar, dra hörn och väggar, eller skriv hörnen, väggarnas längder och bågar i panelen *Väggar*. Måtten anges i meter; du kan också skriva t.ex. 450 mm.
- Lägg till runda och fyrkantiga pelare, inredning, dörrar, nödutgångar och spärrade ytor. Markera något för att ändra storleken med dess handtag, och dra inuti det för att flytta det. Ett fästrutnät, 0,1 m om du inte väljer ett annat, gör det lätt att rita rektanglar.
- Dörrar stannar i sin vägg. En markerad dörr visar avstånden från hörnen till öppningen, som du också kan skriva.
- Markera dörrarna där moduler kan bäras in och ut; de får en blå dubbelpil. Nödutgångar är gröna, med en nödutgångsskylt som pekar mot utgången. Etiketter syns alltid överst.
- Lokalritningen visar sin golvyta och sin användbara golvyta: utan pelare, inredning, ytorna som ska hållas fria framför dörrar och spärrade ytor.
- *Skriv ut* skriver ut lokalritningen på en liggande sida, med storleken och golvytorna i mitten.
- Tal visas och skrivs som ditt språk skriver dem, t.ex. 12,5 på svenska och 12.5 på engelska.
- En knapp i övre högra hörnet av varje ritning visar hela ritningen igen, även för modulritningar.

## Version 0.6.0
Utgiven 2026-11-16
- Ny modul: ände B kan ha en annan ändprofil än ände A, även av en annan standard i samma skala, till exempel FREMO i ena änden och MMM i den andra. Markera modulen som ändevändare när en osymmetrisk ändprofil byter sida. En osymmetrisk ändprofil, som FREMO-H0-B96, speglas nu i ände B, så att den höga sidan stannar på samma sida om spåret och två sådana moduler passar utan avvikelser.
- Modulritningar visar typen av ändprofil som DWG- och SKP-ritningar gör: ändprofilens form viks in i modulen vid varje ände, mörk där profilen ligger över rälsöverkant och ljus där den ligger under. Ändprofilens namn står längs varje ände, inne i modulen.
- Ändprofiler har ett kortnamn, till exempel *B96*, som visas i modulritningar. Utan kortnamn visas beteckningen.
- Modulritningar fyller fönstret, med filåtgärderna bredvid, och kan skrivas ut: *Skriv ut* skriver ut ritningen ensam med modulens namn, anpassad till en liggande sida.
- En modul identifieras med ägarens FREMO-prefix och ett FREMO-nummer, till exempel *SFjä 012*, med ett namn eller med båda. Ett FREMO-nummer kräver prefixet; utan nummer behöver modulen ett namn. Ägarens fullständiga namn kan också anges; ägaren kan vara någon annan än du. Ange dem i *Ny modul* och ändra dem i rutan *Egenskaper* bredvid modulritningen. Appen visar FREMO-beteckningen tillsammans med namnet.
- Modulens FREMO-beteckning, till exempel *SFjä 7900*, eller annars dess namn, står på modulen, med ägarens namn i mindre text under. Texten går längs spåret, centrerad mellan ändarna, ovanför spåret som du läser den.

## Version 0.5.0
Utgiven 2026-11-15
- Ritningar sparas som vanliga JSON-filer, namngivna efter sin typ, till exempel *Station Nord.module.json* eller *FREMO-H0-B96.endprofile.json*. De öppnas i vilken JSON-redigerare som helst. Filer som sparats med de tidigare filändelserna (.tdmodule, .tdendprofile och så vidare) går fortfarande att öppna.
- Öppna och importera tar emot alla JSON-filer; appen läser typen ur innehållet. Andra JSON-filer i en mapp eller ett ZIP-arkiv hoppas över.
- Inställning för skala: välj skalan du arbetar i, så visas bara standarder och ändprofiler i den skalan, tillsammans med ditt land.

## Version 0.4.0
Utgiven 2026-11-15
- <registry>Sidan Inställningar, under Inställningar i toppmenyn: ditt användarnamn, landet du arbetar i och din API-nyckel för Modulregistret. Inställningarna sparas i webbläsaren, även efter uppdateringar, och sparas aldrig i filer.</registry>
- Ändringslogg: när du sparar en ritning registreras ditt användarnamn och datumet i den, en rad per person med det senaste datumet. Loggen visas i egenskapspanelen. Utan användarnamn registreras ingenting, och problemindikatorn visar en varning.
- Standarder som bara gäller i vissa länder, som MMM i Sverige, visas bara när du väljer ett av dessa länder i inställningarna; likaså deras tillägg och ändprofiler. Ritningar som använder dem öppnas som vanligt. Dina egna standarder kan ange sina länder.
- Startsidan visar inte längre versionsnumret; det finns i toppmenyn.

## Version 0.3.0
Utgiven 2026-11-15
- Informationssidan är nu första sidan, med avsnitten Allmänt och Webbläsare som stöds. Startsidan med utkast och senaste filer finns under Start i toppmenyn.
- Versionsinformation i appen: klicka på megafonen bredvid versionsnumret. Den visas på ditt språk.
- Problemindikator i toppmenyn: en grön bock, eller en röd symbol med antalet problem i dina egna katalogposter (standarder, tillägg och undantag för passning). Klicka på ett problem för att öppna posten och rätta den.
- Välj språk med flaggor i toppmenyn.
- Appen har ett namn på varje språk: Modulritaren, Module Draw, Modulzeichner och Modultegneren.
- De tyska texterna använder "du".
- Ikonerna fungerar även utan uppkoppling.

## Version 0.2.0
Utgiven 2026-11-15
- Första publika förhandsversionen, att prova på. Appen heter nu **Modulritaren** (Module Draw på engelska).
- En informationssida när appen startar, som också öppnas från "Modulritaren" i toppmenyn.
- Redigerare för ändprofiler: rita ändprofilens överkant efter en måttsatt ritning med linjer, bågar och avrundningar (med vilken sida avrundningens centrum ligger på), placera spår och skruvhål, med automatiska mått från RÖK eller från ändprofilens nedre vänstra hörn.
- Skriv ut en ändprofil på en liggande A4-sida, med mått i pappersstorlek och titeln "Standard Skala Beteckning".
- Skapa moduler från mallar, med ett vänta-meddelande medan modulen ritas, och visa ändprofiler, moduler och lokalritningar.
- Katalog med standarder och ändprofiler med egna standarder, tillägg och undantag för passning; importera ändprofiler från filer.
- Fortsätt arbeta: knapparna Spara, Redigera och Släng utkastet för varje utkast. Utkast sparas automatiskt i webbläsaren; spara dina ritningar till filer för att behålla och dela dem.
- Fungerar utan uppkoppling och kan installeras som en app; texter på engelska, svenska, tyska, danska och norska.

## Version 0.1.0
Utgiven 2026-11-13
- Första driftsättningen av appens grundstomme: kan installeras och fungerar utan uppkoppling.
