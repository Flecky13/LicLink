# LicLink

LicLink ist die modernisierte Windows-Desktop-Anwendung zur Lizenzierung und Service-Unterstuetzung in einer MLZ-Umgebung.

Die Anwendung basiert auf C#, .NET 8 und WPF mit einer strukturierten, wartbaren GUI.

## Hauptfunktionen

1. Systemstatus im Dashboard
- Anzeige von Adapter, Verbindungsstatus, IPv4 und Verbindungs-ID
- Lizenzstatus mit Symbolanzeige:
	- Gruener Haken: Lizenz passt zur aktuellen vID
	- Gelber Haken: Lizenz vorhanden, aber fuer andere vID
	- Ausrufezeichen: Keine Lizenz vorhanden
- Projektservice-Status mit Symbolanzeige:
	- Gruener Haken: Projektservice aktiv
	- Ausrufezeichen: Projektservice nicht aktiv

2. Lizenzverwaltung
- Lizenz aktivieren
- Lizenz deaktivieren
- Fehl-Lizenzierung entfernen
- Lizenzdatei importieren (CSV)
- Max License Number wird beim CSV-Import automatisch aktualisiert

3. BACnet-Funktionen
- BACnet-Einstellungen anwenden
- BACnet auf Default setzen
- Projektservice-Pruefung vor kritischen Aktionen

4. Simulation und Netzwerk
- Simulation starten
- Netzlaufwerk verbinden und trennen

5. Konfigurationsbereich
- Bearbeitung aller relevanten Sektionen aus appsettings.json
- Automatisches Speichern von Aenderungen in AppData
- Admin-geschuetzter Zugriff inkl. Passwortaenderung
- Backup und Restore der Einstellungen

6. Tray-Integration
- Minimieren in den Systray
- Wiederherstellen per Doppelklick
- Eigenes App-Icon fuer Anwendung, Tray und Installer

## Konfiguration

Die aktive Konfiguration wird gemeinsam fuer alle Benutzer in ProgramData gespeichert.

Typischer Speicherort:
- %ProgramData%/LicLink/appsettings.json

Beim Start wird zuerst die gemeinsame Konfiguration geladen. Falls nicht vorhanden, wird die lokale appsettings.json aus dem Anwendungsverzeichnis verwendet.

Wichtig:
- Damit alle Benutzer lesen und schreiben koennen, muessen die Ordnerrechte bei der Installation gesetzt werden.

## Screenshot Hauptfenster

![Hauptfenster Platzhalter](Bilder/App_Screenshot.png)


## Projektziel

Ziel von LicLink ist eine robuste und benutzerfreundliche Oberflaeche fuer die taeglichen Lizenz- und Serviceprozesse mit klaren Statusanzeigen, nachvollziehbaren Aktionen und einfacher Wartung.
