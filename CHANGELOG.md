# Changelog

Alle relevanten Aenderungen an diesem Projekt werden in dieser Datei dokumentiert.

Das Format orientiert sich an Keep a Changelog, Versionierung nach Semantic Versioning.

## [1.0.4]

### Changed
- Konfiguration wird nicht mehr pro Benutzer in AppData gespeichert, sondern gemeinsam unter ProgramData\LicLink.
- Admin-Passwort wird jetzt ausschliesslich im gemeinsamen Speicherbereich unter ProgramData\LicLink abgelegt und mit DPAPI LocalMachine geschuetzt.
- Bestehende benutzerspezifische Alt-Daten (Config/Passwort) werden beim Start nach ProgramData migriert, sofern dort noch keine gemeinsame Datei existiert.
- Hauptseite: beschreibender Text unter dem Titel "Aktionen" entfernt.

### Added
- Installer legt den gemeinsamen Ordner unter ProgramData\LicLink explizit an.
- Installer setzt Schreibrechte (Modify) fuer Authenticated Users auf ProgramData\LicLink, damit alle Benutzer Einstellungen und Passwort lesen/schreiben koennen.

## [1.0.3]

### Added
- Konfigurationsseite: neuer Log-Bereich auf der Hauptseite mit Anzeige der letzten Eintraege und scrollbar-fähiger Vorschau.
- Konfigurationsseite: Button zum Öffnen der Log-Datei im Standard-Texteditor.
- Konfigurationsseite: einstellbare Anzahl der angezeigten Log-Eintraege (Standard: 10).
- Konfigurationsseite: Update-Prüfung gegen GitHub-Releases mit sichtbarem Download-Button bei neuerer Version.

### Changed
- Hauptfenster wurde in der Höhe erweitert, damit der erweiterte Log-Bereich ausreichend Platz hat.
- Reihenfolge der Bereiche in der rechten Spalte der Konfigurationsseite angepasst: Admin, Update, Backup und Restore, Lizenz.

### Fixed
- Persistenz der neuen Log-Einstellungswerte sichergestellt.

## [1.0.2]

### Added
- Konfigurationsseite (Admin-Bereich): Anzeige der aktuell zugewiesenen vID ergaenzt.
- Wenn keine aktive Zuordnung vorhanden ist, wird explizit "Keine vID zugewiesen" angezeigt.

### Changed
- Dialog-Bedienung per Tastatur verbessert: Bestaetigen-Aktionen koennen jetzt mit Enter ausgeloest werden.
- Abbrechen-Aktionen in den Dialogen koennen jetzt mit Esc ausgeloest werden.
- Betrifft folgende Fenster: Admin-Zugang, Lizenz setzen, UNC-Anmeldung, Fehl-Lizenzierung entfernen.

### Fixed
- Lizenzaktivierung fuer eine vID verarbeitet mehrere Activation IDs jetzt einzeln, damit Teilerfolge sauber erkannt werden.
- Logging der Lizenzaktivierung zeigt jetzt den Fortschritt pro Lizenz sowie eine Abschluss-Zusammenfassung im Format "X von Y Lizenzen lizenziert".

## [1.0.1]

### Fixed
- BACnet: Netzwerkkarten-Aufloesung war zu strikt (nur exakter Namensvergleich). Adapter wird jetzt
  ueber vier Fallback-Stufen gesucht: exakter Name, exakte Description, Name enthaelt Suchbegriff,
  Description enthaelt Suchbegriff.
- BACnet: Konfigurierter Adaptername wird vor dem Vergleich normalisiert (Trim, umschliessende
  Anfuehrungszeichen werden entfernt), damit Eintraege wie `"WLAN"` in der JSON-Config korrekt
  aufgeloest werden.
- BACnet: Adapter-GUID wurde mit doppelten geschweiften Klammern `{{GUID}}` an Wccoactrl uebergeben.
  Die GUID wird jetzt immer ohne geschweifte Klammern weitergegeben (z. B. `12AB-...`).

### Added
- BACnet: Detaillierter Diagnose-Logeintrag vor dem Wccoactrl-Aufruf. Zeigt konfigurierten Namen,
  normalisierten Namen, tatsaechlich gematchten Adapter (Name + Description + GUID + Typ + Status + IPv4).
- NetworkService: Hilfsmethode `GetAdapterDiagnostics` liefert alle Adapter-Infos als formatierten String.
- NetworkService: Interne Methode `NormalizeAdapterGuid` stellt sicher, dass Adapter-GUIDs immer in
  einheitlichem Format ohne geschweifte Klammern vorliegen.
- NetworkService: Interne Methode `TryGetIpv4AddressFromAdapter` fuer konsistente IPv4-Aufloesung aus
  einem `NetworkInterface`-Objekt (vermeidet Code-Duplikation).

## [1.0.0]

### Added
- Dashboard-Statussymbole fuer Lizenzstatus mit drei Zustaenden:
  - Gruener Haken bei gueltiger Lizenz fuer aktuelle vID
  - Gelber Haken bei vorhandener Lizenz fuer andere vID
  - Ausrufezeichen bei fehlender Lizenz
- Dashboard-Statussymbol fuer Projektservice:
  - Gruener Haken bei aktivem Projektservice
  - Ausrufezeichen bei inaktivem Projektservice
- Backup- und Restore-Funktionen in der Konfigurationsseite:
  - Export der Einstellungen als JSON-Datei
  - Import von Einstellungen aus JSON-Datei

### Changed
- Systray-Icon verwendet jetzt das Projekt-Icon statt des Standard-Windows-Icons.
- EXE-Anwendungsicon ist auf das Projekt-Icon gesetzt.
- NSIS-Installer/Uninstaller-Konfiguration erweitert, damit das Projekt-Icon konsistent fuer Setup-UI und Uninstall.exe verwendet wird.
- README erweitert und aktualisiert (Funktionsbeschreibung, Statussymbole, Konfiguration, Screenshot-Platzhalter).

### Fixed
- Symbolanzeige im Lizenzstatus von farbwechselnder Einzelanzeige auf klare zustandsabhaengige Ein-/Ausblendelogik umgestellt.

### Initial Release
- Erste produktive C#/.NET 8/WPF-Migration der bisherigen AutoIt-Anwendung.
- Grundlegende Dashboard-, Lizenz-, BACnet-, Simulation- und UNC-Funktionen.
- Admin-geschuetzte Konfigurationsseite mit Auto-Speichern nach AppData.
