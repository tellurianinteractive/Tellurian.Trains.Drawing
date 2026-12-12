# Einstellungen

Deine Einstellungen werden in diesem Browser gespeichert, nie in Zeichnungsdateien.

- **Benutzername** wird im Änderungsverlauf der Zeichnungen eingetragen, die du speicherst.
- **Land** und **Maßstab** bestimmen, welche Normen und Endprofile angeboten werden.
- **API-Schlüssel für das Modulregister** wird gebraucht, um aus dem Modulregister zu holen und Zeichnungen dorthin hochzuladen. Ohne ihn werden die Schaltflächen dafür nicht gezeigt. Das Modulregister ist freiwillig: Alles andere funktioniert ohne Schlüssel.

## So bekommst du einen API-Schlüssel

Der API-Schlüssel kommt aus dem [Modulregister](https://moduleregistry.azurewebsites.net):

1. Du brauchst ein Konto im Modulregister. Wenn du keins hast, frag einen Länderadministrator des Registers in deinem Land.
2. Ein Länderadministrator muss deinem Konto API-Zugriff geben (*Ist der API-Zugriff erlaubt?* bei deiner Person im Register).
3. Melde dich im Modulregister an und öffne deine *Benutzereinstellungen*. Dein *API-Schlüssel* wird dort angezeigt, sobald du API-Zugriff hast.
4. Kopiere den Schlüssel, füge ihn hier unter **API-Schlüssel für das Modulregister** ein und speichere.

Der Schlüssel ist persönlich: Was du hochlädst, geschieht in deinem Namen, und das Register entscheidet, was du darfst. <registry>Zum Hochladen eines Endprofils brauchst du das Recht, Endprofile zu verwalten, und zum Hochladen einer Raumzeichnung das Recht, den Raum zu bearbeiten.</registry>

## Ist der Schlüssel gültig?

Wenn du die Einstellungen speicherst, wird der Schlüssel mit dem Modulregister geprüft, und die Seite zeigt das Ergebnis. Nichts, was das Modulregister verwendet, wird gezeigt, bis sich der Schlüssel als gültig erwiesen hat. Ist das Register nicht erreichbar, wird der Schlüssel beim nächsten Start der App geprüft, oder wenn du **Schlüssel prüfen** drückst.

Das Modulregister sperrt, wer es weiter mit falschen Schlüsseln versucht: Zwei Versuche sperren dich für eine Woche. Ein nicht akzeptierter Schlüssel wird deshalb erst wieder versucht, wenn du es verlangst.

## Einstellungsdatei

Exportiere deine Einstellungen in eine Datei und importiere sie wieder, wenn der Browser sie vergessen hat, oder in einem anderen Browser. Ob der Browser deine Daten behält, zeigt die Willkommensseite.
