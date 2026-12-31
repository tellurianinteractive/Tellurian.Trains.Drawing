# Versionshinweise

## Version 0.32.2
Veröffentlicht am 2026-12-31
- Eine Layoutzeichnung mit mehreren Linien, die nicht miteinander verbunden sind, lässt sich wieder öffnen. Manche gaben beim Öffnen einen Fehler, je nachdem, welche Module ihren Namen in einer Beschriftung daneben hatten; nichts darin ist verloren gegangen.
- Ein importiertes Modul, das aus einer Geraden und einer anschließenden Kurve besteht oder umgekehrt, erhält seine Maße (Länge, Gerade, Radius, Winkel und Breite), wenn die Gleise dieser Form folgen.

## Version 0.32.1
Veröffentlicht am 2026-12-30
- Wenn du in der Zeichnung ein Gleis auswählst, scrollen die Bereiche zu seiner hervorgehobenen Zeile im Bereich *Gleise*.

## Version 0.32.0
Veröffentlicht am 2026-12-30
- **Ein Abschnitt eines Gleises kann zu einem Bahnhofsgleis gemacht werden**, wo du willst, auch auf einem langen Gleis, auf das nichts trifft und das **Teilen** nicht teilen kann. Wähle das neue Werkzeug **Gleisabschnitt**, oder klicke mit der rechten Maustaste auf das Gleis und wähle **Abschnitt markieren…**, markiere, wo Züge stehen können, oder gib die Abstände ein, und wähle das Gleis. Der Rest des Gleises bleibt daran angeschlossen.
- Das in der Zeichnung ausgewählte Gleis wird im Bereich *Gleise* hervorgehoben.

## Version 0.31.1
Veröffentlicht am 2026-12-30
- Ein Kurvenmodul lässt sich wieder öffnen, nachdem seine Segmente geändert wurden oder es neu gezeichnet wurde. Manche wurden gespeichert, ließen sich danach aber nur mit einem Fehler öffnen; jetzt öffnen sie sich, wie sie sind, und nichts ist verloren gegangen.

## Version 0.31.0
Veröffentlicht am 2026-12-29
- Auf der Seite *Neues Modul* kann Ende B **Keins: kein Kopfstück** sein, für ein Modul, in dem die Strecke endet. Es wird nur an Ende A mit einem Kopfstück gezeichnet, und seine Gleise enden an Prellböcken.

## Version 0.30.1
Veröffentlicht am 2026-12-29
- **Kopfstück hinzufügen** im Bereich *Umriss* macht die ausgewählte Linie des Umrisses zum Kopfstück, von Ecke zu Ecke, statt nach Lage und Breite zu fragen. Für ein schmaleres Kopfstück füge zuerst Ecken hinzu, wo es anfangen und enden soll.
- Ein Kopfstück, das verschoben oder breiter gemacht wird, bleibt an der Ecke stehen, an der seine Linie endet, und kann so nicht mehr außerhalb des Modulumrisses landen.

## Version 0.30.0
Veröffentlicht am 2026-12-28
- **Berichte ▸ Module nach verantwortlicher Person** ersetzt *Module nach Besitzer*: Der Bericht ist nach der Person gruppiert, die die Module zum Treffen mitbringt, und das ist nicht immer der Besitzer. Die Besitzer stehen bei jedem Modul.
- **Verantwortliche Person** lässt sich für jedes Modul einer Anlagenzeichnung unter *Ausgewähltes Modul* angeben. <registry>Bei Modulen von einem Treffen im Modulregister wird der Teilnehmer eingetragen, auf den das Modul angemeldet ist; hole die Module des Treffens erneut, um ihn bei den schon vorhandenen einzutragen.</registry>

## Version 0.29.2
Veröffentlicht am 2026-12-28
- In Safari und Firefox sagen das Menü *Datei* und seine Hilfe, wie du beim Speichern einer Datei den Ordner wählst: Das ist eine Einstellung im Browser.

## Version 0.29.1
Veröffentlicht am 2026-12-28
- Die Willkommensseite zeigt, was der Modulzeichner jetzt kann, auch Anlagenzeichnungen und Gleise auf Modulen, und verweist auf eine neue Seite, *Warum der Modulzeichner?*

## Version 0.29.0
Veröffentlicht am 2026-12-28
- **Modulgruppen**: Module, die in einer Strecke aufeinander folgen, z. B. die eines Bahnhofs, lassen sich zu einer Gruppe mit einem Namen machen. Verschiebst oder drehst du eines davon, folgt die ganze Gruppe als ein Stück. Eine Gruppe hat eine eigene Zeile unter *Strecken* und in der Zeichnung ein farbiges Band und ihren Namen.
- Mehrere Module einer Anlagenzeichnung wählst du mit Strg (Cmd auf einem Mac) oder Umschalt und einem Klick aus, unter *Strecken* und in der Zeichnung. Sie werden zusammen herausgenommen und als ein Stück verschoben und umgedreht, wenn sie in einer Strecke aufeinander folgen.
- **Berichte ▸ Module nach Besitzer** listet die in der Anlage platzierten Module nach Besitzer auf, auf A4-Seiten zum Drucken.
- Die Ecken einer Zone haben nummerierte Griffe, die du in der Zeichnung ziehst, und eine angeklickte Ecke wird auch in der Liste der Ecken ausgewählt. Dasselbe gilt für Einbauten und Sperrflächen in einer Raumzeichnung.

## Version 0.28.4
Veröffentlicht am 2026-12-23
- In Safari konnte **Datei ▸ Öffnen** endlos warten, nachdem eine Datei gewählt oder der Dialog abgebrochen wurde. Dieselbe Korrektur gilt überall, wo Dateien gewählt werden, z. B. beim Import.

## Version 0.28.3
Veröffentlicht am 2026-12-18
- Der Text einer Zone bleibt auch in einer L-förmigen Zone innerhalb von ihr und wird nie größer, als hineinpasst. Die Fläche der Zone in Quadratmetern steht darunter und wird im Bereich *Zone* angezeigt. Auch die Sperrflächen des Raums zeigen ihre Fläche.

## Version 0.28.2
Veröffentlicht am 2026-12-18
- Eine Zone in einer Anlagenzeichnung wird verschoben, indem du sie dort ziehst, wo kein Modul steht. Ihre Maße lassen sich dann von dort aus eingeben.
- Während Laufwege entlang der Modulseiten hinzugefügt werden, entfernt ein weiterer Klick auf eine Seite ihren Laufweg.

## Version 0.28.1
Veröffentlicht am 2026-12-18
- **Zeichnen ▸ Laufwege durch Duck-under** fügt einen Laufweg durch jedes Duck-under der schon gesetzten Module hinzu, das keinen hat, etwa in Anlagenzeichnungen von vor 0.28.0.

## Version 0.28.0
Veröffentlicht am 2026-12-18
- In einer Anlagenzeichnung folgen auf die Endbuchstaben der Module die Namen ihrer Endprofile, weiter innen auf dem Modul. Sie lassen sich mit **Namen der Endprofile anzeigen** unter *Eigenschaften* ausschalten. Die Meldungen über Enden, die nicht passen, und die Bereiche für Stöße und Verbinden nennen beide Enden mit ihren Endprofilen.
- Eine Anlagenzeichnung hat ein Menü **Zeichnen**, nach *Eigenschaften*, mit **Laufwege** und **Zonen**. Der Bereich dessen, was gezeichnet wird, steht in der Seitenleiste zuerst.
- **Zonen** für das Treffen: eine *reservierte Fläche*, etwa für eine andere Anlage, und ein *Publikumsbereich*, wo Besucher erlaubt sind. Sie werden über ihre Ecken gezeichnet oder nach Maß hinzugefügt. Ihr Text wird so groß geschrieben, wie er hineinpasst, und ihre Maße stehen daneben, ebenso bei den Sperrflächen des Raums. Ein Modul auf einer reservierten Fläche ist ein Fehler, in einem Publikumsbereich eine Warnung.
- **Laufwege entlang der Modulseiten**: Ein Klick nahe an einer Seite eines Moduls fügt einen Laufweg entlang dieser Seite hinzu, außerhalb der Bedienerbereiche. Er wird als Streifen ohne Mittellinie gezeichnet, folgt dem Modul, wenn die Anlage geändert wird, und ein daneben angeschlossenes oder eingefügtes Modul bekommt einen Laufweg an derselben Seite. Laufwege können weiterhin frei gezeichnet werden.
- Ein Modul mit **Duck-under** bekommt einen Laufweg hindurch, im rechten Winkel zum Gleis, wenn es gesetzt wird. Er wird auch schwach über das Modul gezeichnet, damit klar ist, wo man darunter durchgeht.

## Version 0.27.3
Veröffentlicht am 2026-12-17
- Laufwege sind in jeder Zoomstufe und beim Drucken so breit wie ihre Breite in der Zeichnung. Sie waren so viele Bildschirmpixel breit wie ihre Breite in Millimetern.
- Ein Gang zwischen zwei Modulen wird zwischen den Modulen selbst gemessen, nicht ab ihren Bedienerbereichen. Ein Bedienerbereich, der auf einem anderen Modul liegt oder den eines anderen Moduls überlappt, wird weiterhin angezeigt.

## Version 0.27.2
Veröffentlicht am 2026-12-17
- Wartungsupdate.

## Version 0.27.1
Veröffentlicht am 2026-12-17
- <registry>Wenn du *Wessen Module* du im Modulregister bearbeitest wählst, merkt sich die App die Wahl und trifft sie beim nächsten Mal wieder, auch nachdem die App geschlossen wurde. Die zuletzt geholten Module eines Besitzers werden sofort gezeigt, während sie neu geholt werden, und auch, wenn das Modulregister nicht erreichbar ist.</registry>
- Das Menü **Zuletzt** beginnt mit **Zuletzt verwendete leeren…**, das fragt, wie viele der zuletzt verwendeten Dateien bleiben (10, wenn du es nicht änderst), und **Entwürfe entfernen…**, das die gespeicherten Entwürfe entfernt, und die mit ungespeicherten Änderungen nur, wenn du das ankreuzt.
- Die Mindestbreite der Gänge und die Breite der Laufwege werden in Zentimetern angegeben, nicht in Metern. Eine Breite von 2 m oder mehr in einer gespeicherten Anlagen- oder Raumzeichnung, in Zentimetern ins Meterfeld eingegeben, wird als Zentimeter gelesen: Aus 80 m werden 80 cm.
- Beim Zeichnen von Laufwegen löscht die Entf-Taste den gerade gezeichneten Laufweg. Um einen Laufweg zu wählen und mit der Entf-Taste zu löschen, beende zuerst das Zeichnen.
- Im Moduleditor hat ein Gleis ein Menü, wenn du mit der rechten Maustaste darauf klickst: **Teilen** teilt es in eigene Gleise an seinen Punkten, wo andere Gleise abzweigen, an einfachen und doppelten Kreuzungsweichen und wo es den Umriss des Moduls kreuzt, aber nicht an Kreuzungen ohne Weichen; **Gleis…** zeigt den Bereich *Gleis*. **Teilen** gibt es auch im Bereich *Gleis*. Die Teile bleiben verbunden, sodass sie verschiedene Spurweiten oder Bahnhofsgleise bekommen können.

## Version 0.27.0
Veröffentlicht am 2026-12-17
- In einer Anlagenzeichnung können Laufwege für die Lokführer gezeichnet werden: Klicke in der oberen Leiste auf **Laufwege** und dann auf die Ecken eines Laufwegs. Ein Laufweg wird mit seiner Seite an den Kanten der Module gefangen und an anderen Laufwegen, sodass die Laufwege zusammenhängen.
- Ein Laufweg ist so breit wie der Mindestabstand zwischen den Modulen und folgt ihm, wenn er geändert wird, sofern er keine eigene Breite bekommt; ein Laufweg schmaler als der Mindestabstand ist eine Warnung unter *Prüfungen*. Klicke auf einen Laufweg, um seine Breite oder Beschriftung zu ändern oder ihn zu löschen.

## Version 0.26.2
Veröffentlicht am 2026-12-16
- Eine gedruckte Zeichnung füllt das beim Drucken gewählte Papier, z. B. A1 oder A0, nicht nur A4; in einer Anlagenzeichnung wachsen die Gleise mit dem Papier wie alles andere.

## Version 0.26.1
Veröffentlicht am 2026-12-16
- Die Menüs in der oberen Leiste sind schlichter Text wie Start, Katalog und Einstellungen daneben, ohne Pfeile, und ihre Einträge sind schlichte Zeilen, keine Schaltflächen; ein Menü ist so breit wie sein breitester Eintrag.
- Ein neues Menü **Zuletzt** in der oberen Leiste zeigt die Entwürfe, den zuletzt geänderten zuerst, und die zuletzt geöffneten Dateien: die Zeichnung, an der du zuletzt gearbeitet hast, etwa eine Anlagenzeichnung, ist von jeder Seite aus eine Wahl entfernt. Die zuletzt verwendeten Dateien sind von der Startseite dorthin umgezogen.
- Das Menü **Datei** ist auf jeder Seite in der oberen Leiste, mit **Öffnen…** und den Untermenüs **Neu** (Modul, Endprofil, Raumzeichnung, Anlagenzeichnung) und **Importieren** (Modul oder Endprofil aus DXF<registry>, Module aus dem Modulregister</registry>); ein Editor fügt darunter hinzu, was seine Zeichnung betrifft. Die Schaltflächen auf der Startseite sind weg.
- **Zuletzt verwendete Dateien leeren** im Menü *Zuletzt* vergisst die zuletzt geöffneten Dateien, ohne sie anzurühren.
- **Alle Entwürfe verwerfen**, im Menü *Zuletzt* und auf der Startseite, wirft alle Entwürfe auf einmal weg; es fragt vorher, wenn einige ungespeicherte Änderungen haben.
- <registry>Die Einträge des Modulregisters im Menü *Datei* werden auch ohne gültigen API-Schlüssel gezeigt, können aber erst gewählt werden, wenn der Schlüssel akzeptiert ist.</registry>
- <registry>Eine im Modulregister gespeicherte Zeichnung gilt als gespeichert, auch wenn sie aus einer Datei geöffnet wurde.</registry>
- In einer Anlagenzeichnung werden Gleise am Bildschirm ein Pixel breit gezeichnet und im Druck so dünn, wie der Maßstab es verlangt, damit die Gleise eines Bahnhofs zu unterscheiden sind statt ein blaues Band zu bilden: je größer der Raum, desto dünner, bis etwa 0,08 mm.
- In den Listen einer Anlagenzeichnung heißt ein Modul so, wie es darauf geschrieben steht: sein Name mit der Bezeichnung dahinter, z. B. *Tellby SFjä 7900*.

## Version 0.26.0
Veröffentlicht am 2026-12-16
- Der Name eines Moduls steht darauf, mit Präfix und Nummer, z. B. *SFjä 7900*, unter dem Namen statt der Besitzer; ohne Präfix stehen die Besitzer wie bisher darunter. Ein Name, der über ein gebogenes oder unregelmäßiges Modul hinausreichen würde, wird kleiner, damit er darauf bleibt.
- In einer Anlagenzeichnung steht ein Name, der auf seinem Modul nicht lesbar ist, in einer Beschriftung daneben, mit einer Linie zum Modul, dort, wo sie kein Modul, kein Hindernis und keine andere Beschriftung verdeckt. Ziehe eine Beschriftung dorthin, wo sie am besten passt; sie folgt dann ihrem Modul. Im Bereich *Ausgewähltes Modul* wählt **Name steht** zwischen auf dem Modul, in einer Beschriftung und wo er passt, und **Beschriftung neu platzieren** setzt eine verschobene Beschriftung zurück. Die Textgröße der Beschriftungen steht in den *Eigenschaften* der Anlagenzeichnung.
- Ein gebogenes Modul kann mit geraden Längsseiten gezeichnet werden, von Kopfstückecke zu Kopfstückecke, unter **Längsseiten** auf der Seite *Neues Modul*. Eine Seite, die einem Gleis zu nahe kommt, wird vermerkt.
- Ein Modul, das nicht aus Maßen gezeichnet ist, etwa ein von Hand gezeichneter oder importierter Bahnhof, wird entlang seines Gleises von einem Kopfstück zum anderen gemessen, ohne Zurücksetzen oder scharfe Kurven, und sein Name wird auf diesem Gleis zentriert.

## Version 0.25.2
Veröffentlicht am 2026-12-15
- In einer Anlagenzeichnung schränkt ein Suchfeld über den Modulen die Liste auf die ein, deren Name, Bezeichnung, Paket, Besitzer oder Bahnhof jedes eingegebene Wort enthält, unabhängig von Groß- und Kleinschreibung und mit oder ohne Akzente. Ein Modul mit Bezeichnung wird unter ihr aufgeführt, sodass „Salsborg“ „HLin 0001 Salsborg förgrening“ findet.
- Im Moduleditor kann ein ausgewähltes Kopfstück durch Ziehen entlang seiner Linie verschoben, durch Ziehen einer Ecke oder mit **Breite des Kopfstücks** im Bereich *Enden* breiter oder schmaler gemacht und mit **Kopfstück löschen** gelöscht werden. Die Seiten folgen den Ecken des Kopfstücks, und seine Enden bleiben, wo die Gleise es erreichen.

## Version 0.25.1
Veröffentlicht am 2026-12-15
- Die Menüs *Datei* und *Eigenschaften* sowie *Rückgängig* und *Wiederholen* sind in der blauen Leiste oben, in der Reihenfolge Start, Datei, Katalog, Eigenschaften, Einstellungen, und der Name der Zeichnung und ob sie im Browser gespeichert ist, stehen in ihrer Mitte, auf einem schmalen Bildschirm nach den Menüs. Die Zeile unter der blauen Leiste ist weg, sodass die Zeichnung mehr Platz bekommt.
- Ein Gleiselement, das zu keinem Gleis in der Gleisliste des Moduls gehört, ist kein Problem mehr: Gleise wie Nebengleise dürfen in der Liste fehlen. Ein Gleis ohne Gleiselemente ist weiterhin eines.

## Version 0.25.0
Veröffentlicht am 2026-12-15
- Jeder Editor hat eine Menüleiste über der Zeichnung. *Datei* enthält, was der Bereich *Archiv* hatte, Speichern, Speichern unter…, Entwurf verwerfen und den Rest, und *Drucken*. *Eigenschaften* enthält, was du festlegst, wenn du eine Zeichnung beginnst, und selten änderst, etwa Name und Besitzer eines Moduls oder den Raum einer Anlagenzeichnung. Der Bereich *Archiv*, die Bereiche *Anlage* und *Module platzieren* der Anlagenzeichnung und der Bereich *Eigenschaften* des Moduls sind weg, sodass die Bereiche der Zeichnung selbst dienen.
- In einer Anlagenzeichnung sind *Rückgängig* und *Wiederholen* in der Menüleiste, und wie ein gewählter Stoß oder ein freies Ende passt, steht im Bereich *Verbindung*, der nur dann erscheint. Die Strecken kommen direkt nach der Zeichnung, die nicht platzierten Module danach.
- In einer Anlagenzeichnung ist ein Modul entweder in der Anlage oder in der Liste der nicht platzierten Module, nie dazwischen. Ein Modul, das nicht mehr platziert werden kann, etwa eines, das allein in einer eigenen Strecke geblieben ist, oder eines, dessen Ende aus seiner Zeichnung verschwunden ist, kommt zurück in die Liste der nicht platzierten Module, auch in einer früher gespeicherten Zeichnung. Die anderen bleiben, wo sie stehen. Der Hinweis, dass ein Modul seinen Platz verloren hat, entfällt.

## Version 0.24.1
Veröffentlicht am 2026-12-15
- Jedes Ende eines Moduls hat einen Buchstaben, A, B, C …, der im Moduleditor und in Anlagenzeichnungen daneben steht. In einer Anlagenzeichnung wird ein Ende nur mit seinem Buchstaben benannt, zum Beispiel *Charlottendal, C*, sodass du nicht mehr raten musst, welches Ende gemeint ist. Ein Kopfstück, das ein Gleis erreicht, bekommt seinen Buchstaben auch, bevor es ein Endprofil hat.
- Eine Zeichnung wird nie in einer Datei einer anderen Art von Zeichnung gespeichert, etwa eine Anlagenzeichnung in der Datei einer Raumzeichnung: Du wirst gefragt, wo sie gespeichert werden soll, mit einem Namen ihrer eigenen Art.
- Die Versionshinweise erwähnen keine Änderungen mehr, die später wieder geändert wurden.

## Version 0.24.0
Veröffentlicht am 2026-12-15
- Ein Modul hat eine Zahl von Beinen, in seinen Eigenschaften. Leer gelassen, wird sie geschätzt: keine für ein Duck-under oder ein Modul kürzer als 500 mm, sonst vier.
- In einer Anlagenzeichnung sind zwei miteinander verbundene Module, die beide weniger als zwei Beine haben, eine Warnung, da sie nicht stehen können.

## Version 0.23.2
Veröffentlicht am 2026-12-15
- Im Moduleditor steht *Kein Endprofil* an erster Stelle in der Liste der Endprofile eines Kopfstücks, wo es leicht zu finden ist, wenn du eines entfernen willst.
- Ein als *Künftige Erweiterung* markiertes Gleis wird wie jedes andere gezeichnet, mit einem Kreuz an seinem Ende am Kopfstück, das nicht mit anderen Modulen verbunden wird.

## Version 0.23.1
Veröffentlicht am 2026-12-14
- In einer Anlagenzeichnung werden Module an jedem Kopfstück verbunden, das Gleise erreichen, auch bevor die Kopfstücke Endprofile haben, wie bei einem aus einer Zeichnung importierten Modul. Dann wird stattdessen geprüft, ob die Gleise fluchten. Vorher ließ sich ein solches Modul mit nichts verbinden.
- Wenn ein Modul irgendwo nicht stehen kann, nennt die Meldung den wirklichen Grund.
- Module werden mit fluchtenden Gleisen verbunden, auch wenn ein Gleis nicht in der Mitte seines Endprofils liegt. 1F480 und 1F280, beide mit dem Gleis 140 mm von einer Seite, passen jetzt zusammen; vorher wurden sie als unpassend markiert und 100 mm seitlich versetzt platziert.
- Zwei Endprofile passen (grün), wenn mindestens zwei Schraubenlöcher übereinstimmen, die Landschaft passt und die Gleise dieselbe Spurweite und denselben Gleisabstand haben. Ohne die Landschaft ist der Stoß gelb, ohne die Schraubenlöcher braucht er Zwingen. Zwei gleiche asymmetrische Endprofile, die gegeneinander gedreht sind, sind gelb.

## Version 0.23.0
Veröffentlicht am 2026-12-14
- In einer Anlagenzeichnung zeigt *Verbunden mit* beim gewählten Modul unter *Strecken*, mit welchem Ende es verbunden ist, und du kannst jedes andere freie Ende wählen, z. B. eines der drei Enden eines Bahnhofs. Das Modul kommt sofort dorthin, mit allem, was mit ihm verbunden ist.
- Ein hinzugefügtes Modul wird immer an die Strecke angesetzt. Das Feld für eine separate Strecke steht für sich, und jede Strecke hat ein eigenes Feld, um ein Modul am Ende anzusetzen.

## Version 0.22.0
Veröffentlicht am 2026-12-14
- In einer Anlagenzeichnung stehen die Liste der Module und die Listen der Strecken nebeneinander, und jede wird für sich gescrollt, sodass ein Modul nur ein kurzes Stück von der einen in die andere gezogen wird.
- Ziehe ein Modul aus seiner Strecke zurück in die Liste der Module, um es herauszunehmen.
- Die Schaltflächen zum Hinzufügen von Modulen stehen unter *Module hinzufügen*, das zugeklappt ist, wenn es Module gibt.

## Version 0.21.0
Veröffentlicht am 2026-12-14
- Eine Anlage wird mit Listen aufgebaut: Unter *Strecken* hat jede Strecke und jeder Zweig eine Liste der Module. Ziehe Module aus der Liste der Module hinein, nach oben und unten und zwischen Strecken, oder benutze die Pfeile. Die Zeichnung folgt den Listen.
- Module können in jeder Reihenfolge stehen, ob sie passen oder nicht. Wie jeder Stoß passt, wird nur markiert, damit du es dir ansehen kannst, wann du willst.
- Die Listen bleiben so, wie du sie ordnest, und ein Bahnhof, der verschoben wird, nimmt seine Zweige mit.
- In der Zeichnung ziehst du ein Modul oder das Ankersymbol, um alles zu verschieben, was damit verbunden ist, und den runden Pfeil am Ankermodul, um es zu drehen.

## Version 0.20.0
Veröffentlicht am 2026-12-14
- Ziehe ein Modul, um alles zu verschieben, was mit ihm verbunden ist. Klicke auf einen Stoß, um ihn zu trennen oder dort ein Modul einzufügen. Ein platziertes Modul kann umgedreht werden, den Platz mit seinem Nachbarn tauschen oder herausgenommen werden.
- Jeder Stoß ist damit markiert, wie er passt, und *Prüfungen* listet auf, was nicht stimmt, etwa Module, die sich überlappen, und zu schmale Gänge.
- *Reihenfolge der Module* listet die platzierten Module in der Reihenfolge auf, in der sie verbunden sind, mit ihren Zweigen.
- *Aufbaumaße* sagen, wohin eine Gruppe von Modulen gehört, gemessen von Wänden oder Säulen. *Drucken* gibt den Raum mit allen Modulen auf einer Seite aus.

## Version 0.19.0
Veröffentlicht am 2026-12-12
- In einer Raumzeichnung werden Säulen, Einbauten und Sperrflächen jeder Form genau platziert und bemessen, indem du ihre Maße eingibst. Ein Rechteck hat Breite, Tiefe und Drehung und wird mit seiner Mitte oder mit der Ecke platziert, die du von den Wänden aus gemessen hast; jede andere Form hat eine Tabelle ihrer Ecken. Die Ecken sind in der Zeichnung nummeriert.
- *Nach Maß hinzufügen* fügt eine Säule, Einbauten oder eine Sperrfläche hinzu, ohne in die Zeichnung zu klicken.
- Die Tabelle der Wände zeigt alle Ziffern von X und Y.

## Version 0.18.0
Veröffentlicht am 2026-12-12
- *Neue Anlagenzeichnung…* auf der Startseite: Wähle eine Raumzeichnung und füge Module aus Dateien, einem ZIP-Archiv oder einem Ordner hinzu. Wähle ein Modul aus, um es im Moduleditor zu korrigieren, und übernimm die Änderungen mit *Anlagenzeichnung aktualisieren*.
- <registry>In einer Anlagenzeichnung holt *Von einem Treffen holen…* alle für ein Treffen angemeldeten Module, auch die ohne Zeichnung, die du zeichnen kannst. Ein korrigiertes Modul wird im Modulregister gespeichert und in die Anlagenzeichnung zurückgelesen.</registry>
- <registry>*Module im Modulregister…* auf der Startseite: Suche einen Besitzer, öffne die Zeichnung eines Moduls aus dem Register oder erstelle eine fehlende, und lade sie hoch, ohne Dateien dazwischen.</registry>
- <registry>*Im Modulregister speichern als…* im Bereich *Archiv* speichert eine eigene Zeichnung als die eines dort registrierten Endprofils, Moduls oder Treffpunkts.</registry>
- <registry>Der API-Schlüssel in den *Einstellungen* wird beim Speichern mit dem Modulregister geprüft. Funktionen und Hilfe zum Register werden nur mit einem gültigen Schlüssel gezeigt.</registry>
- Zwei Ecken oder Punkte einer Zeichnung können an derselben Stelle liegen, etwa während du X und Y einer neuen Ecke nacheinander eingibst; bisher hielt das die Seite an. Eine Linie ohne Länge steht in der Problemliste, bei einem Endprofil unter *Abgeleitete Eigenschaften*, bis du einen ihrer Punkte verschiebst oder löschst.

## Version 0.17.1
Veröffentlicht am 2026-12-11
- Ein Fehler auf einer Seite hält die App nicht mehr an: Die Seite zeigt *Etwas ist schiefgegangen* und bietet *Problem melden* an. Der Bericht enthält den Fehler und, wenn du willst, die Zeichnung, wie sie zuletzt automatisch gespeichert wurde. Lade ihn herunter und erstelle ein Issue auf GitHub, das mit dem Fehler ausgefüllt ist; ziehe die Berichtsdatei hinein. Ein Bericht bleibt erhalten, auch nach einem Neuladen, bis du ihn löschst: Der Fehler-Knopf in der oberen Leiste öffnet ihn.

## Version 0.17.0
Veröffentlicht am 2026-12-11
- Ein Modul, dessen Endprofil sein Kopfstück nur berührt, etwa zwei Endprofile, die nicht beide auf ein Kopfstück passen, öffnet sich wieder, statt die App anzuhalten. Die Problemliste zeigt, an welchem Ende ein Gleis außerhalb des Kopfstücks liegt.
- Auf einem Modul mit gezeichneten Gleisen, etwa einem aus einer DXF- oder SketchUp-Datei importierten, wird ein Endprofil, das du für ein Kopfstück wählst, hinzufügst oder änderst, dort platziert, wo seine Gleise auf die zum Kopfstück gezeichneten Gleise treffen, auch umgedreht, wenn es so passt. Ein Doppelgleis mit 46 mm und eines mit 57 mm auf demselben Kopfstück bekommen je ihr eigenes Endprofil.
- *Internes Kopfstück* im Bereich *Enden*: für ein Kopfstück, das an ein bestimmtes anderes Modul angeschlossen wird, etwa den nächsten Teil eines Bahnhofs aus mehreren Modulen, ohne Norm-Endprofil. Es braucht kein Endprofil, und in einer Anlagenzeichnung wird der Stoß daran geprüft werden, ob die Gleise fluchten.
- *Spurweite* im Bereich *Gleis*: die Spurweiten eines Gleises, etwa H0, H0m oder H0e, und zwei für ein Gleis mit gemischter Spurweite auf drei Schienen. Schmalspur wird heller gezeichnet.
- *Künftige Erweiterung* im Bereich *Gleis*: Ein Gleis, das auf einem noch nicht gebauten Modul weitergehen soll, braucht dort, wo es an einem Kopfstück endet, kein Endprofil.
- Beim Speichern einer Zeichnung, deren Datei auf der Festplatte geändert wurde, etwa von OneDrive, versucht die App zuerst noch einmal, sie an derselben Stelle zu speichern, und fragt nur dann, wo sie gespeichert werden soll, wenn das nicht gelingt.
- SketchUp-Nutzer können das Werkzeug *skp2module* von der Seite *Modul aus DXF importieren* herunterladen und ihre SketchUp-Dateien darauf ziehen, um Modulzeichnungen zu bekommen.
- Der Seitentitel ist in der Sprache, die du gewählt hast, auch auf Seiten, die keinen hatten, und die Seite für eine unbekannte Adresse ist übersetzt.

## Version 0.16.3
Veröffentlicht am 2026-12-11
- Das Speichern einer Zeichnung, deren Datei seit dem Öffnen auf der Festplatte geändert wurde, schlägt nicht mehr fehl: Die App fragt dich stattdessen, wo sie gespeichert werden soll. Fehlermeldungen zu Dateien enden nicht mehr mit „undefined“.

## Version 0.16.2
Veröffentlicht am 2026-12-11
- Wartungsupdate.

## Version 0.16.1
Veröffentlicht am 2026-12-08
- Radius und Winkel eines Bogenmoduls werden unter das Gleis geschrieben, gedreht wie der Name des Moduls, sodass sie Name und Besitzer nicht mehr verdecken.
- Zeichnungen werden mit auf vier Dezimalstellen gerundeten Zahlen gespeichert, sodass 499,99999999999994 mm als 500 gespeichert wird. Dateien öffnen sich wie bisher, und ein Endprofil, das aus einer von dieser Version gespeicherten Datei importiert wird, gilt nicht als Änderung des Endprofils in deinem Katalog.

## Version 0.16.0
Veröffentlicht am 2026-12-07
- *Endprofil aus DXF importieren…* auf der Startseite zeichnet ein Endprofil deines Katalogs nach der Zeichnung der Norm neu, als DXF-Datei gespeichert: die Form des Kopfstücks mit ihren Bögen, seine Gleise und seine Schraubenlöcher. <registry>Das Endprofil behält Bezeichnung, Norm und Verweis ins Modulregister, und die Seite zeigt es neben dem Endprofil, wie es jetzt ist. Öffne es im Editor, um es zu prüfen, und lade es von dort ins Modulregister hoch, auch um eine Zeichnung zu ersetzen, die das Register schon hat.</registry>

## Version 0.15.0
Veröffentlicht am 2026-12-07
- *Modul aus DXF importieren…* auf der Startseite macht eine Modulzeichnung aus einem Modul, das in einem CAD-Programm wie SketchUp gezeichnet und als DXF-Datei gespeichert wurde: Umriss, Kopfstücke, Segmente, Arbeitsbereiche und Gleise. Jedes Kopfstück bekommt dann seine Endprofile, ausgewählt unter denen der Norm, die zu den bis dorthin gezeichneten Gleisen passen.
- Wo sich zwei Gleise kreuzen, wählst du die Kreuzung aus und legst im Bereich *Kreuzung* fest, ob sie eine einfache Kreuzung, eine *Einfache Kreuzungsweiche* oder eine *Doppelte Kreuzungsweiche* ist; *Andere Seite* setzt eine einfache Kreuzungsweiche in den anderen stumpfen Winkel. Kreuzungsweichen werden als Striche neben den Gleisen gezeichnet.
- Drehscheiben: ein importierter Kreis in der Größe einer Drehscheibe, auf den Gleise treffen, wird als Drehscheibe gezeichnet. Wähle sie aus, um *Durchmesser* und *Gleiswinkel* zu ändern, oder ziehe am Rand, um sie zu verschieben; die Gleise enden rechtwinklig am Rand.
- *Endprofile zeigen* im Bereich *Bearbeiten* zeichnet jedes Endprofil neben sein Kopfstück, von außerhalb des Moduls gesehen, und *Endprofil fehlt* neben jedes Kopfstück ohne Endprofil, auch beim Drucken, sodass die Zeichnung dem Besitzer des Moduls zum Bestätigen oder Korrigieren geschickt werden kann.
- Ein Kopfstück ohne Endprofil steht in der Problemliste, bis es eines bekommt.

## Version 0.14.0
Veröffentlicht am 2026-12-02
- Die Gleise eines Moduls werden mit dem Werkzeug *Gleis* Punkt für Punkt gezeichnet, als Linien zwischen den Punkten. Die Punkte rasten an Gleisenden, an Punkten und Linien anderer Gleise und an den Gleislagen der Endprofile ein; Doppelklick oder Enter beendet das Gleis. Ein Gleis, das auf einem anderen Gleis beginnt oder endet, auch zwischen dessen Punkten, zweigt dort als Weiche ab.
- Der Bereich *Gleis* listet die Punkte des gewählten Gleises auf Zehntelmillimeter, wo du Punkte eingeben, hinzufügen und löschen kannst. Die Punkte lassen sich auch in der Zeichnung ziehen; dort angeschlossene Gleise folgen.
- *Paralleles Gleis* im Bereich *Gleis* kopiert das gewählte Gleis nach links oder rechts mit einem angegebenen Gleisabstand, der auch in den Knicken gehalten wird.
- *Fangraster* und *Messen von* im Bereich *Bearbeiten*: Punkte rasten an einem Raster mit gewählter Weite ein, und Positionen werden in Millimetern von einer Ecke des Moduls eingegeben und angezeigt, der unteren linken, wenn du keine andere wählst.
- Der Umriss eines Moduls wird mit Werkzeug und Bereich *Umriss* als beliebiges Polygon gezeichnet: Ecken hinzufügen, ziehen oder eingeben und löschen. *Kopfstück hinzufügen* setzt ein Kopfstück auf eine beliebige gerade Seite, auch eine schräge.
- Im Bereich *Enden* werden Endprofile *Ab oberer Kante* platziert, mit demselben Maß an beiden Enden, und mit *Endprofil hinzufügen* können mehrere Endprofile auf einem Kopfstück sitzen.
- Ein Bahnhofsmodul kann ohne durchgehende Gleise angelegt werden: Wähle *Betriebsstelle* auf der Seite *Neues Modul* oder entferne den Haken bei *Durchgehende Gleise zeichnen* im Bereich *Enden*. Jedes Gleis des Endprofils bekommt dann ein kurzes *Gerades Gleis ab den Enden* (20 mm, wenn du es nicht änderst), an dessen innerem Ende die Gleise des Bahnhofs angeschlossen werden.
- Der Bereich *Gleisplan* zeigt die Gesamtlänge der Gleise des Moduls. Die Gleise werden geprüft: Weichen, die sich nicht bauen lassen, Gleise, die an einem Kopfstück neben den Gleisen des Endprofils enden, und Gleise des Endprofils ohne angeschlossenes Gleis, z. B. *Ende B, oberes Gleis hat kein angeschlossenes Gleis*. Probleme stehen in der Problemliste und werden in der Zeichnung markiert.
- Ein Modul, dessen Gleise oder Umriss du von Hand gezeichnet hast, wird nicht mehr aus seiner Vorlage neu gezeichnet.
- Das Stromsystem gehört zu jedem Ende eines Moduls, nicht zum Endprofil: Kreuze im Bereich *Enden* *Zweileiter*, *Dreileiter* oder beides an, je nachdem, wie das Ende verdrahtet ist. Enden in älteren Dateien behalten, was ihr Endprofil angab.
- Der Endprofil-Editor kann ein Profil *Symmetrisch von links* oder *Symmetrisch von rechts* machen.
- Jeder Bereich lässt sich mit dem Pfeil oben rechts auf seine Überschrift einklappen und bleibt eingeklappt, auch in den anderen Editoren. Ein Warnzeichen an einem Bereich zeigt, dass darin etwas zu korrigieren ist.
- Ein Ladering wird angezeigt, während deine Arbeit beim Start der App wiederhergestellt wird.

## Version 0.13.1
Veröffentlicht am 2026-12-01
- Im Endprofil-Editor misst *Messen von* *SOK und Mittellinie* seitlich von der Mitte der Platte, wie sie jetzt ist, sodass die Mitte in der Mitte bleibt, wenn eine Seite der Platte verbreitert wurde. Höhen werden weiter von SOK gemessen.
- *Löcher ersetzen* im Bereich *Bearbeiten* des Endprofil-Editors entfernt alle Schrauben- und Führungsstiftlöcher und fügt die des in *Löcher von* gewählten Endprofils hinzu, eines Endprofils derselben Norm. Löcher, die nicht ganz in die Platte passen, werden weggelassen.
- Den Trenner zwischen Zeichnung und Bereichen in den Editoren kannst du ziehen oder mit den Pfeiltasten verschieben, um den Bereichen mehr oder weniger Breite zu geben; Doppelklick stellt die Standardbreite wieder her. Die Breite wird gespeichert, und mit mehr Breite stapeln sich die Bereiche in Spalten, sodass weniger zu scrollen ist.
- Ein neues App-Symbol.

## Version 0.13.0
Veröffentlicht am 2026-11-30
- Die Seite *Katalog* hat Reiter für *Normen* (jede mit ihren Zusätzen darunter), *Endprofile* (mit Ausnahmen) und *Räume* und ordnet alles nach Maßstab (der größte zuerst), dann Norm, dann Endprofil oder Raum, wie auch die Auswahllisten an anderen Stellen.
- <registry>*Aus dem Modulregister holen* importiert sofort, ohne Vorschau zum Auswählen: Das Register ist die Wahrheit, und Fehler werden dort korrigiert.</registry>
- *Speicher in diesem Browser* steht jetzt auf der Willkommensseite statt in den *Einstellungen*, weil er alle deine Daten im Browser betrifft: Entwürfe, zuletzt verwendete Dateien, Katalog und Einstellungen.
- <registry>Der Katalog hat *Räume*: *Aus dem Modulregister holen* bringt auch die Treffpunkte im Land aus den *Einstellungen* mit ihren Raumzeichnungen. *Zeichnung erstellen* zeichnet einen Raum, der noch keine Zeichnung hat, mit seinem Namen, seiner Adresse und seinem Verweis ins Register.</registry>
- <registry>Eine Raumzeichnung kann mit *In meinem Katalog speichern* in deinem Katalog gespeichert werden, und die Zeichnung eines Treffpunkts des Registers mit *Ins Modulregister hochladen* hochgeladen werden, wenn das Register dir erlaubt, den Raum zu bearbeiten.</registry>
- Ein Schraubenloch in einem Endprofil ist für eine *Verbindungsschraube* oder einen *Passstift* und kann als *optional* markiert werden, wenn die Norm es empfiehlt, aber nicht verlangt. Passstiftlöcher sind grau gefüllt, optionale Löcher gepunktet. Passstifte in früheren Dateien öffnen sich als Passstiftlöcher.
- Eine Anlagenzeichnung zählt nur vorgeschriebene Löcher für Verbindungsschrauben, wenn sie prüft, ob zwei Enden verschraubt werden können, und jetzt reichen zwei übereinstimmende Löcher (bisher drei).
- Raumzeichnungen werden als *.locality.json* und Anlagenzeichnungen als *.layoutdrawing.json* gespeichert. Dateien mit dem Namen *.hall.json* oder *.hallplan.json* (bis Version 0.12) öffnen sich weiterhin und werden unter dem neuen Namen gespeichert.
- Jede Datei, die der Modulzeichner speichert, enthält die Version des Modulzeichners, die sie gespeichert hat.
- Das gemeinsame Modell, das Dateiformat und die Zeichnungsansichten kommen jetzt aus den Paketen Tellurian.Trains.Models, gemeinsam mit den anderen Tellurian-Trains-Apps. Dateien werden wie bisher gelesen und geschrieben.
- Ein Endprofil oder eine Raumzeichnung, das bzw. die mit *Speichern unter…* unter einer neuen Bezeichnung oder einem neuen Namen gespeichert wird, wird ein neues Endprofil bzw. eine neue Raumzeichnung mit eigener Id, und beide erscheinen unter den zuletzt verwendeten Dateien. <registry>Die ursprüngliche Datei bleibt unverändert, und das Modulregister erhält das neue als neues Endprofil bzw. neue Raumzeichnung.</registry> Module behalten ihre Id.
- Ein Modul kann mit seinen Kopfstücken gezeichnet werden, bevor es Endprofile hat: Wähle auf der Seite *Neues Modul* *Noch keins: nur Kopfstücke* und gib die Breite der Kopfstücke ein. Klicke im Moduleditor auf ein Kopfstück und wähle sein Endprofil im Bereich *Enden*. Ein Endprofil darf schmaler oder breiter als sein Kopfstück sein: Der Teil außerhalb des Kopfstücks wird nicht gezeichnet und nicht geprüft, wenn Module in einer Anlagenzeichnung verbunden werden.
- Ein anderes Endprofil an einem Ende behält die Breite des Kopfstücks; früher bekam das Modul die Breite des neuen Endprofils.
- Ein Gleis eines Endprofils ist *Zweileiter*, *Dreileiter* oder *Zwei- und Dreileiter*: ein Dreileitergleis, auf dem auch Zweileiterfahrzeuge fahren können. Eine Anlagenzeichnung ist Zweileiter, wenn sie nicht Dreileiter angibt, und eine Zweileiteranlage nimmt Zwei- und Dreileitermodule nur, wenn sie sie zulässt. Stöße werden an beiden Enden gegen das Schienensystem der Anlage geprüft, und Module, die nicht zum Schienensystem der Anlage passen, werden gemeldet.
- Die Menüleiste bleibt oben im Fenster, wenn du eine lange Seite scrollst.

## Version 0.12.0
Veröffentlicht am 2026-11-28
- Der Endprofil-Editor gibt die *Gleishöhe* und für jedes Gleis seine *Höhe ab Gleisunterkante* an, statt der Kanten der Platte unter Schienenoberkante. Eine geänderte Gleishöhe verschiebt den Teil der Platte, auf dem das Gleis liegt.
- Der Endprofil-Editor warnt vor Gleisen, die sich überlappen (außer einem Dreischienengleis, das eine Schiene teilt), vor Schraublöchern, die sich oder ein Gleis überlappen, und vor einem Gleis, das nicht auf der Platte liegt.
- <registry>Ist das Modulregister nicht erreichbar, sagt die Meldung, warum: kein Netz, der Browser hat die Antwort blockiert, keine Antwort in der Zeit oder ein Fehler des Registers.</registry>
- <registry>Beim Import von Endprofilen ist eine neuere Version eines Profils, das Sie schon haben, von Anfang an angehakt, und Profile aus dem Modulregister werden immer von dort aktualisiert.</registry>
- Eine neue Version des Dateiformats, gemeinsam mit den anderen Tellurian-Trains-Apps: ob ein Modul eine Durchkriechstelle hat, ein Streckenende ist und welche Spurweiten es hat, wird aus der Zeichnung ermittelt statt gespeichert. Dateien früherer Versionen werden wie bisher gelesen.

## Version 0.11.1
Veröffentlicht am 2026-11-26
- Schaltflächen, die Daten lesen oder speichern, zeigen während der Arbeit ein Drehsymbol, und die übrigen solchen Schaltflächen der Seite warten, bis sie fertig sind.
- <registry>Normen aus dem Modulregister werden mit deinen gleichnamigen zusammengeführt, sodass der Katalog nie zwei Normen mit demselben Namen hat. Die Angaben des Registers haben Vorrang.</registry>
- <registry>Eine Norm, die eine andere erweitert, z. B. aus dem Modulregister, bietet die Endprofile der erweiterten Norm an.</registry>
- Eine Norm in deinem Katalog hat nur einen Kurznamen, einen Maßstab und Länder; die Spurweite wird für jedes Gleis in den Endprofilen angegeben. <registry>Nach dem Holen aus dem Modulregister werden dessen Normen nicht mehr als Probleme aufgeführt.</registry>
- Ein neues Endprofil schlägt die Spurweite der vorhandenen Endprofile der Norm vor.

## Version 0.11.0
Veröffentlicht am 2026-11-26
- <registry>*Aus dem Modulregister holen* auf der Seite *Katalog* holt die Normen und Endprofile des Registers für deinen Maßstab und dein Land herein, zur Auswahl wie beim Import einer Katalogdatei.</registry>
- <registry>Endprofile, von denen das Register keine Zeichnung hat, sind mit *keine Zeichnung* markiert. *Zeichnung erstellen* zeichnet eine aus der Vorlage und behält Bezeichnung und Verweis ins Register; bis dahin kann es nicht an einem Modul verwendet werden.</registry>
- <registry>Ein Endprofil, das du selbst gezeichnet hast, mit derselben Bezeichnung, Norm und demselben Maßstab wie eines, von dem das Register keine Zeichnung hat, wird beim Holen das des Registers: Es behält deine Zeichnung, und Module, die es verwenden, werden beim Öffnen darauf umgestellt.</registry>
- <registry>*Ins Modulregister hochladen* im Bereich *Archiv* speichert eine Endprofilzeichnung als neue Revision im Register. Dafür braucht es deinen API-Schlüssel in den *Einstellungen*, und das Register muss dir erlauben, Endprofile zu verwalten.</registry>

## Version 0.10.0
Veröffentlicht am 2026-11-24
- Die App hat keinen eigenen Katalog mehr: Der Katalog gehört dir. Importiere auf der Seite *Katalog* eine Katalogdatei (.catalogue.json), z. B. von deinem Verein; sie bringt ihre Maßstäbe, Normen, Zusätze und Kompatibilitätsausnahmen mit den Endprofilen mit, die du wählst. Jeder Eintrag kann geändert und gelöscht werden.
- Endprofile in einem Modul, die deinem Katalog fehlen, werden im Bereich *Archiv* aufgelistet, wo du sie im Katalog speichern kannst.
- Moduleditor, Bereich *Segmente*: *Anzahl Segmente* teilt das Modul in Segmente gleicher Länge entlang des Gleises, in einer Kurve auch mit gleichem Winkel. *Gleich lang machen* gleicht die Segmente an, die das Modul hat. Eine Segmentgrenze in einer Kurve kann auch über ihren *Winkel vom Anfang der Kurve* platziert werden.
- Nur eine Betriebsstelle hat Gleise im Bereich *Gleise*; ein Streckenmodul bekommt keine, außer du fügst sie hinzu. Die Bezeichnung jedes Gleises steht in der Zeichnung.
- Unter einem Titel mit Präfix, der schon sagt, wem das Modul gehört, werden die Namen der Besitzer weggelassen.
- Tastenkürzel funktionieren in jedem Editor überall auf der Seite, außer während du in ein Feld schreibst: 1–9 wählen ein Werkzeug, 0 passt die Zeichnung in die Ansicht ein, Strg+Z und Strg+Y machen rückgängig und wiederholen, Entf löscht, die Pfeiltasten verschieben die Auswahl um 1 mm (10 mm mit Umschalt) und Esc bricht ab. Die Hilfe jedes Editors listet sie auf.
- Eine neue Version des Dateiformats, gemeinsam mit den anderen Tellurian-Trains-Apps. Dateien früherer Versionen werden wie bisher gelesen und in der neuen Version gespeichert.
- Eine Zeichnung, die nicht gelesen werden kann, sagt warum, statt den Editor anzuhalten.
- Nach *Kurve spiegeln* wird die Ansicht wieder an das ganze Modul angepasst.

## Version 0.9.0
Veröffentlicht am 2026-11-18
- Moduleditor: ein neuer Bereich *Enden*. Gib Ende A oder Ende B ein anderes Endprofil im Maßstab des Moduls, und das Modul wird damit neu gezeichnet. *Wenden* dreht das Kopfstück eines asymmetrischen Endprofils mit der anderen Seite nach außen; *Endewender* folgt von selbst.
- *Kurve spiegeln* im Bereich *Bearbeiten* lässt ein gebogenes Modul in die andere Richtung drehen. Die Segmentgrenzen behalten ihre Lage entlang des Gleises; liegen die Gleise außerhalb der Mitte des Kopfstücks, wirst du vorher gefragt, da sich ihre Knicke verschieben.
- Wenn du ein Modul öffnest, werden Endprofile aktualisiert, die sich in deinem Katalog geändert haben. Der Bereich *Archiv* zeigt, welche; speichere das Modul, damit sie in seiner Datei bleiben.
- Der Titel einer Endprofilzeichnung lässt Wörter weg, die sich wiederholen, z. B. *FREMO/H0-RE B96L* statt *FREMO/H0-RE H0 FREMO H0 B96L*.
- Hilfe: Ein *?* auf der Startseite, im Katalog, in den Einstellungen und in jedem Bereich der Editoren öffnet die Hilfe dazu, und viele Felder haben einen Hinweis darunter.
- Die Texte sagen überall *Endprofil* statt *Kopfstück*; die Hilfe erklärt, wie das Endprofil mit dem Brett am Modulende zusammenhängt.
- Die Informationsseite sagt, was diese Vorabversion jetzt kann und was noch nicht fertig ist.

## Version 0.8.0
Veröffentlicht am 2026-11-17
- Moduleditor: Teile ein Modul in Segmente. Wähle *Segmentgrenze* und klicke dort, wo das Modul geteilt ist; dort wird eine gerade Segmentgrenze quer zum Gleis hinzugefügt. Die Segmente müssen nicht gleich lang sein, und ihre Länge entlang des Gleises wird angezeigt.
- Wähle eine Segmentgrenze aus, um ihren genauen Abstand vom Anfang entlang des Gleises oder die genaue Lage jedes ihrer Punkte einzugeben. Füge Punkte hinzu, damit die Segmentgrenze abknickt, und ziehe Segmentgrenzen und Punkte in der Zeichnung; die Enden bleiben am Modulrand.
- Segmente passen immer zueinander; Endprofile werden nur dort verglichen, wo Module in einer Anlagenzeichnung aufeinandertreffen.
- Die Kennzeichnung des Moduls wird neben der Zeichnung geändert und kann rückgängig gemacht werden.

## Version 0.7.2
Veröffentlicht am 2026-11-17
- *Einstellungen* erklärt, wie dein Browser deine Einstellungen und Entwürfe behält, z. B. als Ausnahme in den Datenschutzeinstellungen von Firefox, mit der Adresse dieser Website zum Kopieren.
- Exportiere deine Einstellungen und deine Sprache in eine Datei und importiere sie wieder, wenn der Browser sie vergessen hat, oder in einem anderen Browser.
- Die Informationsseite erklärt, wo deine Einstellungen und Entwürfe gespeichert werden.

## Version 0.7.1
Veröffentlicht am 2026-11-17
- Die App bittet den Browser gleich beim Start, deine Einstellungen und Entwürfe zu behalten. *Einstellungen* zeigt, ob der Browser sie behält, und kann ihn erneut bitten.

## Version 0.7.0
Veröffentlicht am 2026-11-17
- Raumzeichnungseditor: *Neue Raumzeichnung…* auf der Startseite beginnt mit einem Rechteck. Zeichne andere Wände, ziehe Ecken und Wände oder gib die Ecken, Wandlängen und Bögen im Bereich *Wände* ein. Die Maße sind in Metern; du kannst auch z. B. 450 mm eingeben.
- Füge runde und eckige Säulen, Einbauten, Türen, Notausgänge und Sperrflächen hinzu. Wähle etwas aus, um seine Größe mit den Griffen zu ändern, und ziehe darin, um es zu verschieben. Ein Fangraster, 0,1 m, wenn du kein anderes wählst, macht Rechtecke leicht.
- Türen bleiben in ihrer Wand. Eine ausgewählte Tür zeigt ihre Abstände von den Ecken bis zur Öffnung, die du auch eingeben kannst.
- Markiere die Türen, durch die Module hinein- und hinausgetragen werden können; sie bekommen einen blauen Doppelpfeil. Notausgänge sind grün, mit einem Notausgangszeichen, das zum Ausgang zeigt. Beschriftungen sind immer oben lesbar.
- Die Raumzeichnung zeigt ihre Bodenfläche und ihre nutzbare Bodenfläche: ohne Säulen, Einbauten, die Flächen, die vor Türen frei bleiben müssen, und Sperrflächen.
- *Drucken* druckt die Raumzeichnung auf einer Seite im Querformat, mit ihrer Größe und den Bodenflächen in der Mitte.
- Zahlen werden so angezeigt und eingegeben, wie deine Sprache sie schreibt, z. B. 12,5 auf Deutsch und 12.5 auf Englisch.
- Eine Schaltfläche in der oberen rechten Ecke jeder Zeichnung zeigt wieder die ganze Zeichnung, auch bei Modulzeichnungen.

## Version 0.6.0
Veröffentlicht am 2026-11-16
- Neues Modul: Ende B kann ein anderes Endprofil als Ende A haben, auch von einer anderen Norm im selben Maßstab, zum Beispiel FREMO an einem Ende und MMM am anderen. Markiere das Modul als Endewender, wenn ein asymmetrisches Endprofil die Seite wechselt. Ein asymmetrisches Endprofil wie FREMO-H0-B96 wird jetzt an Ende B gespiegelt, sodass die hohe Seite auf derselben Seite des Gleises bleibt und zwei solche Module ohne Abweichungen passen.
- Modulzeichnungen zeigen die Art des Endprofils wie DWG- und SKP-Zeichnungen: Die Form des Endprofils wird an jedem Ende ins Modul geklappt, dunkel, wo das Profil über Schienenoberkante liegt, und hell, wo es darunter liegt. Der Name des Endprofils steht entlang jedes Endes im Modul.
- Endprofile haben einen Kurznamen, zum Beispiel *B96*, der in Modulzeichnungen angezeigt wird. Ohne Kurznamen wird die Bezeichnung angezeigt.
- Modulzeichnungen füllen das Fenster, mit den Dateiaktionen daneben, und lassen sich drucken: *Drucken* druckt die Zeichnung allein mit dem Namen des Moduls, eingepasst in eine Seite im Querformat.
- Ein Modul wird durch das FREMO-Kürzel des Besitzers und eine FREMO-Nummer bezeichnet, zum Beispiel *SFjä 012*, durch einen Namen oder durch beides. Eine FREMO-Nummer braucht das Kürzel; ohne Nummer braucht das Modul einen Namen. Du kannst auch den vollständigen Namen des Besitzers angeben; das kann jemand anderes sein als du. Du gibst sie unter *Neues Modul* ein und änderst sie im Bereich *Eigenschaften* neben der Modulzeichnung. Die App zeigt die FREMO-Bezeichnung zusammen mit dem Namen.
- Die FREMO-Bezeichnung des Moduls, zum Beispiel *SFjä 7900*, oder sonst sein Name steht auf dem Modul, mit dem Namen des Besitzers in kleinerer Schrift darunter. Der Text verläuft entlang des Gleises, mittig zwischen den Enden, oberhalb des Gleises, so wie du ihn liest.

## Version 0.5.0
Veröffentlicht am 2026-11-15
- Zeichnungen werden als normale JSON-Dateien gespeichert, benannt nach ihrer Art, zum Beispiel *Station Nord.module.json* oder *FREMO-H0-B96.endprofile.json*. Sie lassen sich in jedem JSON-Editor öffnen. Dateien mit den früheren Endungen (.tdmodule, .tdendprofile usw.) lassen sich weiterhin öffnen.
- Öffnen und Importieren nehmen jede JSON-Datei an; die App liest die Art aus dem Inhalt. Andere JSON-Dateien in einem Ordner oder ZIP-Archiv werden übersprungen.
- Einstellung für den Maßstab: Wähle den Maßstab, in dem du arbeitest, dann werden nur Normen und Endprofile in diesem Maßstab angeboten, zusammen mit deinem Land.

## Version 0.4.0
Veröffentlicht am 2026-11-15
- <registry>Seite Einstellungen, unter Einstellungen im oberen Menü: dein Benutzername, das Land, in dem du arbeitest, und dein API-Schlüssel für das Modulregister. Die Einstellungen bleiben in deinem Browser, auch nach Updates, und werden nie in Dateien gespeichert.</registry>
- Änderungsprotokoll: Wenn du eine Zeichnung speicherst, werden dein Benutzername und das Datum darin festgehalten, ein Eintrag pro Person mit dem letzten Datum. Das Protokoll wird im Eigenschaftenbereich angezeigt. Ohne Benutzernamen wird nichts festgehalten, und die Problemanzeige zeigt eine Warnung.
- Normen, die nur in einigen Ländern gelten, wie MMM in Schweden, werden nur angeboten, wenn du eines dieser Länder in den Einstellungen wählst; ebenso ihre Zusätze und Endprofile. Zeichnungen, die sie verwenden, öffnen sich wie gewohnt. Deine eigenen Normen können ihre Länder angeben.
- Die Startseite zeigt die Versionsnummer nicht mehr; sie steht im oberen Menü.

## Version 0.3.0
Veröffentlicht am 2026-11-15
- Die Informationsseite ist jetzt die erste Seite, mit den Abschnitten Allgemein und Unterstützte Browser. Die Startseite mit Entwürfen und zuletzt verwendeten Dateien findest du unter Start im oberen Menü.
- Versionshinweise in der App: Klicke auf das Megafon neben der Versionsnummer. Sie werden in deiner Sprache angezeigt.
- Problemanzeige im oberen Menü: ein grüner Haken oder ein rotes Zeichen mit der Anzahl der Probleme in deinen eigenen Katalogeinträgen (Normen, Zusätze und Passungsausnahmen). Klicke auf ein Problem, um den Eintrag zu öffnen und zu korrigieren.
- Wähle die Sprache mit Flaggen im oberen Menü.
- Die App hat in jeder Sprache einen Namen: Modulzeichner, Module Draw, Modulritaren und Modultegneren.
- Die deutschen Texte sprechen dich mit „du“ an.
- Die Symbole funktionieren auch offline.

## Version 0.2.0
Veröffentlicht am 2026-11-15
- Erste öffentliche Vorabversion zum Ausprobieren. Die App heißt jetzt **Modulzeichner** (englisch Module Draw).
- Eine Informationsseite beim Start der App, die auch über „Modulzeichner“ im oberen Menü geöffnet wird.
- Editor für Endprofile: Zeichne die Oberkante des Endprofils nach einer bemaßten Zeichnung mit Linien, Bögen und Rundungen (mit der Seite, auf der der Mittelpunkt der Rundung liegt), setze Gleise und Schraubenlöcher, mit automatischen Maßen ab SOK oder ab der unteren linken Ecke des Endprofils.
- Ein Endprofil auf einer A4-Seite im Querformat drucken, mit Maßen in Papiergröße und dem Titel „Norm Maßstab Bezeichnung“.
- Module aus Vorlagen erstellen, mit einer Wartemeldung, während das Modul gezeichnet wird, und Endprofile, Module und Raumzeichnungen ansehen.
- Katalog der Normen und Endprofile mit eigenen Normen, Zusätzen und Passungsausnahmen; Endprofile aus Dateien importieren.
- Weiterarbeiten: die Schaltflächen Speichern, Bearbeiten und Entwurf verwerfen für jeden Entwurf. Entwürfe werden automatisch im Browser gespeichert; speichere deine Zeichnungen in Dateien, um sie zu behalten und weiterzugeben.
- Funktioniert offline und kann als App installiert werden; Texte auf Englisch, Schwedisch, Deutsch, Dänisch und Norwegisch.

## Version 0.1.0
Veröffentlicht am 2026-11-13
- Erste Bereitstellung des App-Grundgerüsts: installierbar und offline nutzbar.
