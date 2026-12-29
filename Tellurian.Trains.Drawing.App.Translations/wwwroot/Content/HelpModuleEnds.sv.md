# Ändar

Panelen *Ändar* visar modulens ändar och deras ändprofiler.

- **Ände A**, **Ände B**: välj en annan ändprofil i modulens skala, även av en annan standard, t.ex. FREMO i ena änden och MMM i den andra. Modulen ritas om med den nya ändprofilen; ändplattan behåller sin bredd.
- **Vänd** vänder ändplattan andra sidan ut, så att en osymmetrisk ändprofils höga sida hamnar på andra sidan av spåret. Bara osymmetriska ändprofiler kan vändas.
- **Rälssystem**: kryssa i *Tvåräls*, *Treräls* eller båda för hur änden är kopplad. Det avgör bara vilka moduler änden kan kopplas ihop med; inne i modulen är det bara spår. En ände kopplad för båda passar mot både en tvåräls- och en trerälsmodul, men en tvårälsbana tar den bara om den tillåter sådana moduler. En ny ände är tvåräls, eller som dess standard säger; en ände i en fil som sparades innan inställningen fanns visar vad dess ändprofil sa.
- **Ändevändare**: ikryssad när den osymmetriska ändprofilen ligger på olika sidor av spåret i de två ändarna. Den följer med när du vänder en ände; att kryssa i den vänder ände B.

## Ändplattor utan ändprofiler

En modul kan ritas med sina ändplattor innan den har ändprofiler: välj *Ingen än: bara ändplattor* på sidan *Ny modul* och ange plattornas bredd. En platta som inget spår når än visas här som **Ändplatta 1**, **Ändplatta 2**.

För en modul där linjen slutar väljer du *Ingen: ingen ändplatta* för ände B på sidan *Ny modul*. Modulen får bara en ändplatta, i ände A, och en rak kant i den andra änden, och spåren slutar vid stoppbockar före den kanten.

Varje ände har en bokstav, A, B, C …, som skrivs vid den inne i modulen och visas här som till exempel **Ände C**. I en banritning kallas en ände vid sin bokstav, så bokstäverna i ritningen är de som står i listorna. En ändplatta får sin bokstav så snart ett spår når den, även innan den har en ändprofil.

- Klicka på en ändplatta i ritningen för att markera den, och välj dess ändprofil här. Välj *Ingen ändprofil* för att ta bort den igen.
- **Från övre kanten** placerar ändprofilen längs plattan, på bråkdelen av en millimeter: hur långt ändprofilens övre kant ligger från modulens övre kant. Övre kanten är samma sida av modulen i båda ändarna, överkanten när modulen ritas med sin första ände till vänster, så du mäter på samma sätt i varje ände. En plattas första ändprofil placeras vid övre kanten, på 0, och en annan ändprofil som väljs i dess ställe behåller sitt avstånd.
- En ändprofil får vara smalare eller bredare än sin platta. Den del som ligger utanför plattan ritas inte och kontrolleras inte när moduler kopplas ihop i en banritning. Ett spår utanför plattan visas som ett fel.
- En platta utan ändprofil visas bland ritningens problem tills den får en. En modul som konverterats från en SketchUp-fil med en katalog har redan de ändprofiler som passar dess plattor; plattor där ingen eller flera passar lämnas åt dig att ange här.
- På en modul vars spår är ritade, till exempel en konverterad från en SketchUp- eller DXF-fil, placeras en ändprofil du väljer, lägger till eller byter där alla dess spår möter spår som är ritade till plattan och som ingen annan ändprofil på den möter, även vänd om det är så den passar. Bara när det inte finns någon sådan plats placeras den som beskrivs ovan. Spår markerade som *Framtida utbyggnad* passas inte.
- **Intern ändplatta**: kryssa i den för en platta som kopplas till en viss annan modul, till exempel nästa del av en station byggd som flera moduler, utan standardändprofil, ofta med spår som korsar den snett. Den behöver ingen ändprofil och visas inte bland problemen. I en banritning kontrolleras skarven i stället genom att spåren ska linjera: lika många spår, på samma ställen och i samma vinklar.

## Flytta, bredda och ta bort en ändplatta

Klicka på en ändplatta i ritningen för att markera den; dess hörn får handtag.

- Dra plattan för att flytta den längs sin linje, eller använd piltangenterna. Dra ett av dess hörn för att göra den bredare eller smalare på den sidan; hörnen fäster mot konturens hörn. **Plattans bredd** gör den så bred som du skriver, med mitten kvar. Där konturen fortsätter rakt bredvid plattan stannar plattan vid hörnet där den linjen slutar.
- Sidorna som möter plattan följer dess hörn, och dess ändar blir kvar där spåren når den, så att ändprofilerna behåller sin plats vid spåren.
- Bara en platta som möts av raka sidor kan flyttas eller breddas; en platta mellan böjda sidor blir kvar där den är.
- **Ta bort ändplattan**, eller Delete-tangenten, tar bort den markerade plattan och dess ändar: modulens sida går rakt över där den var. Spåren blir kvar som de är ritade. En moduls sista ändplatta kan inte tas bort.

## Flera ändprofiler på en platta

En ändplatta kan bära flera ändprofiler bredvid varandra, t.ex. linjen och ett sidospår av en annan standard. **Lägg till ändprofil** under en plattas ändprofiler lägger till en till, nedanför den nedersta, som en kopia av den sista, listad som en egen ände, t.ex. *Ände C*. Välj dess ändprofil och ange **Från övre kanten**: med en 296 mm bred ändprofil på 0 lämnar nästa på 300 4 mm mellan dem. Välj *Ingen ändprofil* för att ta bort en igen.

Spåren från alla ändprofiler på en platta går igenom till andra änden, parade i tur och ordning över modulen. Ett spår utan motsvarighet i andra änden ritas inte; rita det för hand.

## Spår mellan ändprofilerna

En modul ritas med sina spår rakt igenom mellan ändprofilernas spårlägen. En stations spår går sällan så, så avmarkera **Rita genomgående spår** för att rita modulen utan dem och rita dess spår själv. Varje ändprofils spår får då ett kort rakt spår från ändplattan, **Rakt spår från ändarna**, 20 mm om du inte ändrar det, som biten som löds fast vid ändplattan; dess inre ände, markerad med en ring, är där stationens spår ansluts, och ändras längden flyttas den med spåren som är anslutna där. Avmarkeringen gäller även när du ändrar eller lägger till ändprofiler, och det går att ångra. På sidan *Ny modul* ritar **Driftplats (station)** en ny modul så från början och gör den till en station.

## Sektionsgränser

När modulen ritas om behåller sektionsgränserna sitt läge längs spåret och sitt avstånd från ändplattornas mitt, och modulens namn och övriga egenskaper behålls. Med spåren mitt på ändplattan, enkel- eller dubbelspår, stannar gränsernas brytpunkter där de är. När en ändprofil har spåren vid sidan av mitten flyttas brytpunkterna i förhållande till spåren, och du får frågan före ändringen.

**Vänd kurvan** i panelen *Redigera* får en kurvad modul att svänga åt andra hållet; gränserna speglas med den.

Bara moduler som ritats från en mall kan få en annan ändprofil eller kurva; andra modulers ändar kan ändå vändas. Alla ändringar kan ångras.
