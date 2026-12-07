# CatalogService

REST-Dienst für den Produktkatalog. Produkte werden dauerhaft in einer MongoDB gespeichert.

## Stand (26.11.2026)

Branch `feature/CWS-2-produkte-speichern`, aufbauend auf `feature/create-api`. Jira-Projekt `CWS` (Tickets CWS-2 und CWS-3).

| Bereich | Stand |
|---|---|
| Produkte anlegen, abrufen, ändern, löschen, auflisten | umgesetzt, gespeichert in MongoDB |
| Unit-Tests (Api, Logic, Interactors) | 36 Tests, grün |
| Container-Tests gegen MongoDB (`mongo:8.3`) | 9 Tests; vor der Umbenennung des API-Projekts und der Umstellung auf `IAsyncEnumerable` grün, danach noch nicht wieder ausgeführt |
| Docker-Image | nach der Umbenennung des API-Projekts noch nicht gebaut |
| Automatische Tests über HTTP gegen den laufenden Dienst | nicht vorhanden (CWS-3) |

## Aufbau

| Projekt | Aufgabe |
|---|---|
| `CatalogService.Api` | ASP.NET-Core-Dienst, Controller, Start und Konfiguration |
| `CatalogService.Interactors` | Anwendungsfälle, Datentransferobjekte der Schnittstelle, Mapping |
| `CatalogService.Logic` | Domänenobjekte, ohne Abhängigkeiten |
| `CatalogService.Resources` | Schnittstellen zu Außenwelt (`IProductRepository`, `IProductIdGenerator`, `IProductEventPublisher`) |
| `CatalogService.Resources.MongoDb` | Speicherung in MongoDB, Storage-Dokumente und Mapping |
| `CatalogService.Resources.RabbitMq` | Anbindung an RabbitMQ: Bereitschaftsprüfung und Veröffentlichen des Ereignisses `product.created` |
| `*.Tests` | Unit-Tests je Projekt; `CatalogService.Resources.MongoDb.Tests` und `CatalogService.Resources.RabbitMq.Tests` starten MongoDB und RabbitMQ per Testcontainers |

## Schnittstelle (Version 1)

| Methode | Pfad | Antwort |
|---|---|---|
| `GET` | `/v1/products` | 200, Liste aller Produkte nach Namen sortiert |
| `GET` | `/v1/products/{id}` | 200 oder 404 |
| `POST` | `/v1/products` | 201 mit Verweis auf das neue Produkt, 400 bei ungültigen Angaben |
| `PUT` | `/v1/products/{id}` | 200, 404 oder 400; ändert Name und Beschreibung, der Preis bleibt unverändert |
| `PUT` | `/v1/products/{id}/price` | 200, 404 oder 400; ändert nur den Preis |
| `DELETE` | `/v1/products/{id}` | 204 oder 404 |

Ein unbekanntes Produkt wird bei jedem dieser Aufrufe mit 404 und einer Meldung abgelehnt, dass es nicht existiert.

Außerdem `/openapi/v1.json`, `/health/live` und `/health/ready`. `/health/ready` meldet 503, wenn MongoDB nicht erreichbar oder die Anmeldung fehlgeschlagen ist, oder RabbitMQ nicht erreichbar ist. Anfragen zum Ausprobieren stehen in `CatalogService.Api/CatalogService.Api.http`.

Ein Produkt hat Id, Name (1 bis 200 Zeichen), Beschreibung (optional, höchstens 2000 Zeichen) und einen Preis, der nicht negativ ist.

## Konfiguration

| Einstellung | Bedeutung |
|---|---|
| `MongoDb:ConnectionString` | Verbindung zur MongoDB, **Pflicht**. Fehlt sie, startet der Dienst nicht. |
| `MongoDb:DatabaseName` | Datenbank, Standard `catalog` |
| `MongoDb:ProductCollectionName` | Sammlung, Standard `products` |
| `MongoDb:HealthCheckTimeoutSeconds` | Wartezeit der Prüfung `/health/ready` auf MongoDB in Sekunden (1 bis 60), Standard 5 |
| `RabbitMq:ExchangeName` | Topic Exchange, an den Ereignisse veröffentlicht werden, Standard `shop` |
| `RabbitMq:ConnectionRetryDelaySeconds` | Pause zwischen den Prüfungen und Versuchen, Verbindung und Channel bereitzustellen, in Sekunden (1 bis 60), Standard 5 |
| `RabbitMq:PublishTimeoutSeconds` | Wartezeit beim Veröffentlichen auf Channel und Broker in Sekunden (1 bis 60), Standard 5 |
| `RabbitMq:MaxConnections` | Obergrenze der Verbindungen zu RabbitMQ (1 bis 50), Standard 4 |
| `RabbitMq:MaxChannelsPerConnection` | Obergrenze der Channels je Verbindung (1 bis 50), Standard 4 |

In der Umgebung heißt die Einstellung `MongoDb__ConnectionString`. In `appsettings.Development.json` steht `mongodb://localhost:27017`.

## Ereignisse

Nach dem Anlegen eines Produkts veröffentlicht der Dienst das Ereignis `product.created` (Routing-Key) an den Exchange `shop`. Der Body enthält Produktnummer, Name und Preis als JSON. Eventkennung, Typ, Zeitpunkt (UTC), `schemaVersion` und `traceparent` stehen in den AMQP-Eigenschaften und Headern.

Der `RabbitMqChannelProvider` (Singleton) besitzt alle Verbindungen und Channels zu RabbitMQ. Wer einen Channel braucht, nennt einen Connection-Schlüssel (`ConnectionKey`, zum Beispiel `publisher`). Gleicher Schlüssel bedeutet gleiche Verbindung, ein anderer Schlüssel eine eigene. Der Provider kennt keine festen Schlüssel, ein weiterer Consumer bekommt mit seinem eigenen Schlüssel eine eigene Verbindung, ohne den Provider zu ändern. Der Schlüssel ist Teil des Verbindungsnamens im Broker (`CatalogService-publisher`). Ein Channel bleibt an der Verbindung, aus der er entstand. Der Provider öffnet Channels bis zu einer Obergrenze je Verbindung und verwendet zurückgegebene Channels wieder. Ist die Obergrenze erreicht, wartet die Anfrage auf einen freien Channel.

Ein Hintergrundprozess baut die Verbindungen der bekannten Schlüssel beim Start des Dienstes auf und prüft sie danach regelmäßig, der Dienst startet auch ohne RabbitMQ. Bekannt sind die Schlüssel, für die ein `IChannelSetup` registriert ist, und die bisher angefragten. Eine Verbindung bleibt für die Lebenszeit des Dienstes offen, die automatische Wiederherstellung des Clients stellt sie nach einem Abbruch wieder her. Schließt der Broker nur einen Channel, wird er verworfen und bei Bedarf neu angelegt. Ein `IChannelSetup` richtet jeden neuen Channel seines Schlüssels ein (für `publisher`: Exchange anlegen und Bestätigungen protokollieren).

Die Prüfung `/health/ready` öffnet keine eigene Verbindung, sondern liest den Zustand der Verbindungen vom Provider. Sie meldet 503, wenn eine bekannte Verbindung nicht offen ist oder der letzte Versuch scheiterte, und nennt dann, ob der Virtual Host fehlt, der Zugriff verweigert wurde oder RabbitMQ nicht erreichbar ist. Der Zustand ist so aktuell wie die letzte Prüfung des Hintergrundprozesses (`ConnectionRetryDelaySeconds`).

Der Publisher leiht sich einen Channel für die Dauer des Veröffentlichens aus und gibt ihn zurück. Der Aufruf wartet weder auf die Verarbeitung noch auf die Bestätigung des Brokers.

Ist RabbitMQ nicht erreichbar oder dauert es länger als `PublishTimeoutSeconds`, schlägt das Anlegen nicht fehl. Das Ereignis geht verloren und wird mit Level Error und Eventkennung protokolliert.

## Lokal starten

```
docker run -d --name catalog-mongo -p 27017:27017 mongo:8.3
dotnet run --project CatalogService.Api --launch-profile http
```

Der Dienst hört dann auf `http://localhost:5091`.

## Tests ausführen

```
dotnet test CatalogService.slnx
```

Die Container-Tests starten ihre MongoDB selbst und brauchen dafür eine laufende Docker-Engine. Ohne Docker schlagen sie fehl, die übrigen Tests laufen.

## Pipeline (GitHub Actions)

| Workflow | Aufgabe | Läuft bei |
|---|---|---|
| `ci.yml` | bauen und testen (Job "Build"), veröffentlicht nichts | immer: jeder Push auf jeden Branch und jeder Pull Request |
| `publish.yml` | Version bestimmen (GitVersion), Image bauen und nach `ghcr.io/s-c-s-sl/catalogservice` veröffentlichen | nur beim Merge eines Pull Requests nach `master` oder `develop` (Push auf diesen Branch) und bei Tags `v*` |

Die beiden Workflows sind voneinander unabhängig. `publish.yml` führt keine Tests aus und wartet nicht auf `ci.yml`. Damit nur geprüfter Code veröffentlicht wird, sollte der Schutz der Branches `master` und `develop` einen grünen CI-Lauf vor dem Merge verlangen.

## Bekannte offene Punkte

- Das Chart im Cluster legt die Connection String für Dienste als `ConnectionStrings__MongoDb` ab, der Dienst liest `MongoDb:ConnectionString`. Vor dem Ausrollen im Cluster muss einer der Namen angepasst werden.
- Die Prüfung des Dienstes vor dem Ausrollen in ein produktives Cluster ist noch nicht gelöst (CWS-3).
