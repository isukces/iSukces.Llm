---
date: 2026-12-30
keywords: [integration-tests, recordings, cache, refresh, replay, offline, environment-variables, llm]
---

# Odświeżanie pamięci podręcznej nagrań w testach integracyjnych

Instrukcja opisuje, jak wymusić ponowne napełnienie cache'u przykładowych interakcji z rzeczywistymi systemami zewnętrznymi (Ollama, LM Studio, Jan, llama.cpp, dostawcy chmurowi) oraz jak przejść na tryb offline wykorzystujący zapisane interakcje.

## 1. Reguła domenowa

Testy integracyjne nie powinny za każdym razem uderzać w realny host. Realne wykonanie służy pozyskaniu danych, a weryfikacja logiki klienta powinna przebiegać na zapisanych wymianach. Rozdzielenie tych dwóch ról realizuje warstwa testowa: zadanie odświeżania zapisuje odpowiedzi do magazynu nagrań, a tryb odtwarzania czyta je z tego samego magazynu.

Konsekwencje reguły:

- odświeżanie jest operacją wskazaną świadomie przez użytkownika, a nie skutkiem ubocznym zwykłego przebiegu testów;
- odświeżenie jednego hosta nie może naruszać nagrań pozostałych hostów;
- nagranie powstaje z dokładnie tego samego przebiegu scenariusza, który weryfikuje test, więc nagranie i test nie rozjeżdżają się w logice;
- nagranie pozbawione sekretów - redakcja jest jedynym miejscem zamieniającym surową wymianę w nagranie.

## 2. Zmienne środowiskowe

Odświeżanie uruchamia zadanie testowe [`RecordingRefreshTask`](../../App/Tests/Llm.Integration.Tests/RecordingRefreshTask.cs:17). Zadanie samo niczego nie robi, dopóki nie wskażesz hosta.

| Zmienna | Wymagana | Znaczenie | Wartości |
| --- | --- | --- | --- |
| `LLM_TEST_REFRESH` | tak | Rodzaj hosta, którego nagrania mają zostać odświeżone | `OpenAiCompatible`, `OpenAi`, `LmStudio`, `Ollama`, `OllamaOpenAiCompatible`, `Jan`, `LlamaCpp` (bez rozróżnienia wielkości liter) |
| `LLM_TEST_REFRESH_MODE` | nie | Sposób odświeżania | `Overwrite` (domyślnie), `MissingOnly` (bez rozróżnienia wielkości liter) |

Zmienne pomocnicze, które zmieniają zakres odświeżenia i sposób nawiązania połączenia:

| Zmienna | Znaczenie | Uwagi |
| --- | --- | --- |
| `LLM_TEST_BASE_URL` | Adres bazowy hosta | Gdy nie ustawiona, używany jest adres domyślny profilu hosta. Uwaga: adres jest wspólny dla wszystkich hostów, więc przy odświeżaniu hosta innego niż domyślny ustaw adres wprost. |
| `LLM_TEST_API_KEY` | Token uwierzytelniający | Wymagany przy dostawcach chlurowych. |
| `LLM_TEST_SCENARIOS` | Lista scenariuszy objętych odświeżeniem | Lista rozdzielona przecinkami, np. `chat-basic,tool-call`. Pusta lista oznacza wszystkie scenariusze. |
| `LLM_TEST_MODEL` | Model użyty w scenariuszach | Pinuje model zamiast brać pierwszy model rozmawiający z hosta. |
| `LLM_TEST_MODEL_ALIAS` | Alias modelu | Po odświeżeniu mapowanie aliasu jest odświeżane wobec aktualnego katalogu modeli hosta. |
| `LLM_TEST_RECORDINGS_ROOT` | Katalog główny magazynu nagrań | Domyślnie katalog `Recordings` obok katalogu wyjściowego kompilacji, czyli `App/Tests/Llm.Integration.Tests/bin/Recordings`. |
| `LLM_TEST_MODE` | Tryb pracy testów integracyjnych | Podczas odświeżania nie ustawiaj `Replay` - w tym trybu model jest brany z nagrania zamiast z hosta. Domyślne `Live` jest właściwe. |

### Konfiguracja minimalna

Aby wymusić pełne odświeżenie nagrań Ollamy wobec domyślnego adresu:

```powershell
$env:LLM_TEST_REFRESH = "Ollama"
$env:LLM_TEST_REFRESH_MODE = "Overwrite"
```

Aby odświeżyć tylko scenariusze, których nagrania jeszcze nie ma:

```powershell
$env:LLM_TEST_REFRESH = "Ollama"
$env:LLM_TEST_REFRESH_MODE = "MissingOnly"
```

## 3. Tryby odświeżania

Tryby są zdefiniowane przez [`LlmRecordingRefreshMode`](../../App/Libs/iSukces.Llm.Common/Recordings/LlmRecordingRefreshMode.cs:7).

### `Overwrite` - całkowite odświeżenie danych

Tryb domyślny, używany również wtedy, gdy `LLM_TEST_REFRESH_MODE` nie jest ustawiona albo jest pusta.

Zakres działania:

- każdy scenariusz wskazanego hosta jest wykonywany realnie wobec hosta;
- odpowiedź hosta jest zapisywana w miejscu dotychczasowego nagrania, gdy nagranie o tym samym identyfikatorze wymiany już istnieje;
- brakujące nagrania są zapisywane od nowa;
- nagrania innych hostów pozostają nietknięte.

To jest tryb pełnego resetu danych hosta: po przebiegu magazyn zawiera wyłącznie odpowiedzi pozyskane w tym przebiegu. Uwaga: tryb nie usuwa plików, których bieżący przebieg nie odtworzył - scenariusze wyłączone zmienną `LLM_TEST_SCENARIOS` zachowują stare nagrania. Całkowity reset oznacza więc nadpisanie treści, a nie wyczyszczenie katalogu.

### `MissingOnly` - selektywna aktualizacja

Zakres działania:

- scenariusz, dla którego w magazynie istnieje jakiekolwiek nagranie, jest pomijany - host nie jest w ogóle odpytywany;
- scenariusze bez nagrania są wykonywane realnie i zapisywane;
- istniejące nagrania nie są modyfikowane, nawet jeśli host zwróciłby inną odpowiedź.

Tryb służy do dogryzania magazynu: uzupełnia braki po dodaniu nowego scenariusza albo po zmianie katalogu scenariuszy, nie ruszając tego, co już zebrano.

### Porównanie trybów

| Cecha | `Overwrite` | `MissingOnly` |
| --- | --- | --- |
| Kontakt z hostem | dla każdego scenariusza z listy | tylko dla scenariuszy bez nagrania |
| Istniejące nagrania | nadpisane nową odpowiedzią | bez zmian |
| Brakujące nagrania | zapisane | zapisane |
| Nagrania innych hostów | bez zmian | bez zmian |
| Zastosowanie | reset danych hosta, wymiana po aktualizacji hosta | uzupełnienie braków, stabilizacja magazynu |
| Koszt | pełny przebieg realny | tylko brakujące scenariusze |

Wybór trybu jest rozstrzygany w dwóch miejscach i musi być spójny: [`IntegrationRecordingRefresher.RefreshAsync`](../../App/Tests/Llm.Integration.Tests/IntegrationRecordingRefresher.cs:45) pomija scenariusze mające już nagranie, a [`RefreshingLlmTransport.Save`](../../App/Tests/Llm.Integration.Tests/RefreshingLlmTransport.cs:85) nie nadpisuje istniejącego pliku w trybie `MissingOnly`.

## 4. Przykłady komend

Projekt testowy jest aplikacją `Exe` z wbudowanym runnerem xunit.v3, więc zadanie odświeżania uruchamiasz przez wskazanie klasy testowej.

### PowerShell

```powershell
# Pełne odświeżenie nagrań Ollamy
$env:LLM_TEST_REFRESH = "Ollama"
$env:LLM_TEST_REFRESH_MODE = "Overwrite"
dotnet .\App\Tests\Llm.Integration.Tests\bin\Debug\net10.0\Llm.Integration.Tests.dll `
    -class "Llm.Integration.Tests.RecordingRefreshTask"
```

```powershell
# Uzupełnienie brakujących nagrań dla LM Studio
$env:LLM_TEST_REFRESH = "LmStudio"
$env:LLM_TEST_REFRESH_MODE = "MissingOnly"
$env:LLM_TEST_BASE_URL = "http://localhost:1234/v1"
dotnet .\App\Tests\Llm.Integration.Tests\bin\Debug\net10.0\Llm.Integration.Tests.dll `
    -class "Llm.Integration.Tests.RecordingRefreshTask"
```

```powershell
# Odświeżenie dostawcy chmurowego, tylko wybrane scenariusze
$env:LLM_TEST_REFRESH = "OpenAi"
$env:LLM_TEST_REFRESH_MODE = "Overwrite"
$env:LLM_TEST_BASE_URL = "https://api.openai.com/v1"
$env:LLM_TEST_API_KEY = $env:OPENAI_API_KEY
$env:LLM_TEST_SCENARIOS = "chat-basic,tool-call"
dotnet .\App\Tests\Llm.Integration.Tests\bin\Debug\net10.0\Llm.Integration.Tests.dll `
    -class "Llm.Integration.Tests.RecordingRefreshTask"
```

### bash

```bash
LLM_TEST_REFRESH=Ollama LLM_TEST_REFRESH_MODE=Overwrite \
  dotnet ./App/Tests/Llm.Integration.Tests/bin/Debug/net10.0/Llm.Integration.Tests.dll \
  -class "Llm.Integration.Tests.RecordingRefreshTask"
```

```bash
LLM_TEST_REFRESH=OpenAi LLM_TEST_REFRESH_MODE=MissingOnly \
LLM_TEST_BASE_URL=https://api.openai.com/v1 LLM_TEST_API_KEY=$OPENAI_API_KEY \
  dotnet ./App/Tests/Llm.Integration.Tests/bin/Debug/net10.0/Llm.Integration.Tests.dll \
  -class "Llm.Integration.Tests.RecordingRefreshTask"
```

### cmd

```bat
set LLM_TEST_REFRESH=Ollama
set LLM_TEST_REFRESH_MODE=Overwrite
dotnet App\Tests\Llm.Integration.Tests\bin\Debug\net10.0\Llm.Integration.Tests.dll -class "Llm.Integration.Tests.RecordingRefreshTask"
```

### Po odświeżeniu - przebieg offline

```powershell
$env:LLM_TEST_MODE = "Replay"
$env:LLM_TEST_MODE_HOSTS = "Ollama"
dotnet .\App\Tests\Llm.Integration.Tests\bin\Debug\net10.0\Llm.Integration.Tests.dll `
    -class "Llm.Integration.Tests.HostIntegrationTests"
```

W trybie `Replay` host nie jest odpytywany. Testy korzystają wyłącznie z nagrań, a hosty spoza listy `LLM_TEST_MODE_HOSTS` pracują w trybie realnym.

## 5. Przepływ danych

Od zapytania do realnego systemu aż po zapis odpowiedzi w cache:

```mermaid
flowchart TD
    A["Zadanie RecordingRefreshTask czyta LLM_TEST_REFRESH i LLM_TEST_REFRESH_MODE"] --> B["IntegrationRecordingRefresher wybiera scenariusze katalogu dla wskazanego hosta"]
    B --> C{"Tryb MissingOnly i nagranie istnieje?"}
    C -->|"tak"| D["Scenariusz pomijany, host nie jest odpytywany"]
    C -->|"nie"| E["RefreshingLlmTransport z HttpLlmTransport w środku"]
    E --> F["Klient LlmClient serializuje rozmowę i wysyła żądanie do hosta"]
    F --> G["Host zwraca status, nagłówki i treść odpowiedzi"]
    G --> H["LlmRecordingSanitizer redaguje sekrety i liczy identyfikator wymiany"]
    H --> I{"Nagranie o tym identyfikatorze istnieje?"}
    I -->|"nie"| J["LlmRecordingStore.Save zapisuje plik w uporządkowanym poddrzewie"]
    I -->|"tak, tryb Overwrite"| K["LlmRecordingStore.SaveTo nadpisuje plik w miejscu"]
    I -->|"tak, tryb MissingOnly"| L["Istniejące nagranie pozostaje bez zmian"]
    J --> M["Metadane nagrania: host, wariant protokołu, wersja hosta, scenariusz, model"]
    K --> M
    M --> N["Kolejny scenariusz; błąd pojedynczego scenariusza nie przerywa przebiegu"]
    N --> O["Raport odświeżenia: lista scenariuszy i lista błędów"]
```

Krok po kroku, z punktu widzenia kodu:

1. [`RecordingRefreshTask.T01_Should_Refresh_Recordings_Of_Requested_Host`](../../App/Tests/Llm.Integration.Tests/RecordingRefreshTask.cs:33) czyta `LLM_TEST_REFRESH`. Gdy zmienna jest pusta, test jest pomijany, a nie wykonywany. Nieznana nazwa hosta kończy się błędem.
2. Zmienna `LLM_TEST_REFRESH_MODE` jest parsowana do `LlmRecordingRefreshMode`. Pusta wartość oznacza `Overwrite`; nieznana wartość kończy się błędem.
3. Konfiguracja przebiegu powstaje z [`IntegrationRunOptions.FromEnvironment`](../../App/Tests/Llm.Integration.Tests/IntegrationRunOptions.cs:144), a magazyn nagrań z katalogu wskazanego przez `LLM_TEST_RECORDINGS_ROOT`.
4. [`IntegrationRecordingRefresher.RefreshAsync`](../../App/Tests/Llm.Integration.Tests/IntegrationRecordingRefresher.cs:45) przebiega po scenariuszach katalogu dla wskazanego hosta. Scenariusze wyłączone zmienną `LLM_TEST_SCENARIOS` są pomijane. W trybie `MissingOnly` pomijane są też scenariusze, dla których magazyn zawiera już jakiekolwiek nagranie.
5. Dla każdego scenariusza budowany jest filtr zawężony do rodzaju hosta i identyfikatora scenariusza, więc odświeżenie jednego hosta nie może objąć nagrań innego.
6. Warstwa [`RefreshingLlmTransport`](../../App/Tests/Llm.Integration.Tests/RefreshingLlmTransport.cs:19) opakowuje transport HTTP. Żądanie idzie realnie do hosta, a odpowiedź wraca przez tę samą warstwę, która ją zapisuje.
7. Scenariusz wykonuje [`IntegrationScenarioRunner.RunAsync`](../../App/Tests/Llm.Integration.Tests/IntegrationScenarioRunner.cs:26) - dokładnie tę samą logikę, której używa test weryfikacyjny. Nagranie powstaje więc z przebiegu, który przeszedł asercje.
8. Zapis idzie przez [`LlmRecordingSanitizer.CreateExchange`](../../App/Libs/iSukces.Llm.Common/Recordings/LlmRecordingSanitizer.cs:19): nagłówki autoryzacyjne, cookies i wrażliwe pola JSON są redagowane, a ślad redakcji trafia do nagrania. Identyfikator wymiany liczony jest z metody, ścieżki i surowej treści żądania, więc ten sam scenariusz zawsze wskazuje ten sam plik.
9. Magazyn [`LlmRecordingStore`](../../App/Libs/iSukces.Llm.Common/Recordings/LlmRecordingStore.cs:14) zapisuje plik w poddrzewie `rodzaj hosta / wariant protokołu / wersja hosta / scenariusz / model`. Przy nadpisaniu używana jest ścieżka dotychczasowego pliku, więc zmiana wersji hosta nie tworzy nowego poddrzewa.
10. Po zapisie odpowiedź wraca do klienta, który ją deserializuje i weryfikuje. Błąd pojedynczego scenariusza jest raportowany jako porażka tego scenariusza, a pozostałe scenariusze są odświeżane dalej.
11. Jeśli ustawiono `LLM_TEST_MODEL_ALIAS`, po zakończeniu scenariusza odświeżane jest mapowanie aliasu wobec aktualnego katalogu modeli hosta, zapisywane w podkatalogu `Aliases` magazynu.

## 6. Uruchomienie offline po odświeżeniu

Po zapisaniu nagrań kolejne przebiegi mogą działać bez hosta:

```powershell
$env:LLM_TEST_MODE = "Replay"
$env:LLM_TEST_MODE_HOSTS = "Ollama"
dotnet .\App\Tests\Llm.Integration.Tests\bin\Debug\net10.0\Llm.Integration.Tests.dll `
    -class "Llm.Integration.Tests.HostIntegrationTests"
```

W tym trybie [`ReplayLlmTransport`](../../App/Tests/Llm.Integration.Tests/ReplayLlmTransport.cs:18) znajduje nagranie po identyfikatorze wymiany i zwraca zapisany status, nagłówki i treść. Klient przechodzi tą samą ścieżką serializacji i deserializacji co w trybie realnym, więc test weryfikuje produkcyjną logikę, a nie zawartość pliku.

Brak nagrania kończy się wyjątkiem transportu z komunikatem o braku nagrania dla danego żądania i scenariusza. To sygnał, że magazyn nie pokrywa bieżącego katalogu scenariuszy - rozwiązaniem jest odświeżenie w trybie `MissingOnly`.

## 7. Ograniczenia i pułapki

- `LLM_TEST_REFRESH` wskazuje hosta, ale adres bierze się z `LLM_TEST_BASE_URL`, wspólnego dla wszystkich hostów. Odświeżając hosta innego niż domyślny, ustaw adres wprost.
- `LLM_TEST_HOST` nie bierze udziału w odświeżaniu - rodzaj hosta pochodzi z `LLM_TEST_REFRESH`. Zmienna ta decyduje o hoście w zwykłych testach integracyjnych.
- Nie ustawiaj `LLM_TEST_MODE=Replay` na czas odświeżania. W tym trybie model jest brany z nagrania zamiast z katalogu modeli hosta, więc nagranie nie odzwierciedla realnego stanu.
- Tryb `Overwrite` nadpisuje treść, ale nie usuwa plików scenariuszy wyłączonych z przebiegu. Pełny reset magazynu wymaga usunięcia katalogu hosta ręcznie.
- Odświeżenie wymaga uruchomionego hosta. Gdy host nie odpowiada, scenariusz kończy się porażką i jest raportowany jako błąd, a pozostałe scenariusze przechodzą dalej.
- Zadanie kończy się błędem, jeśli którykolwiek scenariusz się nie powiódł. Komunikaty o błędach scenariuszy trafiają do wyniku testu.
- Nagrania trafiają do magazynu bez sekretów, ale zawartość odpowiedzi hosta trafia do repozytorium. Przed commitem warto przejrzeć zapisane pliki.
- Katalog magazynu domyślnie leży w `bin/Recordings`, czyli poza drzewem źródłowym. Aby nagrania były wersjonowane, wskaż katalog przez `LLM_TEST_RECORDINGS_ROOT`.

## 8. Weryfikacja wyniku

Po przebiegu odświeżania sprawdź trzy rzeczy:

1. Wynik testu - zadanie wypisuje na konsoli odświeżone scenariusze i scenariusze nienaprawione, a test przechodzi tylko wtedy, gdy nie było porażek.
2. Zawartość magazynu - pliki w katalogu wskazanym przez `LLM_TEST_RECORDINGS_ROOT`, w poddrzewie rodzaju hosta. Metadane nagrania wskazują wersję hosta, scenariusz, model i czas pozyskania.
3. Przebieg offline - uruchom testy w trybie `Replay` i sprawdź, że przechodzą bez hosta.

Świeżość nagrań można też ocenić osobnym zadaniem raportującym, uruchamianym zmiennymi `LLM_TEST_FRESHNESS` i `LLM_TEST_FRESHNESS_HOST`. Raport nie powoduje błędu testu - wypisuje nagrania przekraczające próg świeżości i sugestie odświeżenia wraz z hostem, którego dotyczą.
