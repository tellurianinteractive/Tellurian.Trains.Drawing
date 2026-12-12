# Endprofil aus DXF importieren

Ein Endprofil deines Katalogs kann nach der Zeichnung der Norm neu gezeichnet werden: Wähle das **Endprofil** und dann **DXF-Datei wählen**. Die Zeichnung gibt die Form des Kopfstücks, seine Gleise und seine Schraubenlöcher; das Endprofil behält Bezeichnung und Norm<registry> und den Verweis ins Modulregister</registry>. Vergleiche das Ergebnis mit dem Endprofil, wie es jetzt ist, und drücke dann **Im Editor öffnen**. Prüfe es dort und speichere es. <registry>Lade es ins Modulregister hoch, wenn es eines aus dem Register ist.</registry>

Eine Zeichnung im DWG-Format wird zuerst als DXF gespeichert, z. B. mit dem kostenlosen ODA File Converter.

## Wie die Zeichnung gelesen wird

- Das **Kopfstück** ist der größte geschlossene Umriss mit gerader Unterkante. Seine Linien und Bögen bleiben, wie sie gezeichnet sind. Eine Aussparung in der Unterkante, etwa ein Kabeldurchlass, wird weggelassen.
- **Schraubenlöcher** sind Kreise in der Platte bis 20 mm Durchmesser. Größere Kreise und andere Öffnungen, etwa Kabellöcher, werden weggelassen.
- **Gleise** ergeben sich aus über der Platte gezeichneten Schienen, wenn es welche gibt; sie geben SOK und Spurweite. Ohne sie ist jeder erhöhte, ebene Abschnitt der Oberkante, der mindestens eine Schwelle breit ist, ein Gleisbett, und SOK wird 4 mm darüber angenommen. Ein Gleisbett, das breit genug für mehrere Gleise ist, bekommt sie im üblichen Gleisabstand, 46 mm in H0.
- Maße und Text werden weggelassen.

Maßgebend ist die Zeichnung der Norm: Wo sie vom Endprofil in deinem Katalog abweicht, hat die Zeichnung recht.
