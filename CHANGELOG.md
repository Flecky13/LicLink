# Changelog

Alle relevanten Aenderungen an diesem Projekt werden in dieser Datei dokumentiert.

Das Format orientiert sich an Keep a Changelog, Versionierung nach Semantic Versioning.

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
