# Reproduktionsprobe: IP-Literal vor URI-Normalisierung prüfen

Die beiden Programme verarbeiten ausschließlich synthetische Zeichenketten.
Sie öffnen keine Sockets, lösen keine Namen auf und kontaktieren keinen Modellserver.

Voraussetzungen: .NET SDK 10.0.404 und Python 3.12.16 (die geprüften Versionen).
Aus diesem Verzeichnis:

```bash
dotnet run --project dotnet/Probe.csproj
python3 probe.py
```

Jeweils 11 geprüfte Fälle. Die strikte Beispielregel ist bewusst auf ein separates,
kanonisches IPv4-Feld beschränkt. IPv6 (auch IPv4-mapped) ist keine akzeptierte
IPv4-Eingabe und benötigt einen eigenen Vertrag. Die Regel ist keine Netz-,
Zugriffs- oder Modellfreigabe. Die Adresse `192.168.1.1` wird nur geparst.
