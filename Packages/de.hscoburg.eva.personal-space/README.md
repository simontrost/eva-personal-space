# EVA Personal Space 0.1.0

Der Controller misst den horizontalen Abstand zum Nutzer und verschiebt den EVA-Root auf der XZ-Ebene. Die Standardwerte entsprechen dem Entwurf für das Projekt.

## Im EVA-Projekt einbauen

1. Den Play-Modus beenden. Die beiden Ordner aus dem ZIP, `Assets` und `Packages`, in den Ordner `eva-personal-space` kopieren. Beide enthalten ausschließlich neue Dateien. Vorhandene Projektordner zusammenführen.
2. In Unity `Assets/_Project/Scenes/Main.unity` öffnen. In der **Hierarchy** den Eintrag **EVA_Avatar** auswählen.
3. Im Inspector **Add Component → Personal Space Integration** auswählen. Unity fügt den **Personal Space Controller** automatisch hinzu. **User Position** kann leer bleiben. Eure Desktop-Steuerung und der VR-Modus nutzen beide die Main Camera.
4. Szene speichern, **Play** drücken und das Gespräch starten. Beim Start und bei geöffnetem EVA-Menü pausiert der Adapter die Abstandsregelung.

## Im Desktop-Modus ausprobieren

- Langsam auf EVA zugehen und bei etwa 1 m stehen bleiben. Nach 0,4 s sollte EVA auf ungefähr 1,6 m zurückweichen. Bei weniger als 0,8 m soll sie ohne Wartezeit reagieren.
- Auf ungefähr 2,5 m zurückgehen und stehen bleiben. Nach 0,4 s sollte EVA näherkommen. Oberhalb von 3,5 m endet die automatische Annäherung.
- Für einen Kollisionscheck einen Würfel mit Box Collider so in den Laufweg stellen, dass EVA daneben startet. EVA sollte vor dem Würfel stehen bleiben. `Obstacle Layers` im Inspector bestimmt, welche Collider berücksichtigt werden.
- Schwellen und Geschwindigkeit lassen sich im **Personal Space Controller** ändern. Der Zielabstand ist **Preferred**. Für einen Vergleich kann er beispielsweise auf 1,9 m gesetzt werden.

Die Bewegung ist in dieser Version eine einfache Verschiebung. Laufanimation, seitliches Ausweichen und räumliche Stimme folgen später. Der Kollisionscheck prüft die gerade Bewegungsrichtung. Positionen, die bereits mit Hindernissen überlappen, sollte die Szene vermeiden.

## Paket separat verwenden

`Packages/de.hscoburg.eva.personal-space` ist ein eigenständiges Unity-Paket. Der Ordner unter `Assets/EvaPersonalSpaceIntegration` enthält den Adapter für dieses EVA-Projekt. Zum isolierten Testen das Paket in das Verzeichnis `Packages` eines Unity-Projekts kopieren, den **Personal Space Controller** an ein Objekt hängen und ein zweites Objekt als **User Position** zuweisen.

Zum Abschalten in der EVA-Szene die **Personal Space Integration** deaktivieren. Zur vollständigen Deinstallation im Edit-Modus zuerst beide Komponenten vom Avatar entfernen und die Szene speichern. Danach den Adapterordner und das Paket aus dem Projekt entfernen. Bei einer Installation als Git-Abhängigkeit lässt sich das Paket im Package Manager entfernen.
