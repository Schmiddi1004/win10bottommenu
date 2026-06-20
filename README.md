# Win10BottomMenu

Win10BottomMenu ist eine eigenständige Windows-11-Tray-Anwendung für kompakte Audio-,
Netzwerk- und Systemaktionen. Ein Linksklick auf das eigene Tray-Symbol öffnet ein
dunkles Popup am unteren rechten Rand des Monitors, auf dem sich der Mauszeiger befindet.

## Funktionen

- Master-Lautstärke lesen und ändern sowie Mute/Unmute
- Aktuelles Standard-Wiedergabegerät anzeigen
- Aktive Wiedergabegeräte auflisten und Standardgerät wechseln
- Aktive Netzwerkverbindung, Status und lokale IPv4-Adresse anzeigen
- Aktive Mediensitzung von Spotify, Browsern und anderen Windows-kompatiblen Playern anzeigen
- Titel und Künstler sowie Play/Pause, vorheriger und nächster Titel
- Sound-, Netzwerk-, Bluetooth-, Anzeige- und Taskleisten-Einstellungen öffnen
- Geräte-Manager öffnen
- Popup bei Fokusverlust oder mit Escape schließen
- Systemaktionen in einem kompakten Drei-Punkt-Menü
- Schutz vor Mehrfachstarts
- Lokales, größenbegrenztes Fehlerprotokoll

## Voraussetzungen und Build

- Windows 11 (Windows 10 funktioniert weitgehend, ist aber nicht das Designziel)
- .NET 9 SDK

```powershell
dotnet restore
dotnet build -c Release
dotnet run
```

Die ausführbare Datei liegt anschließend unter
`bin\Release\net9.0-windows10.0.19041.0\Win10BottomMenu.exe`.

## Architektur

Die UI kennt keine COM- oder P/Invoke-Details. `AudioService`, `NetworkService` und
`WindowsSettingsService` werden im Bootstrapper per Constructor Injection an die UI
übergeben. Es wird absichtlich kein DI-Container und damit kein zusätzliches NuGet-Paket
benötigt.

Die Anwendung aktiviert die empfohlenen .NET-Analyzer, behandelt Compilerwarnungen als
Fehler und verwendet Per-Monitor-V2-DPI-Skalierung. Laufzeitfehler werden unter
`%LOCALAPPDATA%\Win10BottomMenu\Logs\application.log` protokolliert; die vorherige
Logdatei wird bei 1 MiB rotiert.

## Verwendete Windows-Schnittstellen

- Windows Core Audio COM: `IMMDeviceEnumerator`, `IMMDeviceCollection`, `IMMDevice`,
  `IPropertyStore`, `IAudioEndpointVolume`
- `IPolicyConfig::SetDefaultEndpoint` zum Wechsel des Standard-Audiogeräts
- Desktop Window Manager: `DwmSetWindowAttribute` für abgerundete Popup-Ecken
- Windows Settings URI-Schemes (`ms-settings:*`)
- `devmgmt.msc` über Shell-Ausführung
- .NET `System.Net.NetworkInformation` für Netzwerkstatus und IP-Adresse
- Windows Global System Media Transport Controls für Player-Metadaten und Mediensteuerung

## Bekannte Einschränkungen

- Windows stellt keine öffentliche, dokumentierte API zum Wechsel des Standard-
  Audiogeräts bereit. Die verwendete `IPolicyConfig`-COM-Schnittstelle ist deshalb
  versionsabhängig. Ein Fehlschlag wird abgefangen und angezeigt; Lautstärke und Mute
  verwenden weiterhin die dokumentierte Core-Audio-API.
- Die WLAN-SSID wird in dieser Basisversion nicht ermittelt. Netzwerkname, Status und
  IPv4-Adresse sind unabhängig davon verfügbar.
- Das Popup richtet sich am Monitor des Mauszeigers aus. Windows veröffentlicht die
  genaue Position eines fremd verwalteten Tray-Icons nicht zuverlässig.
- Die App enthält noch keine Autostart-Option.

## Keine Shell-Modifikation

Die Anwendung besitzt ausschließlich ein eigenes `NotifyIcon` und ein normales
borderless WinForms-Fenster. Sie verändert weder Registry noch Taskleiste, patcht keine
Explorer-Komponenten, installiert keine Hooks und ersetzt `explorer.exe` nicht. Das hält
die Anwendung unabhängig von internen Shell-Implementierungsdetails und erleichtert
Updates sowie Wartung.
