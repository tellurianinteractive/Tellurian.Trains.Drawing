# Modul aus DXF importieren

Ein in einem CAD-Programm gezeichnetes Modul kann zu einer Modulzeichnung gemacht werden: Wähle die **Norm** des Moduls und dann **DXF-Datei wählen**. Die Zeichnung wird nur aus ihren Linien gelesen, daher kommt es darauf an, wie sie gezeichnet ist. Prüfe das Ergebnis, gib den Kopfstücken ihre Endprofile und drücke **Erstellen**; das Modul öffnet sich dann im Editor wie jedes andere.

## SketchUp-Dateien ohne Export: skp2module

Auf einem Windows-PC mit installiertem SketchUp macht **skp2module** Modulzeichnungen direkt aus SketchUp-Dateien, einen ganzen Ordner auf einmal, ohne Export nach DXF. Lade es mit dem Link auf dieser Seite herunter; sonst muss nichts installiert werden.

1. Entpacke `skp2module.exe` aus der heruntergeladenen Datei.
2. Ziehe eine SketchUp-Datei oder einen Ordner mit solchen auf `skp2module.exe`, oder führe in einem Eingabeaufforderungsfenster `skp2module "C:\Meine Module"` aus. Jede SketchUp-Datei im Ordner und seinen Unterordnern wird zu einer Modulzeichnung (`.module.json`) daneben, und `skp2module-report.txt` sagt, was in jeder gefunden wurde. In einem Eingabeaufforderungsfenster kannst du `--catalogue` und eine Katalogdatei angeben, gespeichert mit *Deinen Katalog exportieren…* unter *Katalog*, damit die Kopfstücke auch ihre Endprofile bekommen. `skp2module --help` zeigt die anderen Optionen.
3. Öffne die Zeichnungen hier mit *Öffnen…*, prüfe sie und gib die fehlenden Endprofile an.

Die Dateien werden wie unten beschrieben gelesen. Nur sichtbare Linien werden gelesen, also blende aus, was nicht zum Modul gehört, wie in Schritt 4 unten; Kamera, Flächenstil und Exporteinstellungen spielen keine Rolle.

## Bevor du aus SketchUp exportierst

Diese Schritte geben das beste Ergebnis:

1. **Ein Modul pro Datei.** Blende die anderen Module vor dem Export aus. Wo zwei Module zusammen gezeichnet sind, lässt sich ihr Übergang nicht von einer Segmentgrenze unterscheiden.
2. **Draufsicht und Parallelprojektion**: *Kamera → Standardansichten → Oben* und *Kamera → Parallelprojektion* (englisch *Camera → Standard Views → Top* und *Camera → Parallel Projection*).
3. **Drahtgitter**: *Ansicht → Flächenstil → Drahtgitter* (*View → Face Style → Wireframe*). Werden Flächen angezeigt, fehlen Linien dahinter, etwa Gleise hinter Text, im Export.
4. **Blende aus, was nicht zum Modul gehört**: Text, Maße, Beine, Gebäude, Schienen und Landschaft, z. B. indem du sie auf ein Tag legst, das du ausschaltest. Text über den Gleisen wird behandelt, ist aber der unsicherste Teil.
5. **Exportiere** mit *Datei → Exportieren → 2D-Grafik* (*File → Export → 2D Graphic*), Dateityp *DXF*, und in den Optionen *Volle Größe (1:1)* (*Full scale*) und Millimeter.

## Wie die Zeichnung gelesen wird

- **Gleise** werden als eine Linie pro Gleis gezeichnet, ihre Mittellinien. Weichen sind Linien, die sich in einem Punkt treffen; sie werden als gerade Linien importiert, wie sie gezeichnet sind, und du kannst sie danach als Weichen zeichnen.
- Ein Gleis, das den **Rand** des Moduls erreicht, endet an einem Kopfstück; eines, das 3 mm oder weniger vor dem Rand endet, gilt als den Rand erreichend. Ein Gleis, das weiter innen endet, bekommt einen **Prellbock**.
- **Segmentgrenzen** sind gerade Linien quer über das Modul von Rand zu Rand, die die Gleise kreuzen.
- Eine **Bedienfläche** ist eine geschlossene Fläche neben dem Modul, die eine Kante mit ihm teilt, ohne Gleise. Eine Linie quer darüber teilt sie in zwei.
- Alles außerhalb des Moduls und seiner Bedienflächen, etwa Maße, wird weggelassen, ebenso geschlossene Formen wie Buchstaben. Ein Kreis mit einem Gleis hindurch wird gemeldet: Es kann eine Drehscheibe sein, die du von Hand zeichnest.
- Das Modul liegt, wie es gezeichnet ist, mit seinem Ursprung am linken Kopfstück. Drehe es im Editor, wenn die Bedienseite in die andere Richtung zeigen soll.

## Endprofile

Jede gerade Strecke des Umrisses, an der Gleise den Rand erreichen, wird ein **Kopfstück**, in der Zeichnung nummeriert. Auch die Gleise ohne Endprofil sind nummeriert, dort wo sie das Kopfstück erreichen, und die Gleise des in der Liste gewählten Endprofils sind ausgefüllt. Unter **Endprofile** gibst du jedem Kopfstück seine Endprofile:

- Angeboten werden nur Endprofile im Maßstab der Norm, deren Gleise auf die bis zum Kopfstück gezeichneten Gleise treffen, dort platziert, wo sie passen. Die mit den meisten Gleisen kommen zuerst, dann die, die auf das Kopfstück passen. *Gespiegelt* bedeutet, dass das Endprofil nur andersherum passt; *breiter als das Kopfstück*, dass es über das Kopfstück hinausreicht.
- Ein Kopfstück kann mehrere Endprofile haben. **Endprofil hinzufügen** fügt das gewählte hinzu; für die übrigen Gleise wird ein weiteres angeboten.
- Ein Gleis kann ohne Endprofil bleiben, z. B. eines, das in ein Modul weiterführt, das immer daneben steht.

Endprofile können auch später im Bereich *Enden* des Editors gegeben oder geändert werden.
