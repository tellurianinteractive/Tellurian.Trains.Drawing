# Enden

Der Bereich *Enden* zeigt die Enden des Moduls und ihre Endprofile.

- **Ende A**, **Ende B**: Wähle ein anderes Endprofil im Maßstab des Moduls, auch einer anderen Norm, z. B. FREMO an einem Ende und MMM am anderen. Das Modul wird mit dem neuen Endprofil neu gezeichnet; das Kopfstück behält seine Breite.
- **Wenden** dreht das Kopfstück mit der anderen Seite nach außen, sodass die hohe Seite eines asymmetrischen Endprofils auf der anderen Seite des Gleises liegt. Nur asymmetrische Endprofile lassen sich wenden.
- **Stromsystem**: Hake *Zweileiter*, *Dreileiter* oder beides an, je nachdem, wie dieses Ende verdrahtet ist. Es entscheidet nur, an welche Module das Ende angeschlossen werden kann; im Modul selbst sind es einfach Gleise. Ein für beides verdrahtetes Ende passt an ein Zweileiter- und an ein Dreileitermodul, aber eine Zweileiteranlage nimmt es nur, wenn sie solche Module zulässt. Ein neues Ende ist Zweileiter oder so, wie seine Norm es angibt; ein Ende in einer Datei, die gespeichert wurde, bevor es diese Einstellung gab, zeigt, was sein Endprofil angab.
- **Endewender**: angehakt, wenn das asymmetrische Endprofil an den beiden Enden auf verschiedenen Seiten des Gleises liegt. Es folgt, wenn du ein Ende wendest; Anhaken wendet Ende B.

## Kopfstücke ohne Endprofile

Ein Modul kann mit seinen Kopfstücken gezeichnet werden, bevor es Endprofile hat: Wähle auf der Seite *Neues Modul* *Noch keins: nur Kopfstücke* und gib die Breite der Kopfstücke ein. Ein Kopfstück, das noch kein Gleis erreicht, steht hier als **Kopfstück 1**, **Kopfstück 2**.

Für ein Modul, in dem die Strecke endet, wähle auf der Seite *Neues Modul* für Ende B *Keins: kein Kopfstück*. Das Modul bekommt nur an Ende A ein Kopfstück und am anderen Ende eine gerade Kante, und seine Gleise enden vor dieser Kante an Prellböcken.

Jedes Ende hat einen Buchstaben, A, B, C …, der innen im Modul daneben steht und hier zum Beispiel als **Ende C** aufgeführt ist. In einer Anlagenzeichnung wird ein Ende mit seinem Buchstaben benannt, sodass die Buchstaben in der Zeichnung die in den Listen sind. Ein Kopfstück bekommt seinen Buchstaben, sobald ein Gleis es erreicht, auch bevor es ein Endprofil hat.

- Klicke in der Zeichnung auf ein Kopfstück, um es auszuwählen, und wähle hier sein Endprofil. Wähle *Kein Endprofil*, um es wieder zu entfernen.
- **Ab oberer Kante** setzt das Endprofil auf Bruchteile eines Millimeters genau auf das Kopfstück: wie weit die obere Kante des Endprofils von der oberen Kante des Moduls entfernt ist. Die obere Kante ist an beiden Enden dieselbe Seite des Moduls, die Oberkante, wenn das Modul mit seinem ersten Ende links gezeichnet wird; du misst also an jedem Ende gleich. Das erste Endprofil eines Kopfstücks wird an die obere Kante gesetzt, auf 0, und ein anderes Endprofil, das an seiner Stelle gewählt wird, behält seinen Abstand.
- Ein Endprofil darf schmaler oder breiter als sein Kopfstück sein. Der Teil außerhalb des Kopfstücks wird nicht gezeichnet und nicht geprüft, wenn Module in einer Anlagenzeichnung verbunden werden. Ein Gleis außerhalb des Kopfstücks wird gemeldet.
- Ein Kopfstück ohne Endprofil steht unter den Problemen der Zeichnung, bis es eines bekommt. Ein Modul, das mit einem Katalog aus einer SketchUp-Datei umgewandelt wurde, hat schon die Endprofile, die zu seinen Kopfstücken passen; Kopfstücke, zu denen keines oder mehrere passen, bleiben dir hier überlassen.
- Auf einem Modul mit gezeichneten Gleisen, etwa einem aus einer SketchUp- oder DXF-Datei umgewandelten, wird ein Endprofil, das du wählst, hinzufügst oder änderst, dort platziert, wo alle seine Gleise auf Gleise treffen, die zum Kopfstück gezeichnet sind und die kein anderes Endprofil darauf trifft, auch umgedreht, wenn es so passt. Nur wenn es keine solche Stelle gibt, wird es wie oben beschrieben platziert. Gleise, die als *Künftige Erweiterung* markiert sind, werden nicht angepasst.
- **Internes Kopfstück**: Kreuze es für ein Kopfstück an, das an ein bestimmtes anderes Modul angeschlossen wird, etwa den nächsten Teil eines Bahnhofs aus mehreren Modulen, ohne Norm-Endprofil, oft mit Gleisen, die es schräg kreuzen. Es braucht kein Endprofil und steht nicht unter den Problemen. In einer Anlagenzeichnung wird der Stoß stattdessen daran geprüft, ob die Gleise fluchten: gleich viele Gleise, an denselben Stellen und in denselben Winkeln.

## Ein Kopfstück verschieben, verbreitern und löschen

Klicke auf ein Kopfstück in der Zeichnung, um es auszuwählen; seine Ecken bekommen Griffe.

- Ziehe das Kopfstück, um es entlang seiner Linie zu verschieben, oder nimm die Pfeiltasten. Ziehe eine seiner Ecken, um es auf dieser Seite breiter oder schmaler zu machen; die Ecken rasten an den Ecken des Umrisses ein. **Breite des Kopfstücks** macht es so breit, wie du eingibst; seine Mitte bleibt. Wo der Umriss neben dem Kopfstück gerade weitergeht, bleibt das Kopfstück an der Ecke stehen, an der diese Linie endet.
- Die Seiten, die an das Kopfstück stoßen, folgen seinen Ecken, und seine Enden bleiben, wo die Gleise es erreichen, sodass seine Endprofile ihren Platz an den Gleisen behalten.
- Nur ein Kopfstück zwischen geraden Seiten kann verschoben oder verbreitert werden; eines zwischen gebogenen Seiten bleibt, wo es ist.
- **Kopfstück löschen** oder die Entf-Taste entfernt das ausgewählte Kopfstück mit seinen Enden: Die Seite des Moduls geht gerade dort entlang, wo es war. Die Gleise bleiben, wie sie gezeichnet sind. Das letzte Kopfstück eines Moduls kann nicht gelöscht werden.

## Mehrere Endprofile auf einem Kopfstück

Ein Kopfstück kann mehrere Endprofile nebeneinander tragen, z. B. die Strecke und ein Nebengleis einer anderen Norm. **Endprofil hinzufügen** unter den Endprofilen eines Kopfstücks fügt ein weiteres hinzu, unterhalb des untersten, als Kopie des letzten, als eigenes Ende aufgeführt, z. B. *Ende C*. Wähle sein Endprofil und gib **Ab oberer Kante** ein: Mit einem 296 mm breiten Endprofil bei 0 lässt das nächste bei 300 4 mm dazwischen. Wähle *Kein Endprofil*, um eines wieder zu entfernen.

Die Gleise aller Endprofile auf einem Kopfstück laufen zum anderen Ende durch, der Reihe nach über das Modul gepaart. Ein Gleis ohne Gegenstück am anderen Ende wird nicht gezeichnet; zeichne es von Hand.

## Gleise zwischen den Endprofilen

Ein Modul wird mit seinen Gleisen gerade zwischen den Gleislagen der Endprofile durchgezeichnet. Die Gleise eines Bahnhofs laufen selten so, darum nimm bei **Durchgehende Gleise zeichnen** das Häkchen weg, um das Modul ohne sie zu zeichnen, und zeichne seine Gleise selbst. Jedes Gleis eines Endprofils bekommt dann ein kurzes gerades Gleis vom Kopfstück, **Gerades Gleis ab den Enden**, 20 mm, wenn du es nicht änderst, wie das am Kopfstück angelötete Stück; sein inneres Ende, mit einem Ring markiert, ist dort, wo die Gleise des Bahnhofs angeschlossen werden, und änderst du die Länge, verschiebt es sich mit den dort angeschlossenen Gleisen. Das bleibt so, wenn du Endprofile änderst oder hinzufügst, und du kannst es rückgängig machen. Auf der Seite *Neues Modul* zeichnet **Betriebsstelle (Bahnhof)** ein neues Modul von Anfang an so und macht es zu einem Bahnhof.

## Segmentgrenzen

Wird das Modul neu gezeichnet, behalten die Segmentgrenzen ihre Lage entlang des Gleises und ihren Abstand von der Mitte der Kopfstücke, und Name und übrige Eigenschaften des Moduls bleiben. Liegen die Gleise in der Mitte des Kopfstücks, ein- oder zweigleisig, bleiben die Knicke der Grenzen, wo sie sind. Hat ein Endprofil seine Gleise außerhalb der Mitte, verschieben sich die Knicke gegenüber den Gleisen, und du wirst vor der Änderung gefragt.

**Kurve spiegeln** im Bereich *Bearbeiten* lässt ein gebogenes Modul in die andere Richtung drehen; die Grenzen werden mitgespiegelt.

Nur Module, die aus einer Vorlage gezeichnet wurden, können ein anderes Endprofil oder eine andere Kurve bekommen; die Enden anderer Module lassen sich trotzdem wenden. Jede Änderung lässt sich rückgängig machen.
