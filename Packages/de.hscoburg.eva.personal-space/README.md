# EVA Personal Space 0.1.0

Der Controller misst den horizontalen Abstand zum Nutzer und verschiebt den EVA-Root auf der XZ-Ebene. Die Standardwerte entsprechen dem Entwurf für das Projekt.

## Verhaltensprofile in der EVA-Szene

In `Assets/_Project/Scenes/Main.unity` sind die Komponenten am Objekt **EVA_Avatar** eingerichtet. Im Play-Modus unter **02 BEHAVIOUR** einen Stil wählen und **Start conversation** oder **Continue conversation** drücken. Diese Auswahl legt auch die Personal-Space-Werte fest. Die Abstandsregelung pausiert, solange das Menü geöffnet ist.

| Verhalten | Harte Untergrenze | Weiche Untergrenze | Zielabstand | Weiche Obergrenze | Harte Obergrenze | Reaktionszeit | Annäherung / Rückzug |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Neutral | 0,80 m | 1,20 m | 1,60 m | 2,00 m | 3,50 m | 0,40 s | 0,70 / 0,85 m/s |
| Friendly | 0,65 m | 0,95 m | 1,30 m | 1,75 m | 3,25 m | 0,55 s | 0,80 / 0,70 m/s |
| Expressive | 0,95 m | 1,40 m | 1,85 m | 2,25 m | 3,75 m | 0,20 s | 0,90 / 1,05 m/s |

Die Reaktionszeit gilt an den weichen Schwellen. Jenseits der harten Schwellen reagiert EVA sofort: Sie weicht bei zu kleinem Abstand zurück und nähert sich bei zu großem Abstand an. Die Werte für Friendly und Expressive sind Startwerte für den Vergleich.

Zum Einstellen außerhalb des Play-Modus **EVA_Avatar** in der Hierarchy wählen. **Personal Space Integration** zeigt die drei Profile Neutral, Friendly und Expressive. Halte den Mauszeiger über eine Feldbezeichnung, um ihre Bedeutung zu sehen. Bei installierter Integration zeigt der **Personal Space Controller** nur die gemeinsamen Einstellungen für Nutzerposition und Hindernis-Layer. Die Neutral-Werte werden weiterhin dort gespeichert und sind im eigenständigen Controller direkt editierbar. Szene speichern, um Einstellungen zu behalten. Wenn **User Position** leer ist, nutzt der Controller die Main Camera.

## Im Desktop-Modus ausprobieren

- Bei ungefähr 1 m stehen bleiben. Friendly sollte stehen bleiben, Neutral nach etwa 0,4 s zurückweichen und Expressive schon nach etwa 0,2 s weiter zurückweichen.
- Das Einstellungsmenü mit **M** wieder öffnen, einen anderen Stil wählen und das Gespräch fortsetzen. Der Test soll mit den Werten des neu gewählten Stils reagieren.
- Für einen Kollisionscheck einen Würfel mit Box Collider in den unmittelbaren Bewegungsweg stellen. `Obstacle Layers` bestimmt, welche Collider berücksichtigt werden.

## Paket separat verwenden

`Packages/de.hscoburg.eva.personal-space` ist ein eigenständiges Unity-Paket. Der Ordner unter `Assets/EvaPersonalSpaceIntegration` enthält den Adapter für dieses EVA-Projekt. Zum isolierten Testen das Paket in das Verzeichnis `Packages` eines Unity-Projekts kopieren, den **Personal Space Controller** an ein Objekt hängen und ein zweites Objekt als **User Position** zuweisen.

Zum Abschalten in der EVA-Szene die **Personal Space Integration** deaktivieren. Zur vollständigen Deinstallation im Edit-Modus zuerst beide Komponenten vom Avatar entfernen und die Szene speichern. Danach den Adapterordner und das Paket aus dem Projekt entfernen. Bei einer Installation als Git-Abhängigkeit lässt sich das Paket im Package Manager entfernen.
