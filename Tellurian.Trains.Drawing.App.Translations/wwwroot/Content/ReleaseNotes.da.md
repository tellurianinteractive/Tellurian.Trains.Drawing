# Udgivelsesnoter

## Version 0.32.2
Udgivet 2026-12-31
- En layouttegning med flere linjer, der ikke er forbundet med hinanden, kan åbnes igen. Nogle gav en fejl, når de blev åbnet, afhængigt af hvilke moduler der havde navnet i en etiket ved siden af; intet i dem er gået tabt.
- Et importeret modul, der er et lige stykke efterfulgt af en kurve eller omvendt, får sine mål (længde, lige, radius, vinkel og bredde), når sporene følger den form.

## Version 0.32.1
Udgivet 2026-12-30
- Når du markerer et spor i tegningen, ruller panelerne til dets fremhævede række i panelet *Spor*.

## Version 0.32.0
Udgivet 2026-12-30
- **En del af et spor kan gøres til et stationsspor**, hvor du vil, også på et langt spor, som intet møder, og som **Del** ikke kan dele. Vælg det nye værktøj **Spordel**, eller højreklik på sporet og vælg **Markér en del…**, markér, hvor tog kan holde, eller skriv afstandene, og vælg spor. Resten af sporet forbliver tilsluttet.
- Det spor, der er markeret i tegningen, fremhæves i panelet *Spor*.

## Version 0.31.1
Udgivet 2026-12-30
- Et kurvemodul kan åbnes igen, efter at dets sektioner er ændret, eller det er tegnet om. Nogle blev gemt, men kunne derefter ikke åbnes og gav en fejl; nu kan de åbnes, som de er, og intet er gået tabt.

## Version 0.31.0
Udgivet 2026-12-29
- På siden *Nyt modul* kan ende B være **Ingen: ingen endeplade**, til et modul, hvor linjen ender. Det tegnes kun med en endeplade i ende A, og sporene ender ved sporstoppere.

## Version 0.30.1
Udgivet 2026-12-29
- **Tilføj endeplade** i panelet *Omrids* gør den markerede linje i omridset til endeplade, fra hjørne til hjørne, i stedet for at spørge om placering og bredde. Til en smallere plade tilføjer du først hjørner, hvor den skal begynde og slutte.
- En endeplade, der flyttes eller gøres bredere, stopper ved hjørnet, hvor dens linje slutter, så den ikke længere kan havne uden for modulets omrids.

## Version 0.30.0
Udgivet 2026-12-28
- **Rapporter ▸ Moduler pr. ansvarlig person** erstatter *Moduler pr. ejer*: den grupperes efter den person, der tager modulerne med til træffet, og det er ikke altid ejeren. Ejerne vises for hvert modul.
- **Ansvarlig person** kan angives for hvert modul i en anlægstegning, under *Valgt modul*. <registry>For moduler fra et træf i Modulregistret udfyldes den deltager, modulet er tilmeldt på; hent træffets moduler igen for at udfylde den for dem, du allerede har.</registry>

## Version 0.29.2
Udgivet 2026-12-28
- I Safari og Firefox fortæller menuen *Filer* og dens hjælp, hvordan du vælger mappen, når en fil gemmes: det er en indstilling i browseren.

## Version 0.29.1
Udgivet 2026-12-28
- Velkomstsiden fortæller, hvad Modultegneren kan nu, også anlægstegninger og spor på moduler, og linker til en ny side, *Hvorfor Modultegneren?*

## Version 0.29.0
Udgivet 2026-12-28
- **Modulgrupper**: moduler, der følger efter hinanden i en strækning, f.eks. en stations, kan gøres til en gruppe med et navn. Flyt eller vend et af dem, så følger hele gruppen med som ét stykke. En gruppe har sin egen række i *Strækninger* og et farvet bånd og sit navn i tegningen.
- Flere moduler i en anlægstegning vælges med Ctrl (Cmd på en Mac) eller Skift og et klik, i *Strækninger* og i tegningen. De tages ud sammen, og flyttes og vendes som ét stykke, når de følger efter hinanden i en strækning.
- **Rapporter ▸ Moduler pr. ejer** viser modulerne, der er placeret i anlægget, efter ejer, på A4-sider til udskrift.
- En zones hjørner har nummererede håndtag, der trækkes i tegningen, og et hjørne, du klikker på, vælges også i listen over hjørner. Det samme gælder inventar og spærrede områder i en lokaletegning.

## Version 0.28.4
Udgivet 2026-12-23
- I Safari kunne **Filer ▸ Åbn** vente for evigt, efter at en fil var valgt eller dialogen annulleret. Samme rettelse gælder overalt, hvor der vælges filer, f.eks. ved import.

## Version 0.28.3
Udgivet 2026-12-18
- En zones tekst holder sig inden for den, også når zonen er formet som et L, og bliver aldrig større end der er plads til. Zonens areal i kvadratmeter skrives under og vises i panelet *Zone*. Lokalets spærrede områder viser også deres areal.

## Version 0.28.2
Udgivet 2026-12-18
- En zone i en anlægstegning flyttes ved at trække den, hvor intet modul står. Dens mål kan derefter skrives ud fra, hvor den er.
- Mens gangveje tilføjes langs modulernes sider, fjerner endnu et klik på en side dens gangvej.

## Version 0.28.1
Udgivet 2026-12-18
- **Tegn ▸ Gangveje gennem duck-under** tilføjer en gangvej gennem hver duck-under på allerede placerede moduler, der mangler en, for eksempel i anlægstegninger lavet før 0.28.0.

## Version 0.28.0
Udgivet 2026-12-18
- I en anlægstegning følges modulernes endebogstaver af navnene på deres endeprofiler, længere inde på modulet. De kan slås fra med **Vis endeprofilernes navne** under *Egenskaber*. Meddelelserne om ender, der ikke passer, og panelerne for samlinger og sammenkobling nævner begge ender med deres endeprofiler.
- En anlægstegning har en menu **Tegn**, efter *Egenskaber*, med **Gangveje** og **Zoner**. Panelet for det, der tegnes, kommer først i sidepanelet.
- **Zoner** for træffet: et *reserveret område*, for eksempel til et andet anlæg, og et *publikumsområde*, hvor besøgende må være. De tegnes ved deres hjørner eller tilføjes efter mål. Deres tekst skrives så stor, som der er plads til i dem, og deres mål ved siden af, ligesom for lokalets spærrede områder. Et modul i et reserveret område er en fejl, i et publikumsområde en advarsel.
- **Gangveje langs modulernes sider**: et klik nær en side af et modul tilføjer en gangvej langs den, uden for operatørområderne. Den tegnes som et bånd uden midterlinje, følger modulet, når anlægget ændres, og et modul, der kobles til eller sættes ind ved siden af, får en gangvej langs samme side. Gangveje kan stadig tegnes frit.
- Et modul med **duck-under** får en gangvej igennem, vinkelret på sporet, når det placeres. Den tegnes også svagt hen over modulet, så det er tydeligt, hvor man går under.

## Version 0.27.3
Udgivet 2026-12-17
- Gangveje er lige så brede som deres bredde i tegningen ved hvert zoomniveau og ved udskrift. De var lige så mange skærmpixel brede som deres bredde i millimeter.
- En gang mellem to moduler måles mellem selve modulerne, ikke fra deres operatørområder. Et operatørområde, der ligger på et andet modul eller overlapper et andet moduls, bliver stadig vist.

## Version 0.27.2
Udgivet 2026-12-17
- Vedligeholdelsesopdatering.

## Version 0.27.1
Udgivet 2026-12-17
- <registry>Når du vælger *Hvis moduler* du arbejder med i Modulregistret, husker appen valget og vælger det igen næste gang, også efter at appen er lukket. De moduler, der senest blev hentet for en ejer, vises med det samme, mens de hentes igen, og også når Modulregistret ikke kan nås.</registry>
- Menuen **Seneste** begynder med **Ryd seneste…**, der spørger, hvor mange af de seneste filer der skal beholdes (10, medmindre du ændrer det), og **Fjern kladder…**, der fjerner de gemte kladder, og kun også dem med ikke-gemte ændringer, hvis du sætter kryds ved det.
- Mindste gangbredde og gangvejenes bredde angives i centimeter, ikke meter. En bredde på 2 m eller mere i en gemt anlægstegning eller lokaletegning, skrevet i centimeter i meterfeltet, læses som centimeter: 80 m bliver til 80 cm.
- Mens gangveje tegnes, sletter Delete-tasten den gangvej, der lige er tegnet. For at vælge en gangvej og slette den med Delete-tasten holder du først op med at tegne.
- I moduleditoren har et spor en menu, når du højreklikker på det: **Del** deler det i egne spor ved dets punkter, hvor andre spor grener af fra det, ved enkelte og dobbelte krydsningssporskifter og hvor det krydser modulets omrids, men ikke ved sporkrydsninger; **Spor…** viser panelet *Spor*. **Del** findes også i panelet *Spor*. Delene forbliver forbundet, så de kan få forskellige sporvidder eller stationsspor.

## Version 0.27.0
Udgivet 2026-12-17
- Gangveje for lokomotivførerne kan tegnes i en anlægstegning: klik på **Gangveje** i toplinjen, og klik så på gangvejens hjørner. En gangvej fastgøres med sin side til modulernes kanter og til andre gangveje, så gangvejene hænger sammen.
- En gangvej er lige så bred som mindste frie afstand mellem modulerne og følger med, når den ændres, medmindre den får sin egen bredde; en gangvej smallere end mindste frie afstand er en advarsel under *Kontroller*. Klik på en gangvej for at ændre dens bredde eller etiket eller slette den.

## Version 0.26.2
Udgivet 2026-12-16
- En udskrevet tegning fylder det papir, der vælges ved udskrift, f.eks. A1 eller A0, ikke kun A4; i en anlægstegning vokser sporene med papiret som alt andet.

## Version 0.26.1
Udgivet 2026-12-16
- Menuerne i toplinjen er almindelig tekst som Start, Katalog og Indstillinger ved siden af dem, uden pile, og deres punkter er almindelige linjer, ikke knapper; en menu er lige så bred som sit bredeste punkt.
- En ny menu **Seneste** i toplinjen viser kladderne, den senest ændrede først, og de senest åbnede filer: tegningen, du arbejdede med sidst, f.eks. en layouttegning, er ét valg væk fra hver side. De seneste filer er flyttet dertil fra startsiden.
- Menuen **Filer** er i toplinjen på hver side, med **Åbn…** og undermenuerne **Ny** (modul, endeprofil, lokaletegning, anlægstegning) og **Importér** (modul eller endeprofil fra DXF<registry>, moduler fra Modulregistret</registry>); en editor tilføjer det, der angår dens tegning, under dem. Knapperne på startsiden er væk.
- **Ryd seneste filer** i menuen *Seneste* glemmer de senest åbnede filer uden at røre dem.
- **Kassér alle kladder**, i menuen *Seneste* og på startsiden, smider alle kladder væk på én gang; den spørger først, hvis nogle har ikke-gemte ændringer.
- <registry>Modulregistrets punkter i menuen *Filer* vises også uden gyldig API-nøgle, men kan ikke vælges, før nøglen er godkendt.</registry>
- <registry>En tegning, der er gemt i Modulregistret, regnes som gemt, også når den blev åbnet fra en fil.</registry>
- I en anlægstegning tegnes sporene én pixel brede på skærmen og ved udskrift så tynde, som målestokken kræver, for at en stations spor kan skelnes i stedet for at blive et blåt bånd: jo større lokale, desto tyndere, ned til omkring 0,08 mm.
- I en anlægstegnings lister kaldes et modul, som det er skrevet på det: dets navn med betegnelsen efter, f.eks. *Tellby SFjä 7900*.

## Version 0.26.0
Udgivet 2026-12-16
- Et moduls navn skrives på det, med præfiks og nummer, f.eks. *SFjä 7900*, under navnet i stedet for ejerne; uden præfiks står ejerne under som før. Et navn, der ville nå ud over et buet eller uregelmæssigt modul, gøres mindre, så det bliver på det.
- I en anlægstegning skrives et navn, der ikke kan læses på sit modul, i en etiket ved siden af, med en linje til modulet, hvor den ikke dækker noget modul, nogen forhindring eller nogen anden etiket. Træk en etiket derhen, hvor den passer bedst; den følger så sit modul. I ruden *Valgt modul* vælger **Navnet skrives** mellem på modulet, i en etiket og hvor der er plads, og **Placer etiketten igen** sætter en flyttet etiket tilbage. Etiketternes tekststørrelse findes under anlægstegningens *Egenskaber*.
- Et buet modul kan tegnes med lige langsider, fra endepladehjørne til endepladehjørne, under **Langsider** på siden *Nyt modul*. En side, der kommer for tæt på et spor, noteres.
- Et modul, der ikke er tegnet ud fra mål, f.eks. en station tegnet i hånden eller importeret, får sin længde målt langs sporet fra den ene endeplade til den anden, uden at bakke eller dreje skarpt, og navnet centreres på det spor.

## Version 0.25.2
Udgivet 2026-12-15
- I en anlægstegning er der et søgefelt over modulerne, der begrænser listen til dem, hvis navn, betegnelse, pakke, ejere eller station indeholder hvert ord, du skriver, uanset store og små bogstaver og med eller uden accenter. Et modul med betegnelse vises under den, så "Salsborg" finder "HLin 0001 Salsborg förgrening".
- I moduleditoren kan en valgt endeplade flyttes langs sin linje ved at trække i den, gøres bredere eller smallere ved at trække i et hjørne eller med **Endepladens bredde** i panelet *Ender*, og slettes med **Slet endepladen**. Siderne følger pladens hjørner, og dens ender bliver, hvor sporene når den.

## Version 0.25.1
Udgivet 2026-12-15
- Menuerne *Filer* og *Egenskaber* og *Fortryd* og *Gentag* er i den blå linje øverst, i rækkefølgen Start, Filer, Katalog, Egenskaber, Indstillinger, og tegningens navn og om den er gemt i browseren står midt i den, efter menuerne på en smal skærm. Linjen under den blå linje er væk, så tegningen får mere plads.
- Et sporelement, der ikke er en del af noget spor i modulets liste over spor, er ikke længere et problem: spor som fx sidespor kan udelades af listen. Et spor uden sporelementer er det stadig.

## Version 0.25.0
Udgivet 2026-12-15
- Hver editor har en menulinje over tegningen. *Filer* har det, som panelet *Arkiv* havde, Gem, Gem som…, Kassér kladden og resten, og *Udskriv*. *Egenskaber* har det, du angiver, når du begynder på en tegning, og sjældent ændrer, fx et moduls navn og ejere eller det lokale, en anlægstegning bruger. Panelet *Arkiv*, anlægstegningens paneler *Anlæg* og *Placér moduler* og modulets panel *Egenskaber* er væk, så panelerne er til selve tegningen.
- I en anlægstegning er *Fortryd* og *Gentag* i menulinjen, og hvordan en valgt samling eller fri ende passer, vises i panelet *Sammenkobling*, der kun vises da. Linjerne kommer lige efter tegningen og de moduler, der ikke er placeret, efter dem.
- I en anlægstegning er et modul enten i anlægget eller i listen over moduler, der ikke er placeret, aldrig midt imellem. Et modul, der ikke længere kan placeres, fx et, der er blevet alene i sin egen linje, eller et, hvis ende er forsvundet fra dets tegning, går tilbage til listen over moduler, der ikke er placeret, også i en tegning, der er gemt tidligere. De andre bliver stående, hvor de står. Meddelelsen om, at et modul har mistet sin plads, findes ikke længere.

## Version 0.24.1
Udgivet 2026-12-15
- Hver ende af et modul har et bogstav, A, B, C …, der står ved den i moduleditoren og i anlægstegninger. I en anlægstegning kaldes en ende kun ved sit bogstav, for eksempel *Charlottendal, C*, så du ikke længere skal gætte, hvilken ende der menes. En endeplade, som et spor når, får sit bogstav, også før den har en endeprofil.
- En tegning gemmes aldrig i en fil til en anden slags tegning, fx en anlægstegning i en lokaletegnings fil: du bliver spurgt, hvor den skal gemmes, med et navn af den rette slags.
- Versionsnoterne nævner ikke længere ændringer, der senere blev ændret igen.

## Version 0.24.0
Udgivet 2026-12-15
- Et modul har et antal ben, i sine egenskaber. Står feltet tomt, anslås det: ingen for en duck-under eller et modul kortere end 500 mm, ellers fire.
- I en anlægstegning er to moduler samlet med hinanden, som begge har færre end to ben, en advarsel, da de ikke kan stå.

## Version 0.23.2
Udgivet 2026-12-15
- I moduleditoren står *Ingen endeprofil* først i listen over endeprofiler for en endeplade, hvor den er let at finde, når du vil fjerne en.
- Et spor, der er markeret som *Fremtidig udbygning*, tegnes som alle andre spor, med et kryds ved sin ende ved endepladen, som ikke kobles til andre moduler.

## Version 0.23.1
Udgivet 2026-12-14
- I en anlægstegning kobles moduler ved hver endeplade, som spor når, også før endepladerne har fået endeprofiler, som i et modul importeret fra en tegning. Så kontrolleres det i stedet, om sporene flugter. Før kunne et sådant modul ikke kobles til noget.
- Når et modul ikke kan placeres et sted, fortæller meddelelsen den virkelige årsag.
- Moduler kobles med sporene på linje, også når et spor ikke ligger midt i sin endeprofil. 1F480 og 1F280, som begge har sporet 140 mm fra den ene side, passer nu sammen; før blev de markeret som ikke passende og placeret 100 mm forkert sidelæns.
- To endeprofiler passer (grønt), når mindst to skruehuller stemmer overens, landskabet passer, og sporene har samme sporvidde og afstand fra midte til midte. Uden landskabet er samlingen gul, og uden skruehullerne skal der skruetvinger til. To ens asymmetriske endeprofiler, der er vendt mod hinanden, er gule.

## Version 0.23.0
Udgivet 2026-12-14
- I en anlægstegning viser *Koblet til* ved det valgte modul under *Strækninger*, hvilken ende det er koblet til, og du kan vælge en hvilken som helst anden fri ende, f.eks. en af en stations tre ender. Modulet flyttes straks dertil med det, der er koblet til det.
- Et modul, der tilføjes, kobles altid til strækningen. Feltet til at begynde en separat strækning ligger for sig, og hver strækning har sit eget felt til at tilføje et modul til sidst.

## Version 0.22.0
Udgivet 2026-12-14
- I en anlægstegning er listen over moduler og strækningernes lister side om side, og hver af dem rulles for sig, så et modul kun skal trækkes et kort stykke fra den ene til den anden.
- Træk et modul fra sin strækning tilbage til listen over moduler for at tage det ud.
- Knapperne til at tilføje moduler er under *Tilføj moduler*, som er foldet sammen, når der er moduler.

## Version 0.21.0
Udgivet 2026-12-14
- Et anlæg bygges med lister: under *Strækninger* har hver strækning og hver gren en liste over sine moduler. Træk moduler ind fra listen over moduler, op og ned og mellem strækninger, eller brug pilene. Tegningen følger listerne.
- Moduler kan lægges i enhver rækkefølge, uanset om de passer. Hvordan hver samling passer, markeres kun, så du kan se på det, når du vil.
- Listerne forbliver, som du ordner dem, og en station, der flyttes, tager sine grene med.
- I tegningen trækker du et modul eller ankermærket for at flytte alt, hvad der er koblet til det, og den runde pil ved ankermodulet for at dreje det.

## Version 0.20.0
Udgivet 2026-12-14
- Træk et modul for at flytte alt, hvad der er koblet til det. Klik på en samling for at dele den eller indsætte et modul der. Et placeret modul kan vendes, bytte plads med sin nabo eller tages ud.
- Hver samling er mærket med, hvordan den passer, og *Kontroller* viser, hvad der er galt, f.eks. moduler, der overlapper hinanden, og gange, der er for smalle.
- *Modulernes rækkefølge* viser de placerede moduler i den rækkefølge, de er koblet, med deres grene.
- *Opstillingsmål* fortæller, hvor en gruppe af moduler skal stå, målt fra vægge eller søjler. *Udskriv* giver lokalet med alle moduler på én side.

## Version 0.19.0
Udgivet 2026-12-12
- I en lokaletegning placeres og dimensioneres søjler, inventar og spærrede områder af enhver form nøjagtigt ved at skrive deres mål. Et rektangel har bredde, dybde og drejning og placeres med sin midte eller med det hjørne, du har målt fra væggene; alle andre former har en tabel over deres hjørner. Hjørnerne er nummereret i tegningen.
- *Tilføj efter mål* tilføjer en søjle, inventar eller et spærret område uden at klikke i tegningen.
- Tabellen over vægge viser alle cifre i X og Y.

## Version 0.18.0
Udgivet 2026-12-12
- *Ny anlægstegning…* på startsiden: vælg en lokaletegning, og tilføj moduler fra filer, et ZIP-arkiv eller en mappe. Vælg et modul for at rette det i moduleditoren, og tag ændringerne tilbage til anlægstegningen med *Opdatér anlægstegningen*.
- <registry>I en anlægstegning henter *Hent fra et træf…* alle moduler, der er tilmeldt et træf, også dem uden tegning, som du kan tegne. Et rettet modul gemmes i Modulregistret og læses tilbage i anlægstegningen.</registry>
- <registry>*Moduler i Modulregistret…* på startsiden: søg en ejer, åbn et moduls tegning fra registret, eller opret en, der mangler, og upload den, uden filer imellem.</registry>
- <registry>*Gem i Modulregistret som…* i panelet *Arkiv* gemmer en egen tegning som tegningen af en endeprofil, et modul eller et mødelokale, der findes der.</registry>
- <registry>API-nøglen i *Indstillinger* kontrolleres med Modulregistret, når du gemmer den. Funktioner og hjælp til registret vises kun med en gyldig nøgle.</registry>
- To hjørner eller punkter i en tegning kan ligge samme sted, fx mens du skriver X og Y for et nyt hjørne ét ad gangen; før stoppede det siden. En linje uden længde står i problemlisten, eller for en endeprofil under *Afledte egenskaber*, indtil du flytter eller sletter et af dens punkter.

## Version 0.17.1
Udgivet 2026-12-11
- En fejl på en side stopper ikke længere appen: siden viser *Noget gik galt* og tilbyder *Rapportér problemet*. Rapporten indeholder fejlen og, hvis du vil, tegningen, som den sidst blev gemt automatisk. Hent den, og opret en sag på GitHub, udfyldt med fejlen; træk rapportfilen ind i den. En rapport gemmes, også efter en genindlæsning, indtil du sletter den: fejlknappen i bjælken øverst åbner den.

## Version 0.17.0
Udgivet 2026-12-11
- Et modul, hvis endeprofil kun rører sin endeplade, fx to endeprofiler, der ikke begge kan være på én plade, åbner igen i stedet for at stoppe appen. Problemlisten viser, hvilken ende der har et spor uden for sin endeplade.
- På et modul med tegnede spor, fx et importeret fra en DXF- eller SketchUp-fil, placeres en endeprofil, du vælger, tilføjer eller skifter for en endeplade, hvor dens spor møder sporene tegnet til pladen, også vendt, hvis det er sådan, den passer. Et dobbeltspor med 46 mm og et med 57 mm på samme plade får hver deres endeprofil.
- *Intern endeplade* i panelet *Ender*: til en plade, der sættes sammen med et bestemt andet modul, fx næste del af en station bygget som flere moduler, uden standard-endeprofil. Den behøver ingen endeprofil, og i en anlægstegning vil samlingen blive kontrolleret ved, at sporene flugter.
- *Sporvidde* i panelet *Spor*: sporets sporvidder, fx H0, H0m eller H0e, og to for spor med blandet sporvidde på tre skinner. Smalspor tegnes i en lysere tone.
- *Fremtidig udbygning* i panelet *Spor*: et spor, der skal fortsætte på et modul, der endnu ikke er bygget, behøver ingen endeprofil, hvor det ender ved en endeplade.
- At gemme en tegning, hvis fil er ændret på disken, fx af OneDrive, prøver først at gemme den samme sted igen og spørger kun, hvor den skal gemmes, hvis det mislykkes.
- SketchUp-brugere kan hente værktøjet *skp2module* fra siden *Importér modul fra DXF* og slippe deres SketchUp-filer på det for at få modultegninger.
- Sidens titel er på det sprog, du har valgt, også på sider, der ikke havde nogen, og siden for en ukendt adresse er oversat.

## Version 0.16.3
Udgivet 2026-12-11
- At gemme en tegning, hvis fil er ændret på disken, siden den blev åbnet, mislykkes ikke længere: appen spørger i stedet, hvor den skal gemmes. Fejlmeddelelser for filer slutter ikke længere med "undefined".

## Version 0.16.2
Udgivet 2026-12-11
- Vedligeholdelsesopdatering.

## Version 0.16.1
Udgivet 2026-12-08
- Radius og vinkel for et kurvemodul skrives under sporet, drejet som modulets navn, så de ikke længere dækker navn og ejer.
- Tegninger gemmes med tal afrundet til fire decimaler, så 499,99999999999994 mm gemmes som 500. Filer åbnes som før, og en endeprofil, der importeres fra en fil gemt af denne version, opfattes ikke som en ændring af den i dit katalog.

## Version 0.16.0
Udgivet 2026-12-07
- *Importér endeprofil fra DXF…* på startsiden tegner en endeprofil i dit katalog på ny ud fra standardens tegning, gemt som DXF-fil: endepladens form med dens buer, dens spor og dens skruehuller. <registry>Endeprofilen bevarer sin betegnelse, standard og reference i Modulregistret, og siden viser den ved siden af endeprofilen, som den er nu. Åbn den i editoren for at kontrollere den, og upload den til Modulregistret derfra, også for at erstatte en tegning, som registret allerede har.</registry>

## Version 0.15.0
Udgivet 2026-12-07
- *Importér modul fra DXF…* på startsiden laver en modultegning ud fra et modul, der er tegnet i et CAD-program som SketchUp og gemt som DXF-fil: omrids, endeplader, sektioner, arbejdsområder og spor. Hver endeplade får derefter sine endeprofiler, valgt blandt standardens endeprofiler, der passer til sporene, der er tegnet frem til den.
- Hvor to spor krydser hinanden, markerer du krydsningen og vælger i panelet *Krydsning*, om den er en almindelig krydsning, et *Enkelt krydsningssporskifte* eller et *Dobbelt krydsningssporskifte*; *Anden side* flytter et enkelt krydsningssporskifte til den anden stumpe vinkel. Krydsningssporskifter tegnes som streger ved siden af sporene.
- Drejeskiver: en importeret cirkel på størrelse med en drejeskive, som spor møder, tegnes som en drejeskive. Markér den for at ændre *Diameter* og *Sporvinkler*, eller træk i kanten for at flytte den; sporene ender vinkelret på kanten.
- *Vis endeprofiler* i panelet *Redigér* tegner hver endeprofil ved siden af sin endeplade, set udefra modulet, og *Endeprofil mangler* ved hver plade uden endeprofil, også ved udskrift, så tegningen kan sendes til modulets ejer til bekræftelse eller rettelse.
- En endeplade uden endeprofil står i problemlisten, indtil den får en.

## Version 0.14.0
Udgivet 2026-12-02
- Et moduls spor tegnes med værktøjet *Spor*, punkt for punkt, som linjer mellem punkterne. Punkterne fastgøres til sporenes ender, til andre spors punkter og linjer og til endeprofilernes sporplaceringer; dobbeltklik eller Enter afslutter sporet. Et spor, der begynder eller slutter på et andet spor, også mellem dets punkter, grener af fra det som et sporskifte.
- Panelet *Spor* viser det valgte spors punkter med tiendedele millimeter, hvor punkter kan indtastes, tilføjes og slettes. Punkterne kan også trækkes i tegningen; spor, der er forbundet der, følger med.
- *Parallelt spor* i panelet *Spor* kopierer det valgte spor til venstre eller højre med en angivet sporafstand, som holdes også i knækkene.
- *Fastgørelsesgitter* og *Mål fra* i panelet *Redigér*: punkter fastgøres til et gitter med den valgte afstand, og positioner indtastes og vises i millimeter fra et hjørne af modulet, det nederste venstre, medmindre du vælger et andet.
- Et moduls omrids tegnes som en vilkårlig polygon med værktøjet og panelet *Omrids*: tilføj hjørner, træk eller indtast dem, og slet dem. *Tilføj endeplade* sætter en endeplade på en vilkårlig lige side, også en skrå.
- I panelet *Ender* placeres endeprofiler *Fra øverste kant*, samme mål i begge ender, og flere endeprofiler kan sidde på én plade med *Tilføj endeprofil*.
- Et stationsmodul kan laves uden gennemgående spor: vælg *Driftssted* på siden *Nyt modul*, eller fjern fluebenet ved *Tegn gennemgående spor* i panelet *Ender*. Hvert spor i endeprofilen får så et kort *Lige spor fra enderne* (20 mm, medmindre du ændrer det), hvis inderste ende er der, hvor stationens spor forbindes.
- Panelet *Sporplan* viser den samlede længde af modulets spor. Sporene kontrolleres: sporskifter, der ikke kan bygges, spor, der ender ved en endeplade uden for endeprofilens spor, og spor i endeprofilen, som intet spor er forbundet til, f.eks. *Ende B, øverste spor har intet spor forbundet*. Problemerne vises i problemlisten og markeres i tegningen.
- Et modul, hvis spor eller omrids du har tegnet i hånden, tegnes ikke længere om fra sin skabelon.
- Skinnesystemet hører til hver ende af et modul, ikke til endeprofilen: sæt flueben ved *Toskinne*, *Treskinne* eller begge i panelet *Ender* efter, hvordan enden er forbundet. Ender i ældre filer beholder, hvad deres endeprofil angav.
- Endeprofileditoren kan gøre en profil *Symmetrisk fra venstre* eller *Symmetrisk fra højre*.
- Hvert panel kan foldes sammen til sin overskrift med pilen i dets øverste højre hjørne og forbliver sammenfoldet, også i de andre editorer. Et advarselsskilt på et panel viser, at der er noget at rette i det.
- En indlæsningsring vises, mens dit arbejde gendannes, når appen starter.

## Version 0.13.1
Udgivet 2026-12-01
- I endeprofileditoren måler *Mål fra* *Skinneoverkant og midterlinje* til siden fra pladens midte, som den er nu, så midten bliver i midten, når den ene side af pladen er gjort bredere. Højder måles stadig fra skinneoverkant.
- *Erstat huller* i panelet *Redigér* i endeprofileditoren fjerner alle skrue- og styrestifthuller og tilføjer dem fra den endeprofil, der er valgt i *Huller fra*, en endeprofil i samme standard. Huller, der ikke passer helt inden for pladen, udelades.
- Skillelinjen mellem tegningen og panelerne i editorerne kan trækkes eller flyttes med piletasterne for at give panelerne mere eller mindre bredde; dobbeltklik går tilbage til standardbredden. Bredden huskes, og med mere bredde stables panelerne i kolonner, så der er mindre at rulle.
- Et nyt app-ikon.

## Version 0.13.0
Udgivet 2026-11-30
- Siden *Katalog* har faner for *Standarder* (hver med sine tilføjelser under sig), *Endeprofiler* (med undtagelser) og *Lokaler* og viser alt efter skala (den største først), derefter standard, derefter endeprofil eller lokale, ligesom listerne at vælge i andre steder.
- <registry>*Hent fra Modulregistret* importerer med det samme, uden forhåndsvisning at vælge i: registret er sandheden, og fejl rettes der.</registry>
- *Lagring i denne browser* er nu på velkomstsiden i stedet for i *Indstillinger*, fordi den gælder alle dine data i browseren: udkast, seneste filer, katalog og indstillinger.
- <registry>Kataloget har *Lokaler*: *Hent fra Modulregistret* henter også mødelokalerne i landet i *Indstillinger* ind, med deres lokaletegninger. *Opret tegning* tegner et lokale, der endnu ikke har en tegning, med dets navn, adresse og reference i registret.</registry>
- <registry>En lokaletegning kan gemmes i dit katalog med *Gem i mit katalog*, og en tegning af et af registrets lokaler uploades med *Upload til Modulregistret*, hvis registret tillader dig at redigere lokalet.</registry>
- Et skruehul i en endeprofil er til en *samlebolt* eller en *styrestift* og kan markeres som *valgfrit*, når standarden anbefaler, men ikke kræver det. Huller til styrestifter er fyldt med gråt, og valgfrie huller tegnes prikkede. Styrestifter i tidligere filer åbnes som huller til styrestifter.
- En anlægstegning tæller kun obligatoriske huller til samlebolte, når den kontrollerer, om to ender kan boltes sammen, og nu er to huller, der passer, nok (tidligere tre).
- Lokaletegninger gemmes som *.locality.json* og anlægstegninger som *.layoutdrawing.json*. Filer, der hedder *.hall.json* eller *.hallplan.json* (til og med version 0.12), åbnes stadig og gemmes under det nye navn.
- Hver fil, Modultegneren gemmer, indeholder den version af Modultegneren, der gemte den.
- Den fælles model, filformatet og tegningsvisningerne kommer nu fra pakkerne Tellurian.Trains.Models, fælles med de andre Tellurian Trains-apps. Filer læses og skrives som før.
- En endeprofil eller lokaletegning, der gemmes med *Gem som…* under en ny betegnelse eller et nyt navn, bliver en ny endeprofil eller lokaletegning med sit eget id, og begge vises blandt de seneste filer. <registry>Den oprindelige fil forbliver uændret, og Modulregistret får den nye som en ny endeprofil eller lokaletegning.</registry> Moduler beholder deres id.
- Et modul kan tegnes med sine endeplader, før det har endeprofiler: vælg *Ingen endnu: kun endeplader* på siden *Nyt modul*, og angiv pladernes bredde. Klik i moduleditoren på en endeplade og vælg dens endeprofil i panelet *Ender*. En endeprofil må være smallere eller bredere end sin plade: den del, der ligger uden for pladen, tegnes ikke og kontrolleres ikke, når moduler sættes sammen i en anlægstegning.
- En anden endeprofil i en ende beholder endepladens bredde; tidligere fik modulet den nye endeprofils bredde.
- Et spor i en endeprofil er *Toskinne*, *Treskinne* eller *To- og treskinne*: et treskinnespor, som toskinnemateriel også kan køre på. En anlægstegning er toskinne, medmindre den siger treskinne, og et toskinneanlæg tager to- og treskinnemoduler kun, hvis det tillader dem. Samlinger kontrolleres mod anlæggets skinnesystem i begge ender, og moduler, der ikke passer til anlæggets skinnesystem, rapporteres.
- Menulinjen bliver øverst i vinduet, når du ruller en lang side.

## Version 0.12.0
Udgivet 2026-11-28
- Endeprofilredigeringen angiver *Sporhøjde* og for hvert spor dets *Højde fra sporets underkant* i stedet for pladens kanter under skinneoverkant. Når sporhøjden ændres, flyttes den del af pladen, som sporet hviler på.
- Endeprofilredigeringen advarer om spor, der overlapper hinanden (undtagen et spor med dobbelt sporvidde, der deler en skinne), skruehuller, der overlapper hinanden eller et spor, og et spor, der ikke hviler på pladen.
- <registry>Når Modulregistret ikke kan nås, fortæller meddelelsen hvorfor: intet netværk, browseren blokerede svaret, intet svar i tide eller en fejl fra registret.</registry>
- <registry>Ved import af endeprofiler er en nyere version af en profil, du allerede har, markeret fra starten, og profiler fra Modulregistret opdateres altid derfra.</registry>
- En ny version af filformatet, fælles med de andre Tellurian Trains-apps: om et modul har en duck-under, er en endestation, og hvilke sporvidder det har, udledes af tegningen i stedet for at blive gemt. Filer fra tidligere versioner læses som før.

## Version 0.11.1
Udgivet 2026-11-26
- Knapper, der læser eller gemmer data, viser en snurre, mens de arbejder, og sidens øvrige af den slags knapper venter, til de er færdige.
- <registry>Standarder fra Modulregistret flettes med dine med samme navn, så kataloget aldrig har to standarder med samme navn. Registrets oplysninger går forud.</registry>
- <registry>En standard, der udvider en anden, fx fra Modulregistret, tilbyder endeprofilerne for den standard, den udvider.</registry>
- En standard i dit katalog har kun et kortnavn, en skala og lande; sporvidden angives for hvert spor i endeprofilerne. <registry>Efter hentning fra Modulregistret vises dets standarder ikke længere som problemer.</registry>
- En ny endeprofil foreslår sporvidden fra standardens eksisterende endeprofiler.

## Version 0.11.0
Udgivet 2026-11-26
- <registry>*Hent fra Modulregistret* på siden *Katalog* henter registrets standarder og endeprofiler for din skala og dit land ind, at vælge imellem som når du importerer en katalogfil.</registry>
- <registry>Endeprofiler, som registret ikke har en tegning af, er markeret *ingen tegning*. *Opret tegning* tegner en ud fra skabelonen og beholder dens betegnelse og reference i registret; indtil da kan den ikke bruges på et modul.</registry>
- <registry>En endeprofil, du selv har tegnet, med samme betegnelse, standard og skala som en, registret ikke har en tegning af, bliver registrets, når du henter: den beholder din tegning, og moduler, der bruger den, flyttes til den, når du åbner dem.</registry>
- <registry>*Upload til Modulregistret* i panelet *Arkiv* gemmer en endeprofiltegning i registret som en ny revision. Det kræver din API-nøgle i *Indstillinger*, og registret skal tillade dig at administrere endeprofiler.</registry>

## Version 0.10.0
Udgivet 2026-11-24
- Appen har ikke længere sit eget katalog: kataloget er dit. Importér en katalogfil (.catalogue.json) på siden *Katalog*, fx fra din klub; den har sine skalaer, standarder, tilføjelser og kompatibilitetsundtagelser med sammen med de endeprofiler, du vælger. Alle poster kan ændres og slettes.
- Endeprofiler i et modul, som dit katalog mangler, vises i panelet *Arkiv*, hvor du kan gemme dem i kataloget.
- Moduleditor, panelet *Sektioner*: *Antal sektioner* deler modulet i sektioner, der er lige lange langs sporet, i en kurve også med samme vinkel. *Gør lige lange* udligner de sektioner, modulet har. En sektionsgrænse i en kurve kan også placeres med sin *Vinkel fra kurvens start*.
- Kun et driftssted har spor i panelet *Spor*; et strækningsmodul får ingen, medmindre du tilføjer dem. Hvert spors betegnelse skrives i tegningen.
- Under en titel med præfiks, som allerede siger, hvem der ejer modulet, udelades ejernes navne.
- Tastaturgenveje virker overalt på siden i alle editorer, undtagen mens du skriver i et felt: 1–9 vælger et værktøj, 0 tilpasser tegningen til visningen, Ctrl+Z og Ctrl+Y fortryder og gentager, Delete sletter, piletasterne flytter markeringen 1 mm (10 mm med Shift), og Escape afbryder. Hjælpen til hver editor viser dem.
- En ny version af filformatet, fælles med de andre Tellurian Trains-apps. Filer fra tidligere versioner læses som før og gemmes i den nye version.
- En tegning, der ikke kan læses, fortæller hvorfor i stedet for at stoppe editoren.
- Efter *Vend kurven* tilpasses visningen igen til hele modulet.

## Version 0.9.0
Udgivet 2026-11-18
- Moduleditor: et nyt panel *Ender*. Giv ende A eller ende B en anden endeprofil i modulets skala, så tegnes modulet igen med den. *Vend* vender en asymmetrisk endeprofils plade med den anden side udad; *Endevender* følger med af sig selv.
- *Vend kurven* i panelet *Redigér* får et kurvet modul til at dreje den anden vej. Sektionsgrænserne beholder deres placering langs sporet; ligger sporene uden for endepladens midte, bliver du spurgt først, da deres knæk flyttes.
- Når du åbner et modul, opdateres endeprofiler, der er ændret i dit katalog. Panelet *Arkiv* viser hvilke; gem modulet for at beholde dem i dets fil.
- Titlen på en endeprofiltegning udelader ord, der gentages, f.eks. *FREMO/H0-RE B96L* i stedet for *FREMO/H0-RE H0 FREMO H0 B96L*.
- Hjælp: et *?* på startsiden, i kataloget, i indstillingerne og i hvert panel i editorerne åbner hjælp om det, og mange felter har et tip under sig.
- Teksterne siger *endeprofil* overalt, ikke *plade*; hjælpen forklarer, hvordan endeprofilen hænger sammen med endepladen.
- Informationssiden fortæller, hvad denne forhåndsversion kan nu, og hvad der ikke er klar endnu.

## Version 0.8.0
Udgivet 2026-11-17
- Moduleditor: del et modul i sektioner. Vælg *Sektionsgrænse* og klik, hvor modulet er delt; der tilføjes en lige sektionsgrænse på tværs af sporet. Sektionerne behøver ikke være lige lange, og deres længde langs sporet vises.
- Markér en sektionsgrænse for at skrive dens nøjagtige afstand fra starten langs sporet eller den nøjagtige placering af hvert af dens punkter. Tilføj punkter for at få sektionsgrænsen til at knække, og træk sektionsgrænser og punkter i tegningen; enderne bliver på modulets kant.
- Sektioner passer altid sammen; endeprofiler sammenlignes kun, hvor moduler mødes i en anlægstegning.
- Modulets identifikation ændres ved siden af tegningen og kan fortrydes.

## Version 0.7.2
Udgivet 2026-11-17
- *Indstillinger* fortæller, hvordan du får den browser, du bruger, til at beholde dine indstillinger og udkast, f.eks. som en undtagelse i Firefox' privatlivsindstillinger, med dette websteds adresse til at kopiere.
- Eksportér dine indstillinger og dit sprog til en fil, og importér dem igen, hvis browseren har glemt dem, eller i en anden browser.
- Informationssiden fortæller, hvor dine indstillinger og udkast gemmes.

## Version 0.7.1
Udgivet 2026-11-17
- Appen beder browseren om at beholde dine indstillinger og udkast, så snart den starter. *Indstillinger* viser, om browseren beholder dem, og kan bede den igen.

## Version 0.7.0
Udgivet 2026-11-17
- Lokaletegningseditor: *Ny lokaletegning…* på startsiden starter med et rektangel. Tegn andre vægge, træk hjørner og vægge, eller skriv hjørnerne, væggenes længder og buer i panelet *Vægge*. Målene er i meter; du kan også skrive f.eks. 450 mm.
- Tilføj runde og firkantede søjler, inventar, døre, nødudgange og spærrede områder. Markér noget for at ændre størrelsen med dets håndtag, og træk inden i det for at flytte det. Et fastgørelsesgitter, 0,1 m, medmindre du vælger et andet, gør rektangler lette at tegne.
- Døre bliver i deres væg. En markeret dør viser afstandene fra hjørnerne til åbningen, som du også kan skrive.
- Markér de døre, hvor moduler kan bæres ind og ud; de får en blå dobbeltpil. Nødudgange er grønne, med et nødudgangsskilt, der peger mod udgangen. Etiketter står altid øverst.
- Lokaletegningen viser sit gulvareal og sit brugbare gulvareal: uden søjler, inventar, områderne, der skal holdes frie foran døre, og spærrede områder.
- *Udskriv* udskriver lokaletegningen på en side i liggende format, med størrelsen og gulvarealerne i midten.
- Tal vises og skrives, som dit sprog skriver dem, f.eks. 12,5 på dansk og 12.5 på engelsk.
- En knap i øverste højre hjørne af hver tegning viser hele tegningen igen, også for modultegninger.

## Version 0.6.0
Udgivet 2026-11-16
- Nyt modul: ende B kan have en anden endeprofil end ende A, også af en anden standard i samme skala, for eksempel FREMO i den ene ende og MMM i den anden. Markér modulet som endevender, når en asymmetrisk endeprofil skifter side. En asymmetrisk endeprofil, som FREMO-H0-B96, spejles nu i ende B, så den høje side bliver på samme side af sporet, og to sådanne moduler passer uden afvigelser.
- Modultegninger viser typen af endeprofil, som DWG- og SKP-tegninger gør: endeprofilens form foldes ind i modulet ved hver ende, mørk, hvor profilen ligger over skinneoverkant, og lys, hvor den ligger under. Endeprofilens navn står langs hver ende, inde i modulet.
- Endeprofiler har et kort navn, for eksempel *B96*, som vises i modultegninger. Uden kort navn vises betegnelsen.
- Modultegninger fylder vinduet, med filhandlingerne ved siden af, og kan udskrives: *Udskriv* udskriver tegningen alene med modulets navn, tilpasset en liggende side.
- Et modul identificeres med ejerens FREMO-præfiks og et FREMO-nummer, for eksempel *SFjä 012*, med et navn eller med begge dele. Et FREMO-nummer kræver præfikset; uden nummer skal modulet have et navn. Ejerens fulde navn kan også angives; ejeren kan være en anden end dig. Angiv dem i *Nyt modul*, og ret dem i ruden *Egenskaber* ved siden af modultegningen. Appen viser FREMO-betegnelsen sammen med navnet.
- Modulets FREMO-betegnelse, for eksempel *SFjä 7900*, eller ellers dets navn, står på modulet, med ejerens navn i mindre tekst nedenunder. Teksten går langs sporet, centreret mellem enderne, over sporet, som du læser den.

## Version 0.5.0
Udgivet 2026-11-15
- Tegninger gemmes som almindelige JSON-filer, navngivet efter deres type, for eksempel *Station Nord.module.json* eller *FREMO-H0-B96.endprofile.json*. De kan åbnes i enhver JSON-editor. Filer, der er gemt med de tidligere filtyper (.tdmodule, .tdendprofile og så videre), kan stadig åbnes.
- Åbn og importér tager imod alle JSON-filer; appen læser typen fra indholdet. Andre JSON-filer i en mappe eller et ZIP-arkiv springes over.
- Indstilling for skala: vælg den skala, du arbejder i, så vises kun standarder og endeprofiler i den skala, sammen med dit land.

## Version 0.4.0
Udgivet 2026-11-15
- <registry>Siden Indstillinger, under Indstillinger i topmenuen: dit brugernavn, landet du arbejder i, og din API-nøgle til Modulregistret. Indstillingerne gemmes i din browser, også efter opdateringer, og gemmes aldrig i filer.</registry>
- Ændringslog: når du gemmer en tegning, registreres dit brugernavn og datoen i den, én linje pr. person med den seneste dato. Loggen vises i egenskabspanelet. Uden brugernavn registreres intet, og problemindikatoren viser en advarsel.
- Standarder, der kun gælder i nogle lande, som MMM i Sverige, vises kun, når du vælger et af de lande i indstillingerne; det samme gælder deres tilføjelser og endeprofiler. Tegninger, der bruger dem, åbnes som normalt. Dine egne standarder kan angive deres lande.
- Startsiden viser ikke længere versionsnummeret; det står i topmenuen.

## Version 0.3.0
Udgivet 2026-11-15
- Informationssiden er nu den første side, med afsnittene Generelt og Understøttede browsere. Startsiden med kladder og seneste filer findes under Start i topmenuen.
- Udgivelsesnoter i appen: klik på megafonen ved siden af versionsnummeret. De vises på dit sprog.
- Problemindikator i topmenuen: et grønt flueben, eller et rødt tegn med antallet af problemer i dine egne katalogposter (standarder, tilføjelser og undtagelser for pasning). Klik på et problem for at åbne posten og rette den.
- Vælg sprog med flag i topmenuen.
- Appen har et navn på hvert sprog: Modultegneren, Module Draw, Modulritaren og Modulzeichner.
- De tyske tekster bruger "du".
- Ikonerne virker også offline.

## Version 0.2.0
Udgivet 2026-11-15
- Første offentlige forhåndsversion, til afprøvning. Appen hedder nu **Modultegneren** (Module Draw på engelsk).
- En informationsside, når appen starter, som også åbnes fra "Modultegneren" i topmenuen.
- Editor til endeprofiler: tegn endeprofilens overkant efter en måltegning med linjer, buer og afrundinger (med den side, afrundingens centrum ligger på), placer spor og skruehuller, med automatiske mål fra skinneoverkant eller fra endeprofilens nederste venstre hjørne.
- Udskriv en endeprofil på en liggende A4-side, med mål i papirstørrelse og titlen "Standard Skala Betegnelse".
- Opret moduler fra skabeloner, med en ventemeddelelse mens modulet tegnes, og vis endeprofiler, moduler og lokaletegninger.
- Katalog over standarder og endeprofiler med egne standarder, tilføjelser og undtagelser for pasning; importér endeprofiler fra filer.
- Fortsæt arbejdet: knapperne Gem, Redigér og Kassér kladden for hver kladde. Kladder gemmes automatisk i browseren; gem dine tegninger i filer for at beholde og dele dem.
- Virker offline og kan installeres som en app; tekster på engelsk, svensk, tysk, dansk og norsk.

## Version 0.1.0
Udgivet 2026-11-13
- Første udrulning af appens grundskelet: kan installeres og virker offline.
