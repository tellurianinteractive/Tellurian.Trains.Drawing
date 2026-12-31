# Versjonsmerknader

## Versjon 0.32.2
Utgitt 2026-12-31
- En layouttegning med flere linjer som ikke er koblet til hverandre, kan åpnes igjen. Noen ga en feil når de ble åpnet, avhengig av hvilke moduler som hadde navnet i en etikett ved siden av; ingenting i dem er gått tapt.
- En importert modul som er en rett del etterfulgt av en kurve, eller omvendt, får målene sine (lengde, rett, radius, vinkel og bredde) når sporene følger den formen.

## Versjon 0.32.1
Utgitt 2026-12-30
- Når du merker et spor i tegningen, ruller panelene til den uthevede raden i panelet *Spor*.

## Versjon 0.32.0
Utgitt 2026-12-30
- **En del av et spor kan gjøres til et stasjonsspor**, hvor du vil, også på et langt spor som ingenting møter, og som **Del** ikke kan dele. Velg det nye verktøyet **Spordel**, eller høyreklikk på sporet og velg **Merk en del…**, merk hvor tog kan stå, eller skriv inn avstandene, og velg spor. Resten av sporet forblir tilkoblet.
- Sporet som er merket i tegningen, utheves i panelet *Spor*.

## Versjon 0.31.1
Utgitt 2026-12-30
- En kurvemodul kan åpnes igjen etter at seksjonene er endret eller den er tegnet på nytt. Noen ble lagret, men kunne deretter ikke åpnes og ga en feil; nå kan de åpnes som de er, og ingenting er gått tapt.

## Versjon 0.31.0
Utgitt 2026-12-29
- På siden *Ny modul* kan ende B være **Ingen: ingen endeplate**, for en modul der linjen slutter. Den tegnes med en endeplate bare i ende A, og sporene slutter ved sporstoppere.

## Versjon 0.30.1
Utgitt 2026-12-29
- **Legg til endeplate** i panelet *Omriss* gjør den merkede linjen i omrisset til endeplate, fra hjørne til hjørne, i stedet for å spørre om plassering og bredde. For en smalere plate legger du først til hjørner der den skal begynne og slutte.
- En endeplate som flyttes eller gjøres bredere, stopper ved hjørnet der linjen dens slutter, så den ikke lenger kan havne utenfor modulens omriss.

## Versjon 0.30.0
Utgitt 2026-12-28
- **Rapporter ▸ Moduler per ansvarlig person** erstatter *Moduler per eier*: den grupperes etter personen som tar med modulene til treffet, og det er ikke alltid eieren. Eierne vises for hver modul.
- **Ansvarlig person** kan oppgis for hver modul i en anleggstegning, under *Valgt modul*. <registry>For moduler fra et treff i Modulregisteret fylles deltakeren som modulen er påmeldt på, inn; hent treffets moduler igjen for å fylle den inn for dem du allerede har.</registry>

## Versjon 0.29.2
Utgitt 2026-12-28
- I Safari og Firefox forteller menyen *Fil* og hjelpen til den hvordan du velger mappen når en fil lagres: det er en innstilling i nettleseren.

## Versjon 0.29.1
Utgitt 2026-12-28
- Velkomstsiden forteller hva Modultegneren kan nå, også anleggstegninger og spor på moduler, og lenker til en ny side, *Hvorfor Modultegneren?*

## Versjon 0.29.0
Utgitt 2026-12-28
- **Modulgrupper**: moduler som følger etter hverandre i en strekning, f.eks. de på en stasjon, kan gjøres til en gruppe med et navn. Flytt eller snu en av dem, så følger hele gruppen med som ett stykke. En gruppe har sin egen rad i *Strekninger*, og et farget bånd og navnet i tegningen.
- Flere moduler i en anleggstegning velges med Ctrl (Cmd på en Mac) eller Skift og et klikk, i *Strekninger* og i tegningen. De tas ut sammen, og flyttes og snus som ett stykke når de følger etter hverandre i en strekning.
- **Rapporter ▸ Moduler per eier** viser modulene som er plassert i anlegget, etter eier, på A4-sider til utskrift.
- Hjørnene i en sone har nummererte håndtak som dras i tegningen, og et hjørne du klikker på, velges også i listen over hjørner. Det samme gjelder inventar og sperrede områder i en lokaletegning.

## Versjon 0.28.4
Utgitt 2026-12-23
- I Safari kunne **Fil ▸ Åpne** vente for alltid etter at en fil var valgt eller dialogen avbrutt. Samme rettelse gjelder overalt der filer velges, f.eks. ved import.

## Versjon 0.28.3
Utgitt 2026-12-18
- Teksten i en sone holder seg innenfor den også når sonen er formet som en L, og blir aldri større enn det er plass til. Sonens areal i kvadratmeter skrives under og vises i panelet *Sone*. Lokalets sperrede områder viser også arealet sitt.

## Versjon 0.28.2
Utgitt 2026-12-18
- En sone i en anleggstegning flyttes ved å dra den der ingen modul står. Målene kan så skrives inn ut fra der den er.
- Mens gangveier legges til langs modulenes sider, fjerner et klikk til på en side gangveien.

## Versjon 0.28.1
Utgitt 2026-12-18
- **Tegn ▸ Gangveier gjennom duck-under** legger til en gangvei gjennom hver duck-under på allerede plasserte moduler som mangler en, for eksempel i anleggstegninger laget før 0.28.0.

## Versjon 0.28.0
Utgitt 2026-12-18
- I en anleggstegning følges modulenes endebokstaver av navnene på endeprofilene deres, lenger inn på modulen. De kan slås av med **Vis endeprofilenes navn** under *Egenskaper*. Meldingene om ender som ikke passer, og panelene for skjøter og sammenkobling, nevner begge endene med endeprofilene sine.
- En anleggstegning har en meny **Tegn**, etter *Egenskaper*, med **Gangveier** og **Soner**. Panelet for det som tegnes, kommer først i sidepanelet.
- **Soner** for treffet: et *reservert område*, for eksempel for et annet anlegg, og et *publikumsområde*, der besøkende kan være. De tegnes med hjørnene sine eller legges til etter mål. Teksten skrives så stor som det er plass til i dem, og målene ved siden av, i likhet med lokalets sperrede områder. En modul i et reservert område er en feil, i et publikumsområde en advarsel.
- **Gangveier langs modulenes sider**: et klikk nær en side av en modul legger til en gangvei langs den, utenfor operatørområdene. Den tegnes som et bånd uten midtlinje, følger modulen når anlegget endres, og en modul som kobles til eller settes inn ved siden av, får en gangvei langs samme side. Gangveier kan fortsatt tegnes fritt.
- En modul med **duck-under** får en gangvei gjennom seg, vinkelrett på sporet, når den plasseres. Den tegnes også svakt over modulen, så det er tydelig hvor man går under.

## Versjon 0.27.3
Utgitt 2026-12-17
- Gangveier er like brede som sin bredde i tegningen på hvert zoomnivå og ved utskrift. De var like mange skjermpiksler brede som sin bredde i millimeter.
- En gang mellom to moduler måles mellom selve modulene, ikke fra operatørområdene deres. Et operatørområde som ligger på en annen modul eller overlapper en annen moduls, blir fortsatt vist.

## Versjon 0.27.2
Utgitt 2026-12-17
- Vedlikeholdsoppdatering.

## Versjon 0.27.1
Utgitt 2026-12-17
- <registry>Når du velger *Hvem sine moduler* du arbeider med i Modulregisteret, husker appen valget og velger det igjen neste gang, også etter at appen er lukket. Modulene som sist ble hentet for en eier, vises med en gang mens de hentes på nytt, og også når Modulregisteret ikke kan nås.</registry>
- Menyen **Siste** begynner med **Tøm siste…**, som spør hvor mange av de nyeste filene som skal beholdes (10 hvis du ikke endrer det), og **Fjern utkast…**, som fjerner utkastene som er lagret, og også de med ulagrede endringer bare hvis du krysser av for det.
- Minste gangbredde og bredden på gangveiene oppgis i centimeter, ikke meter. En bredde på 2 m eller mer i en lagret anleggstegning eller lokaletegning, skrevet i centimeter i meterfeltet, leses som centimeter: 80 m blir 80 cm.
- Mens gangveier tegnes, sletter Delete-tasten gangveien som nettopp ble tegnet. For å velge en gangvei og slette den med Delete-tasten slutter du først å tegne.
- I moduleditoren har et spor en meny når du høyreklikker på det: **Del** deler det i egne spor ved punktene, der andre spor greiner av fra det, ved enkle og doble kryssveksler og der det krysser modulens omriss, men ikke ved sporkryss; **Spor…** viser panelet *Spor*. **Del** finnes også i panelet *Spor*. Delene forblir koblet sammen, så de kan få ulike sporvidder eller stasjonsspor.

## Versjon 0.27.0
Utgitt 2026-12-17
- Gangveier for lokførerne kan tegnes i en anleggstegning: klikk på **Gangveier** i topplinjen, og klikk så på hjørnene til gangveien. En gangvei festes med siden sin til kantene på modulene og til andre gangveier, slik at gangveiene henger sammen.
- En gangvei er like bred som minste frie avstand mellom modulene og følger med når den endres, med mindre den får en egen bredde; en gangvei smalere enn minste frie avstand er en advarsel under *Kontroller*. Klikk på en gangvei for å endre bredden eller etiketten, eller slette den.

## Versjon 0.26.2
Utgitt 2026-12-16
- En utskrevet tegning fyller papiret som velges ved utskrift, f.eks. A1 eller A0, ikke bare A4; i en anleggstegning vokser sporene med papiret som alt annet.

## Versjon 0.26.1
Utgitt 2026-12-16
- Menyene i topplinjen er vanlig tekst som Start, Katalog og Innstillinger ved siden av dem, uten piler, og valgene deres er vanlige linjer, ikke knapper; en meny er like bred som sitt bredeste valg.
- En ny meny **Siste** i topplinjen viser utkastene, det sist endrede først, og de sist åpnede filene: tegningen du arbeidet med sist, for eksempel en layouttegning, er ett valg unna fra hver side. De nylige filene er flyttet dit fra startsiden.
- Menyen **Fil** er i topplinjen på hver side, med **Åpne…** og undermenyene **Ny** (modul, endeprofil, lokaletegning, anleggstegning) og **Importer** (modul eller endeprofil fra DXF<registry>, moduler fra Modulregisteret</registry>); en editor legger til det som gjelder tegningen dens, under dem. Knappene på startsiden er borte.
- **Tøm nylige filer** i menyen *Siste* glemmer de sist åpnede filene, uten å røre dem.
- **Forkast alle utkast**, i menyen *Siste* og på startsiden, kaster alle utkast på én gang; den spør først hvis noen har ulagrede endringer.
- <registry>Modulregisterets valg i menyen *Fil* vises også uten gyldig API-nøkkel, men kan ikke velges før nøkkelen er godtatt.</registry>
- <registry>En tegning som er lagret i Modulregisteret, regnes som lagret, også når den ble åpnet fra en fil.</registry>
- I en anleggstegning tegnes sporene én piksel brede på skjermen, og ved utskrift så tynne som målestokken krever for at sporene på en stasjon skal kunne skilles fra hverandre i stedet for å bli et blått bånd: jo større lokale, desto tynnere, ned til omkring 0,08 mm.
- I listene i en anleggstegning kalles en modul slik den er skrevet på den: navnet med betegnelsen etter, f.eks. *Tellby SFjä 7900*.

## Versjon 0.26.0
Utgitt 2026-12-16
- En moduls navn skrives på den, med prefiks og nummer, f.eks. *SFjä 7900*, under navnet i stedet for eierne; uten prefiks står eierne under som før. Et navn som ville nå utenfor en buet eller uregelmessig modul gjøres mindre slik at det blir på den.
- I en anleggstegning skrives et navn som ikke kan leses på sin modul, i en etikett ved siden av, med en linje til modulen, der den ikke dekker noen modul, noen hindring eller noen annen etikett. Dra en etikett dit den passer best; den følger så sin modul. I ruten *Valgt modul* velger **Navnet skrives** mellom på modulen, i en etikett og der det får plass, og **Plasser etiketten på nytt** setter en flyttet etikett tilbake. Etikettenes tekststørrelse finnes under anleggstegningens *Egenskaper*.
- En buet modul kan tegnes med rette langsider, fra endeplatehjørne til endeplatehjørne, under **Langsider** på siden *Ny modul*. En side som kommer for nær et spor, noteres.
- En modul som ikke er tegnet ut fra mål, f.eks. en stasjon tegnet for hånd eller importert, får lengden målt langs sporet fra den ene endeplaten til den andre, uten å rygge eller svinge skarpt, og navnet sentreres på det sporet.

## Versjon 0.25.2
Utgitt 2026-12-15
- I en anleggstegning er det et søkefelt over modulene som begrenser listen til dem der navn, betegnelse, pakke, eiere eller stasjon inneholder hvert ord du skriver, uansett store og små bokstaver og med eller uten aksenter. En modul med betegnelse vises under den, så "Salsborg" finner "HLin 0001 Salsborg förgrening".
- I moduleditoren kan en valgt endeplate flyttes langs linjen sin ved å dra den, gjøres bredere eller smalere ved å dra et hjørne eller med **Endeplatens bredde** i panelet *Ender*, og slettes med **Slett endeplaten**. Sidene følger platens hjørner, og endene blir værende der sporene når den.

## Versjon 0.25.1
Utgitt 2026-12-15
- Menyene *Fil* og *Egenskaper* og *Angre* og *Gjør om* er i den blå linjen øverst, i rekkefølgen Start, Fil, Katalog, Egenskaper, Innstillinger, og tegningens navn og om den er lagret i nettleseren står midt i den, etter menyene på en smal skjerm. Linjen under den blå linjen er borte, så tegningen får mer plass.
- Et sporelement som ikke er en del av noe spor i modulens liste over spor, er ikke lenger et problem: spor som for eksempel sidespor kan utelates fra listen. Et spor uten sporelementer er det fortsatt.

## Versjon 0.25.0
Utgitt 2026-12-15
- Hver redigering har en menylinje over tegningen. *Fil* har det panelet *Arkiv* hadde, Lagre, Lagre som…, Forkast utkastet og resten, og *Skriv ut*. *Egenskaper* har det du angir når du begynner på en tegning og sjelden endrer, for eksempel en moduls navn og eiere eller lokalet en anleggstegning bruker. Panelet *Arkiv*, anleggstegningens paneler *Anlegg* og *Plassere moduler* og modulens panel *Egenskaper* er borte, så panelene er for selve tegningen.
- I en anleggstegning er *Angre* og *Gjør om* i menylinjen, og hvordan en valgt skjøt eller fri ende passer, vises i panelet *Sammenkobling*, som bare vises da. Linjene kommer rett etter tegningen og modulene som ikke er plassert, etter dem.
- I en anleggstegning er en modul enten i anlegget eller i listen over moduler som ikke er plassert, aldri midt imellom. En modul som ikke lenger kan plasseres, for eksempel en som er blitt alene i en egen linje, eller en der en ende har forsvunnet fra tegningen, går tilbake til listen over moduler som ikke er plassert, også i en tegning som er lagret tidligere. De andre blir stående der de står. Meldingen om at en modul har mistet plassen sin, finnes ikke lenger.

## Versjon 0.24.1
Utgitt 2026-12-15
- Hver ende av en modul har en bokstav, A, B, C …, som står ved den i moduleditoren og i anleggstegninger. I en anleggstegning kalles en ende bare ved bokstaven sin, for eksempel *Charlottendal, C*, så du ikke lenger må gjette hvilken ende som menes. En endeplate som et spor når, får bokstaven sin også før den har en endeprofil.
- En tegning lagres aldri i en fil for en annen type tegning, for eksempel en anleggstegning i en lokaletegnings fil: du blir spurt hvor den skal lagres, med et navn av riktig type.
- Versjonsmerknadene nevner ikke lenger endringer som senere ble endret igjen.

## Versjon 0.24.0
Utgitt 2026-12-15
- En modul har et antall bein, i sine egenskaper. Står feltet tomt, anslås det: ingen for en duck-under eller en modul kortere enn 500 mm, ellers fire.
- I en anleggstegning er to moduler koblet sammen med hverandre som begge har færre enn to bein, en advarsel, siden de ikke kan stå.

## Versjon 0.23.2
Utgitt 2026-12-15
- I modulredigereren står *Ingen endeprofil* først i listen over endeprofiler for en endeplate, der den er lett å finne når du vil fjerne en.
- Et spor som er merket som *Framtidig utbygging*, tegnes som alle andre spor, med et kryss ved enden ved endeplaten, som ikke kobles til andre moduler.

## Versjon 0.23.1
Utgitt 2026-12-14
- I en anleggstegning kobles moduler ved hver endeplate som spor når, også før endeplatene har fått endeprofiler, som i en modul importert fra en tegning. Da kontrolleres det i stedet om sporene er på linje. Før kunne en slik modul ikke kobles til noe.
- Når en modul ikke kan plasseres et sted, forteller meldingen den virkelige årsaken.
- Moduler kobles med sporene på linje, også når et spor ikke ligger midt i endeprofilen. 1F480 og 1F280, som begge har sporet 140 mm fra den ene siden, passer nå sammen; før ble de merket som ikke passende og plassert 100 mm feil sidelengs.
- To endeprofiler passer (grønt) når minst to skruehull stemmer overens, landskapet passer, og sporene har samme sporvidde og avstand fra midt til midt. Uten landskapet er skjøten gul, og uten skruehullene trengs det tvinger. To like asymmetriske endeprofiler som er snudd mot hverandre, er gule.

## Versjon 0.23.0
Utgitt 2026-12-14
- I en anleggstegning viser *Koblet til* ved den valgte modulen under *Strekninger* hvilken ende den er koblet til, og du kan velge en hvilken som helst annen fri ende, f.eks. en av de tre endene på en stasjon. Modulen flyttes dit med en gang, med det som er koblet til den.
- En modul som legges til, kobles alltid til strekningen. Feltet for å begynne en separat strekning ligger for seg selv, og hver strekning har sitt eget felt for å legge til en modul sist.

## Versjon 0.22.0
Utgitt 2026-12-14
- I en anleggstegning er listen over moduler og listene over strekninger side om side, og hver av dem rulles for seg, så en modul bare trenger å dras et kort stykke fra den ene til den andre.
- Dra en modul fra strekningen tilbake til listen over moduler for å ta den ut.
- Knappene for å legge til moduler er under *Legg til moduler*, som er foldet sammen når det finnes moduler.

## Versjon 0.21.0
Utgitt 2026-12-14
- Et anlegg bygges med lister: under *Strekninger* har hver strekning og hver gren en liste over modulene sine. Dra moduler inn fra listen over moduler, opp og ned og mellom strekninger, eller bruk pilene. Tegningen følger listene.
- Moduler kan legges i hvilken som helst rekkefølge, enten de passer eller ikke. Hvordan hver skjøt passer, blir bare merket, så du kan se på det når du vil.
- Listene blir slik du ordner dem, og en stasjon som flyttes, tar med seg grenene sine.
- I tegningen drar du en modul eller ankermerket for å flytte alt som er koblet til den, og den runde pilen ved ankermodulen for å dreie det.

## Versjon 0.20.0
Utgitt 2026-12-14
- Dra en modul for å flytte alt som er koblet til den. Klikk på en skjøt for å dele den eller sette inn en modul der. En plassert modul kan snus, bytte plass med naboen eller tas ut.
- Hver skjøt er merket med hvordan den passer, og *Kontroller* viser hva som er galt, for eksempel moduler som overlapper hverandre, og ganger som er for smale.
- *Modulenes rekkefølge* viser de plasserte modulene i den rekkefølgen de er koblet, med grenene.
- *Oppstillingsmål* forteller hvor en gruppe moduler skal stå, målt fra vegger eller søyler. *Skriv ut* gir lokalet med alle moduler på én side.

## Versjon 0.19.0
Utgitt 2026-12-12
- I en lokaletegning plasseres og dimensjoneres søyler, inventar og sperrede områder av enhver form nøyaktig ved å skrive inn målene. Et rektangel har bredde, dybde og dreining og plasseres med midten eller med hjørnet du har målt fra veggene; alle andre former har en tabell over hjørnene. Hjørnene er nummerert i tegningen.
- *Legg til etter mål* legger til en søyle, inventar eller et sperret område uten å klikke i tegningen.
- Tabellen over vegger viser alle sifre i X og Y.

## Versjon 0.18.0
Utgitt 2026-12-12
- *Ny anleggstegning…* på startsiden: velg en lokaletegning, og legg til moduler fra filer, et ZIP-arkiv eller en mappe. Velg en modul for å rette den i modulredigereren, og ta endringene tilbake til anleggstegningen med *Oppdater anleggstegningen*.
- <registry>I en anleggstegning henter *Hent fra et treff…* alle moduler som er påmeldt et treff, også de uten tegning, som du kan tegne. En rettet modul lagres i Modulregisteret og leses tilbake til anleggstegningen.</registry>
- <registry>*Moduler i Modulregisteret…* på startsiden: søk etter en eier, åpne en moduls tegning fra registeret eller lag en som mangler, og last den opp, uten filer imellom.</registry>
- <registry>*Lagre i Modulregisteret som…* i panelet *Arkiv* lagrer en egen tegning som tegningen av en endeprofil, en modul eller et møtelokale som finnes der.</registry>
- <registry>API-nøkkelen i *Innstillinger* kontrolleres med Modulregisteret når du lagrer den. Funksjoner og hjelp for registeret vises bare med en gyldig nøkkel.</registry>
- To hjørner eller punkter i en tegning kan ligge på samme sted, for eksempel mens du skriver inn X og Y for et nytt hjørne ett om gangen; før stoppet det siden. En linje uten lengde står i problemlisten, eller for en endeprofil under *Avledede egenskaper*, til du flytter eller sletter et av punktene.

## Versjon 0.17.1
Utgitt 2026-12-11
- En feil på en side stopper ikke lenger appen: siden viser *Noe gikk galt* og tilbyr *Rapporter problemet*. Rapporten inneholder feilen og, hvis du vil, tegningen slik den sist ble lagret automatisk. Last den ned og opprett en sak på GitHub, fylt ut med feilen; dra rapportfilen inn i den. En rapport lagres, også etter en ny innlasting, til du sletter den: feilknappen i linjen øverst åpner den.

## Versjon 0.17.0
Utgitt 2026-12-11
- En modul der endeprofilen bare berører endeplaten, for eksempel to endeprofiler som ikke begge får plass på én plate, åpnes igjen i stedet for å stoppe appen. Problemlisten viser hvilken ende som har et spor utenfor endeplaten.
- På en modul med tegnede spor, for eksempel en importert fra en DXF- eller SketchUp-fil, plasseres en endeprofil du velger, legger til eller bytter for en endeplate der sporene møter sporene tegnet til platen, også snudd hvis det er slik den passer. Et dobbeltspor med 46 mm og et med 57 mm på samme plate får hver sin endeprofil.
- *Intern endeplate* i panelet *Ender*: for en plate som kobles til en bestemt annen modul, for eksempel neste del av en stasjon bygget som flere moduler, uten standard endeprofil. Den trenger ingen endeprofil, og i en anleggstegning vil skjøten bli kontrollert ved at sporene flukter.
- *Sporvidde* i panelet *Spor*: sporets sporvidder, for eksempel H0, H0m eller H0e, og to for spor med blandet sporvidde på tre skinner. Smalspor tegnes i en lysere tone.
- *Framtidig utbygging* i panelet *Spor*: et spor som skal fortsette på en modul som ikke er bygget ennå, trenger ingen endeprofil der det slutter ved en endeplate.
- Å lagre en tegning der filen er endret på disken, for eksempel av OneDrive, prøver først å lagre den på samme sted igjen og spør bare hvor den skal lagres hvis det mislykkes.
- SketchUp-brukere kan laste ned verktøyet *skp2module* fra siden *Importer modul fra DXF* og slippe SketchUp-filene sine på det for å få modultegninger.
- Sidetittelen er på språket du har valgt, også på sider som ikke hadde noen, og siden for en ukjent adresse er oversatt.

## Versjon 0.16.3
Utgitt 2026-12-11
- Å lagre en tegning der filen er endret på disken siden den ble åpnet, mislykkes ikke lenger: appen spør i stedet hvor den skal lagres. Feilmeldinger for filer slutter ikke lenger med "undefined".

## Versjon 0.16.2
Utgitt 2026-12-11
- Vedlikeholdsoppdatering.

## Versjon 0.16.1
Utgitt 2026-12-08
- Radius og vinkel for en kurvemodul skrives under sporet, dreid som modulens navn, slik at de ikke lenger dekker navn og eier.
- Tegninger lagres med tall avrundet til fire desimaler, slik at 499,99999999999994 mm lagres som 500. Filer åpnes som før, og en endeprofil som importeres fra en fil lagret av denne versjonen, oppfattes ikke som en endring av den i katalogen din.

## Versjon 0.16.0
Utgitt 2026-12-07
- *Importer endeprofil fra DXF…* på startsiden tegner en endeprofil i katalogen din på nytt fra standardens tegning, lagret som DXF-fil: endeplatens form med buene, sporene og skruehullene. <registry>Endeprofilen beholder betegnelse, standard og referanse i Modulregisteret, og siden viser den ved siden av endeprofilen slik den er nå. Åpne den i redigeringsprogrammet for å kontrollere den, og last den opp til Modulregisteret derfra, også for å erstatte en tegning som registeret allerede har.</registry>

## Versjon 0.15.0
Utgitt 2026-12-07
- *Importer modul fra DXF…* på startsiden lager en modultegning av en modul som er tegnet i et CAD-program som SketchUp og lagret som DXF-fil: omriss, endeplater, seksjoner, arbeidsområder og spor. Hver endeplate får deretter sine endeprofiler, valgt blant standardens endeprofiler som passer til sporene som er tegnet fram til den.
- Der to spor krysser hverandre, markerer du kryssingen og velger i panelet *Kryssing* om den er en vanlig kryssing, en *Enkel kryssveksel* eller en *Dobbel kryssveksel*; *Andre siden* flytter en enkel kryssveksel til den andre stumpe vinkelen. Kryssveksler tegnes som streker ved siden av sporene.
- Svingskiver: en importert sirkel på størrelse med en svingskive som spor møter, tegnes som en svingskive. Marker den for å endre *Diameter* og *Sporvinkler*, eller dra i kanten for å flytte den; sporene ender vinkelrett på kanten.
- *Vis endeprofiler* i panelet *Rediger* tegner hver endeprofil ved siden av sin endeplate, sett utenfra modulen, og *Endeprofil mangler* ved hver plate uten endeprofil, også ved utskrift, slik at tegningen kan sendes til modulens eier for å bekreftes eller rettes.
- En endeplate uten endeprofil står i problemlisten til den får en.

## Versjon 0.14.0
Utgitt 2026-12-02
- Sporene i en modul tegnes med verktøyet *Spor*, punkt for punkt, som linjer mellom punktene. Punktene festes til endene av spor, til andre spors punkter og linjer og til endeprofilenes sporplasseringer; dobbeltklikk eller Enter avslutter sporet. Et spor som begynner eller slutter på et annet spor, også mellom punktene, greiner av fra det som en sporveksel.
- Panelet *Spor* viser punktene til det valgte sporet på tidels millimeter, der punkter kan skrives inn, legges til og slettes. Punktene kan også dras i tegningen; spor som er koblet til der, følger med.
- *Parallelt spor* i panelet *Spor* kopierer det valgte sporet til venstre eller høyre med en gitt sporavstand, som holdes også i knekkene.
- *Festerutenett* og *Mål fra* i panelet *Rediger*: punkter festes til et rutenett med valgt avstand, og posisjoner skrives inn og vises i millimeter fra et hjørne av modulen, det nederste venstre om du ikke velger et annet.
- Omrisset av en modul tegnes som en vilkårlig polygon med verktøyet og panelet *Omriss*: legg til hjørner, dra eller skriv dem inn, og slett dem. *Legg til endeplate* setter en endeplate på en vilkårlig rett side, også en skrå.
- I panelet *Ender* plasseres endeprofiler *Fra øvre kant*, samme mål i begge ender, og flere endeprofiler kan sitte på én plate med *Legg til endeprofil*.
- En stasjonsmodul kan lages uten gjennomgående spor: velg *Driftssted* på siden *Ny modul*, eller fjern haken for *Tegn gjennomgående spor* i panelet *Ender*. Hvert spor i endeprofilen får da et kort *Rett spor fra endene* (20 mm om du ikke endrer det), der den indre enden er der stasjonens spor kobles til.
- Panelet *Sporplan* viser den samlede lengden av modulens spor. Sporene kontrolleres: sporveksler som ikke kan bygges, spor som ender ved en endeplate utenfor endeprofilens spor, og spor i endeprofilen som ingen spor er koblet til, f.eks. *Ende B, øvre spor har ikke noe spor tilkoblet*. Problemene vises i problemlisten og markeres i tegningen.
- En modul der du har tegnet sporene eller omrisset for hånd, tegnes ikke lenger på nytt fra malen sin.
- Skinnesystemet hører til hver ende av en modul, ikke til endeprofilen: kryss av for *Toskinne*, *Treskinne* eller begge i panelet *Ender* etter hvordan enden er koblet. Ender i eldre filer beholder det endeprofilen deres sa.
- Endeprofilredigeringen kan gjøre en profil *Symmetrisk fra venstre* eller *Symmetrisk fra høyre*.
- Hvert panel kan felles sammen til overskriften med pilen øverst til høyre og forblir sammenfelt, også i de andre redigeringene. Et varselskilt på et panel viser at det er noe å rette i det.
- En lastering vises mens arbeidet ditt gjenopprettes når appen starter.

## Versjon 0.13.1
Utgitt 2026-12-01
- I endeprofilredigeringen måler *Mål fra* *Skinnetopp og midtlinje* sideveis fra midten av platen slik den er nå, så midten blir i midten når den ene siden av platen er gjort bredere. Høyder måles fortsatt fra skinnetopp.
- *Erstatt hull* i panelet *Rediger* i endeprofilredigeringen fjerner alle skrue- og styrepinnehull og legger til dem fra endeprofilen som er valgt i *Hull fra*, en endeprofil i samme standard. Hull som ikke får plass helt innenfor platen, utelates.
- Skillelinjen mellom tegningen og panelene i redigeringene kan dras, eller flyttes med piltastene, for å gi panelene mer eller mindre bredde; dobbeltklikk går tilbake til standardbredden. Bredden huskes, og med mer bredde stables panelene i kolonner, så det blir mindre å rulle.
- Et nytt app-ikon.

## Versjon 0.13.0
Utgitt 2026-11-30
- Siden *Katalog* har faner for *Standarder* (hver med tilleggene sine under seg), *Endeprofiler* (med unntak) og *Lokaler*, og viser alt etter skala (den største først), deretter standard, deretter endeprofil eller lokale, slik som listene å velge i andre steder.
- <registry>*Hent fra Modulregisteret* importerer med en gang, uten forhåndsvisning å velge i: registeret er sannheten, og feil rettes der.</registry>
- *Lagring i denne nettleseren* er nå på velkomstsiden i stedet for i *Innstillinger*, fordi den gjelder alle dataene dine i nettleseren: utkast, siste filer, katalog og innstillinger.
- <registry>Katalogen har *Lokaler*: *Hent fra Modulregisteret* henter også inn møtelokalene i landet i *Innstillinger*, med lokaletegningene sine. *Lag tegning* tegner et lokale som ennå ikke har tegning, med navnet, adressen og referansen i registeret.</registry>
- <registry>En lokaletegning kan lagres i katalogen din med *Lagre i min katalog*, og en tegning av et av registerets lokaler lastes opp med *Last opp til Modulregisteret*, hvis registeret tillater deg å redigere lokalet.</registry>
- Et skruehull i en endeprofil er for en *skjøtebolt* eller en *styrepinne*, og kan merkes som *valgfritt* når standarden anbefaler, men ikke krever det. Hull for styrepinner er fylt med grått, og valgfrie hull tegnes prikket. Styrepinner i tidligere filer åpnes som hull for styrepinner.
- En anleggstegning teller bare obligatoriske hull for skjøtebolter når den kontrollerer om to ender kan boltes sammen, og nå er to hull som passer, nok (tidligere tre).
- Lokaletegninger lagres som *.locality.json* og anleggstegninger som *.layoutdrawing.json*. Filer som heter *.hall.json* eller *.hallplan.json* (til og med versjon 0.12), åpnes fortsatt og lagres under det nye navnet.
- Hver fil Modultegneren lagrer, inneholder versjonen av Modultegneren som lagret den.
- Den felles modellen, filformatet og tegningsvisningene kommer nå fra pakkene Tellurian.Trains.Models, felles med de andre Tellurian Trains-appene. Filer leses og skrives som før.
- En endeprofil eller lokaletegning som lagres med *Lagre som…* under en ny betegnelse eller et nytt navn, blir en ny endeprofil eller lokaletegning med sin egen id, og begge vises blant de siste filene. <registry>Den opprinnelige filen forblir uendret, og Modulregisteret får den nye som en ny endeprofil eller lokaletegning.</registry> Moduler beholder sin id.
- En modul kan tegnes med endeplatene før den har endeprofiler: velg *Ingen ennå: bare endeplater* på siden *Ny modul* og angi bredden på platene. Klikk på en endeplate i moduleditoren og velg endeprofilen i panelet *Ender*. En endeprofil kan være smalere eller bredere enn platen: delen som ligger utenfor platen, tegnes ikke og kontrolleres ikke når moduler kobles sammen i en anleggstegning.
- En annen endeprofil i en ende beholder bredden på endeplaten; tidligere fikk modulen bredden til den nye endeprofilen.
- Et spor i en endeprofil er *Toskinne*, *Treskinne* eller *To- og treskinne*: et treskinnespor som også toskinnemateriell kan kjøre på. En anleggstegning er toskinne med mindre den sier treskinne, og et toskinneanlegg tar to- og treskinnemoduler bare hvis det tillater dem. Skjøter kontrolleres mot anleggets skinnesystem i begge ender, og moduler som ikke passer anleggets skinnesystem, rapporteres.
- Menylinjen blir værende øverst i vinduet når du ruller en lang side.

## Versjon 0.12.0
Utgitt 2026-11-28
- Endeprofilredigeringen angir *Sporhøyde* og for hvert spor dets *Høyde fra sporets underkant*, i stedet for platens kanter under skinneoverkant. Når sporhøyden endres, flyttes den delen av platen sporet hviler på.
- Endeprofilredigeringen advarer om spor som overlapper hverandre (unntatt et spor med dobbel sporvidde som deler en skinne), skruehull som overlapper hverandre eller et spor, og et spor som ikke hviler på platen.
- <registry>Når Modulregisteret ikke kan nås, forteller meldingen hvorfor: ikke noe nettverk, nettleseren blokkerte svaret, ikke noe svar i tide eller en feil fra registeret.</registry>
- <registry>Ved import av endeprofiler er en nyere versjon av en profil du allerede har, krysset av fra starten, og profiler fra Modulregisteret oppdateres alltid derfra.</registry>
- En ny versjon av filformatet, felles med de andre Tellurian Trains-appene: om en modul har en duck-under, er en endestasjon og hvilke sporvidder den har, utledes av tegningen i stedet for å lagres. Filer fra tidligere versjoner leses som før.

## Versjon 0.11.1
Utgitt 2026-11-26
- Knapper som leser eller lagrer data, viser et snurrende symbol mens de arbeider, og sidens andre slike knapper venter til de er ferdige.
- <registry>Standarder fra Modulregisteret slås sammen med dine med samme navn, slik at katalogen aldri har to standarder med samme navn. Registerets opplysninger går foran.</registry>
- <registry>En standard som utvider en annen, f.eks. fra Modulregisteret, tilbyr endeprofilene til standarden den utvider.</registry>
- En standard i katalogen din har bare et kortnavn, en skala og land; sporvidden angis for hvert spor i endeprofilene. <registry>Etter henting fra Modulregisteret vises standardene derfra ikke lenger som problemer.</registry>
- En ny endeprofil foreslår sporvidden fra standardens eksisterende endeprofiler.

## Versjon 0.11.0
Utgitt 2026-11-26
- <registry>*Hent fra Modulregisteret* på siden *Katalog* henter inn registerets standarder og endeprofiler for skalaen og landet ditt, å velge blant som når du importerer en katalogfil.</registry>
- <registry>Endeprofiler som registeret ikke har tegning av, er merket *ingen tegning*. *Lag tegning* tegner en fra malen og beholder betegnelsen og referansen i registeret; inntil da kan den ikke brukes på en modul.</registry>
- <registry>En endeprofil du har tegnet selv, med samme betegnelse, standard og skala som en registeret ikke har tegning av, blir registerets når du henter: den beholder tegningen din, og moduler som bruker den, flyttes til den når du åpner dem.</registry>
- <registry>*Last opp til Modulregisteret* i panelet *Arkiv* lagrer en endeprofiltegning i registeret som en ny revisjon. Det krever API-nøkkelen din i *Innstillinger*, og registeret må tillate deg å administrere endeprofiler.</registry>

## Versjon 0.10.0
Utgitt 2026-11-24
- Appen har ikke lenger en egen katalog: katalogen er din. Importer en katalogfil (.catalogue.json) på siden *Katalog*, f.eks. fra klubben din; den tar med seg skalaene, standardene, tilleggene og kompatibilitetsunntakene sine sammen med endeprofilene du velger. Alle oppføringer kan endres og slettes.
- Endeprofiler i en modul som katalogen din mangler, vises i panelet *Arkiv*, der du kan lagre dem i katalogen.
- Modulredigering, panelet *Seksjoner*: *Antall seksjoner* deler modulen i seksjoner som er like lange langs sporet, i en kurve også med samme vinkel. *Gjør like lange* jevner ut seksjonene modulen har. En seksjonsgrense i en kurve kan også plasseres med *Vinkel fra starten av kurven*.
- Bare et driftssted har spor i panelet *Spor*; en linjemodul får ingen med mindre du legger dem til. Betegnelsen til hvert spor skrives i tegningen.
- Under en tittel med prefiks, som allerede sier hvem som eier modulen, utelates eiernes navn.
- Hurtigtaster virker hvor som helst på siden i alle redigeringsvinduer, unntatt mens du skriver i et felt: 1–9 velger et verktøy, 0 tilpasser tegningen til visningen, Ctrl+Z og Ctrl+Y angrer og gjør om, Delete sletter, piltastene flytter markeringen 1 mm (10 mm med Shift) og Escape avbryter. Hjelpen til hver redigering viser dem.
- En ny versjon av filformatet, felles med de andre Tellurian Trains-appene. Filer fra tidligere versjoner leses som før og lagres i den nye versjonen.
- En tegning som ikke kan leses, forteller hvorfor i stedet for å stoppe redigeringen.
- Etter *Snu kurven* tilpasses visningen til hele modulen igjen.

## Versjon 0.9.0
Utgitt 2026-11-18
- Modulredigering: et nytt panel *Ender*. Gi ende A eller ende B en annen endeprofil i modulens skala, så tegnes modulen på nytt med den. *Snu* snur platen til en asymmetrisk endeprofil med den andre siden ut; *Endevender* følger med av seg selv.
- *Snu kurven* i panelet *Rediger* får en kurvet modul til å svinge den andre veien. Seksjonsgrensene beholder plasseringen langs sporet; ligger sporene utenfor midten av endeplaten, blir du spurt først, siden knekkene flyttes.
- Når du åpner en modul, oppdateres endeprofiler som er endret i katalogen din. Panelet *Arkiv* viser hvilke; lagre modulen for å beholde dem i filen.
- Tittelen på en endeprofiltegning utelater ord som gjentas, f.eks. *FREMO/H0-RE B96L* i stedet for *FREMO/H0-RE H0 FREMO H0 B96L*.
- Hjelp: et *?* på startsiden, i katalogen, i innstillingene og i hvert panel i redigeringene åpner hjelp om det, og mange felt har et tips under seg.
- Tekstene sier *endeprofil* overalt, ikke *plate*; hjelpen forklarer hvordan endeprofilen henger sammen med endeplaten.
- Informasjonssiden forteller hva denne forhåndsversjonen kan nå, og hva som ikke er klart ennå.

## Versjon 0.8.0
Utgitt 2026-11-17
- Modulredigering: del en modul i seksjoner. Velg *Seksjonsgrense* og klikk der modulen er delt; en rett seksjonsgrense legges til på tvers av sporet der. Seksjonene trenger ikke være like lange, og lengden langs sporet vises.
- Merk en seksjonsgrense for å skrive inn nøyaktig avstand fra starten langs sporet, eller nøyaktig plassering av hvert punkt. Legg til punkter for å få seksjonsgrensen til å knekke, og dra seksjonsgrenser og punkter i tegningen; endene blir på modulens kant.
- Seksjoner passer alltid sammen; endeprofiler sammenlignes bare der moduler møtes i en anleggstegning.
- Modulens identifikasjon endres ved siden av tegningen og kan angres.

## Versjon 0.7.2
Utgitt 2026-11-17
- *Innstillinger* forteller hvordan du får nettleseren du bruker til å beholde innstillingene og utkastene dine, f.eks. som et unntak i personverninnstillingene i Firefox, med adressen til dette nettstedet å kopiere.
- Eksporter innstillingene og språket ditt til en fil, og importer dem igjen hvis nettleseren har glemt dem, eller i en annen nettleser.
- Informasjonssiden forteller hvor innstillingene og utkastene dine lagres.

## Versjon 0.7.1
Utgitt 2026-11-17
- Appen ber nettleseren om å beholde innstillingene og utkastene dine så snart den starter. *Innstillinger* viser om nettleseren beholder dem, og kan be den igjen.

## Versjon 0.7.0
Utgitt 2026-11-17
- Lokaletegningsredigering: *Ny lokaletegning…* på startsiden starter med et rektangel. Tegn andre vegger, dra hjørner og vegger, eller skriv hjørnene, veggenes lengder og buer i panelet *Vegger*. Målene er i meter; du kan også skrive f.eks. 450 mm.
- Legg til runde og firkantede søyler, inventar, dører, nødutganger og sperrede områder. Merk noe for å endre størrelsen med håndtakene, og dra inni det for å flytte det. Et festerutenett, 0,1 m hvis du ikke velger et annet, gjør det lett å tegne rektangler.
- Dører blir i veggen sin. En merket dør viser avstandene fra hjørnene til åpningen, som du også kan skrive.
- Merk dørene der moduler kan bæres inn og ut; de får en blå dobbeltpil. Nødutganger er grønne, med et nødutgangsskilt som peker mot utgangen. Etiketter står alltid øverst.
- Lokaletegningen viser gulvarealet og det brukbare gulvarealet: uten søyler, inventar, områdene som skal holdes frie foran dører, og sperrede områder.
- *Skriv ut* skriver ut lokaletegningen på en side i liggende format, med størrelsen og gulvarealene i midten.
- Tall vises og skrives slik språket ditt skriver dem, f.eks. 12,5 på norsk og 12.5 på engelsk.
- En knapp øverst til høyre i hver tegning viser hele tegningen igjen, også for modultegninger.

## Versjon 0.6.0
Utgitt 2026-11-16
- Ny modul: ende B kan ha en annen endeprofil enn ende A, også av en annen standard i samme skala, for eksempel FREMO i den ene enden og MMM i den andre. Merk modulen som endevender når en asymmetrisk endeprofil bytter side. En asymmetrisk endeprofil, som FREMO-H0-B96, speiles nå i ende B, slik at den høye siden blir på samme side av sporet og to slike moduler passer uten avvik.
- Modultegninger viser typen endeprofil slik DWG- og SKP-tegninger gjør: endeprofilens form brettes inn i modulen ved hver ende, mørk der profilen ligger over skinneoverkant, og lys der den ligger under. Endeprofilens navn står langs hver ende, inne i modulen.
- Endeprofiler har et kortnavn, for eksempel *B96*, som vises i modultegninger. Uten kortnavn vises betegnelsen.
- Modultegninger fyller vinduet, med filhandlingene ved siden av, og kan skrives ut: *Skriv ut* skriver ut tegningen alene med modulens navn, tilpasset en liggende side.
- En modul identifiseres med eierens FREMO-prefiks og et FREMO-nummer, for eksempel *SFjä 012*, med et navn eller med begge deler. Et FREMO-nummer krever prefikset; uten nummer må modulen ha et navn. Eierens fulle navn kan også oppgis; eieren kan være en annen enn deg. Oppgi dem i *Ny modul*, og endre dem i ruten *Egenskaper* ved siden av modultegningen. Appen viser FREMO-betegnelsen sammen med navnet.
- Modulens FREMO-betegnelse, for eksempel *SFjä 7900*, eller ellers navnet, står på modulen, med eierens navn i mindre tekst under. Teksten går langs sporet, midt mellom endene, over sporet slik du leser den.

## Versjon 0.5.0
Utgitt 2026-11-15
- Tegninger lagres som vanlige JSON-filer, navngitt etter typen, for eksempel *Station Nord.module.json* eller *FREMO-H0-B96.endprofile.json*. De kan åpnes i hvilken som helst JSON-redigerer. Filer som er lagret med de tidligere filendelsene (.tdmodule, .tdendprofile og så videre), kan fortsatt åpnes.
- Åpne og importer tar imot alle JSON-filer; appen leser typen fra innholdet. Andre JSON-filer i en mappe eller et ZIP-arkiv hoppes over.
- Innstilling for skala: velg skalaen du arbeider i, så vises bare standarder og endeprofiler i den skalaen, sammen med landet ditt.

## Versjon 0.4.0
Utgitt 2026-11-15
- <registry>Siden Innstillinger, under Innstillinger i toppmenyen: brukernavnet ditt, landet du arbeider i, og API-nøkkelen din for Modulregisteret. Innstillingene lagres i nettleseren, også etter oppdateringer, og lagres aldri i filer.</registry>
- Endringslogg: når du lagrer en tegning, registreres brukernavnet ditt og datoen i den, én linje per person med den siste datoen. Loggen vises i egenskapspanelet. Uten brukernavn registreres ingenting, og problemindikatoren viser en advarsel.
- Standarder som bare gjelder i noen land, som MMM i Sverige, vises bare når du velger ett av disse landene i innstillingene; det samme gjelder tilleggene og endeprofilene deres. Tegninger som bruker dem, åpnes som vanlig. Dine egne standarder kan angi landene sine.
- Startsiden viser ikke lenger versjonsnummeret; det står i toppmenyen.

## Versjon 0.3.0
Utgitt 2026-11-15
- Informasjonssiden er nå den første siden, med avsnittene Generelt og Nettlesere som støttes. Startsiden med utkast og nylige filer finner du under Start i toppmenyen.
- Versjonsmerknader i appen: klikk på megafonen ved siden av versjonsnummeret. De vises på ditt språk.
- Problemindikator i toppmenyen: en grønn hake, eller et rødt tegn med antall problemer i dine egne katalogoppføringer (standarder, tillegg og unntak for tilpasning). Klikk på et problem for å åpne oppføringen og rette den.
- Velg språk med flagg i toppmenyen.
- Appen har et navn på hvert språk: Modultegneren, Module Draw, Modulritaren og Modulzeichner.
- De tyske tekstene bruker "du".
- Ikonene virker også uten nett.

## Versjon 0.2.0
Utgitt 2026-11-15
- Første offentlige forhåndsversjon, for utprøving. Appen heter nå **Modultegneren** (Module Draw på engelsk).
- En informasjonsside når appen starter, som også åpnes fra "Modultegneren" i toppmenyen.
- Redigering av endeprofiler: tegn endeprofilens overkant etter en målsatt tegning med linjer, buer og avrundinger (med hvilken side avrundingens sentrum ligger på), plasser spor og skruehull, med automatiske mål fra skinnetopp eller fra endeprofilens nedre venstre hjørne.
- Skriv ut en endeprofil på en liggende A4-side, med mål i papirstørrelse og tittelen "Standard Skala Betegnelse".
- Opprett moduler fra maler, med en ventemelding mens modulen tegnes, og vis endeprofiler, moduler og lokaletegninger.
- Katalog over standarder og endeprofiler med egne standarder, tillegg og unntak for tilpasning; importer endeprofiler fra filer.
- Fortsett arbeidet: knappene Lagre, Rediger og Forkast utkastet for hvert utkast. Utkast lagres automatisk i nettleseren; lagre tegningene dine i filer for å beholde og dele dem.
- Virker uten nett og kan installeres som en app; tekster på engelsk, svensk, tysk, dansk og norsk.

## Versjon 0.1.0
Utgitt 2026-11-13
- Første utrulling av appens grunnstruktur: kan installeres og virker uten nett.
