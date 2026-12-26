# Промпт: запуск и проверка локального Paper Trading в CryptoTrader

> Репозиторий: https://github.com/AndrewLomov/CryptoTrader  
> Рабочая ветка: `main`  
> Цель: поднять локальный Paper Trading на реальных публичных рыночных данных OKX без OKX Demo API Key, без верификации аккаунта OKX и без отправки реальных заявок.

## Роль и задача

Действуй как Senior .NET Architect, DevOps Engineer и QA Engineer. Работай с текущим состоянием `main`, а не с исторической веткой `feature/okx-multi-exchange` (она уже слита и удалена). Сначала изучи актуальный код и конфигурацию. Не предполагай, что документы безошибочны: сверяй их с реализацией.

Подготовь воспроизводимый локальный сценарий запуска CryptoTrader в режиме **Paper** для инструмента `BTC-USDT` на OKX. Рыночные данные должны поступать через публичный OKX REST/WebSocket. Не используй OKX Demo Trading, приватные методы, торговые API-ключи, Secret Key или passphrase. Не требуй входа в OKX или верификации аккаунта.

Основная задача — не написать новую торговую платформу, а корректно настроить и проверить уже существующий Paper-контур, закрыть обнаруженные пробелы конфигурации/документации и дать оператору понятную инструкцию.

## Обязательные ограничения безопасности

1. `Execution:Mode` должен оставаться `Paper`.
2. `Execution:LiveTradingEnabled` должен оставаться `false`.
3. `Risk:AllowFuturesLive` и `Risk:AllowCrossMargin` должны оставаться `false`.
4. Не добавляй API Key, Secret Key, passphrase или иные приватные credentials OKX/Bybit. Публичный market data API не должен зависеть от учётной записи биржи.
5. Не реализуй и не включай реальные заявки. Не меняй `ITradingClient` так, чтобы он мог отправлять live orders.
6. Не подменяй локальный Paper режим значением `Testnet`, `Demo` или `Live`.
7. Все управляющие маршруты `/api/v1/*` должны оставаться защищены локальным `X-Api-Key`. Это ключ локального CryptoTrader API, а не ключ биржи.
8. Все сервисы и порты локального стенда должны быть доступны только через loopback (`127.0.0.1`), если для локальной разработки нет отдельной обоснованной причины.
9. Не выполняй `docker compose down -v`, не удаляй существующий Docker volume и не очищай рабочую БД.
10. Не меняй production-состояние или аккаунты на биржах.

## Что нужно изучить перед изменениями

Проверь как минимум:

- `deploy/docker-compose.yml`, `deploy/.env.example`, `deploy/Dockerfile`;
- `src/CryptoTrader.Host/appsettings.json`, `Program.cs`;
- `src/CryptoTrader.Host/MarketData/CandleIngestionService.cs`;
- `src/CryptoTrader.Application/Paper/PaperTradingCoordinator.cs`;
- `src/CryptoTrader.Application/MarketData/CandleAdminService.cs` и `CandleIngestionProcessor.cs`;
- `src/CryptoTrader.Host/Api/TradingApiExtensions.cs`;
- `src/CryptoTrader.Strategies.TrendFollowing/TrendFollowingStrategy.cs` и `TrendFollowingParameters.cs`;
- `src/CryptoTrader.Application/Configuration/Options.cs` и `StartupConfigurationValidator.cs`;
- `docs/deployment.md`, `docs/operations-runbook.md`, `docs/api.md`, `docs/security.md`, `docs/trading-strategy.md`.

Если в `main` уже есть часть требуемых конфигураций или инструкций, не дублируй их без необходимости. Исправь расхождения между документацией и фактическими маршрутами/кодом.

## Требуемая конфигурация OKX Paper

### Публичные данные

Настрой подписку OKX для `BTC-USDT` по таймфреймам `1h` и `4h`.

Причина: текущая стратегия Trend Following использует рабочий ряд 1h и старший ряд 4h. В `MarketData:DefaultTimeframes` уже предусмотрены `1h` и `4h`, но если в `MarketData:Subscriptions` OKX подписан только на `1h`, старшая история 4h не будет поступать через ingestion. В результате стратегия не получит нужный `ClosedHigherTimeframeCandles` и не сможет выдать входной сигнал.

Сохрани корректный формат символа OKX: `BTC-USDT`. Не заменяй его на Bybit-формат `BTCUSDT`.

Проверь, что:

- `Okx:Enabled = true`;
- у `MarketData:Subscriptions` есть OKX / BTC-USDT / `1h` и OKX / BTC-USDT / `4h` (можно задать оба таймфрейма одной подпиской, если текущий тип конфигурации это поддерживает);
- таймфреймы не продублированы в конфигурации;
- public WebSocket использует правильный канал/endpoint для свечей;
- ingestion пишет закрытые свечи OKX в PostgreSQL;
- `GET /health/feeds` показывает состояние обеих подписок;
- Bybit можно оставить включённым с текущими публичными подписками, но Paper-стратегия в сценарии должна быть создана именно для инструмента OKX `BTC-USDT`.

Текущие дефолтные URL в проекте относятся к общей OKX production public market data конфигурации. Не добавляй торговые приватные URL. Учитывай региональные требования OKX: если для аккаунта/региона регистрации применим отдельный API-домен, сделай endpoint настраиваемым конфигурацией и укажи оператору, как проверить подходящий домен. Не утверждай, что один домен гарантированно работает во всех регионах.

### Paper-настройки

Оставь/проверь следующие значения:

```yaml
Execution:
  Mode: Paper
  LiveTradingEnabled: false
  PaperInitialEquity: 10000

Risk:
  RiskPerTradePercent: 0.5
  MaxDailyLossPercent: 1
  MaxOpenPositions: 2
  MaxExposurePercent: 100
  FeeRate: 0.001
  SlippageBps: 5
  AveragingDownEnabled: false
  MaxDrawdownPercent: 10
  AllowFuturesLive: false
  AllowCrossMargin: false

MarketData:
  DefaultTimeframes:
    - 1h
    - 4h
  UseClosedCandlesForStrategies: true
  StaleAfterSeconds: 180
```

Числа `PaperInitialEquity`, риск, комиссия и проскальзывание должны быть явно описаны как параметры виртуальной модели, а не реальные деньги/комиссии/условия исполнения OKX. Не называй стартовый виртуальный баланс депозитом на OKX.

Paper-счета изолированы по `(Exchange, QuoteAsset)`. Для OKX BTC-USDT должен использоваться виртуальный OKX/USDT-счёт. Баланс счёта не является балансом биржи.

## Прогрев историей до запуска стратегии

Не запускай стратегию на пустой базе и не делай вывод о её неработоспособности только по отсутствию первых сигналов.

Встроенная стратегия `trend-following` версии `0.1.0`:

- торгует только Long Spot;
- использует EMA fast/slow 50/200 на старшем таймфрейме;
- использует RSI 14 и ATR 14 на рабочем таймфрейме;
- базовый порог RSI — 40;
- stop loss — 2 × ATR;
- take profit — 4 × ATR;
- требует закрытые свечи и не использует будущие данные.

Для 4h EMA 200 нужно не менее 200 закрытых 4h свечей, чтобы получить первое значение индикатора. Для корректной оценки пересечения RSI и ATR на 1h также нужна предварительная история. Для локального старта используй буфер, например, 220–250 закрытых 4h свечей и не менее 100 закрытых 1h свечей.

Используй существующий защищённый маршрут:

`POST /api/v1/market/candles/sync`

Контракт запроса:

```json
{
  "exchange": "OKX",
  "symbol": "BTC-USDT",
  "timeframe": "4h",
  "fromUtc": "<UTC timestamp, примерно 40–45 дней назад>",
  "toUtc": "<текущий UTC timestamp>"
}
```

Повтори запрос для `timeframe: "1h"` с диапазоном, достаточным для прогрева. Даты должны вычисляться на момент запуска, а не копироваться как старые фиксированные даты.

Проверь ответ синхронизации и `GET /api/v1/market/candles` для обоих таймфреймов. Если API вернул incomplete history, не скрывай эту проблему и не запускай стратегию с ложным предположением о полном ряде. Проверь пагинацию/лимиты OKX и сообщение об ошибке.

Важно: `CandleAdminService.SyncAsync` загружает историю через публичный адаптер выбранной биржи и сохраняет её в БД; ключ OKX для этого сценария не добавляй.

## Создание и запуск стратегии

Сначала запроси список:

`GET /api/v1/strategies`

Затем создай экземпляр `trend-following` для OKX `BTC-USDT`:

`POST /api/v1/strategies/trend-following/instances`

Тело запроса:

```json
{
  "instrument": "BTC-USDT",
  "parametersJson": "{\"EmaFastPeriod\":50,\"EmaSlowPeriod\":200,\"RsiPeriod\":14,\"AtrPeriod\":14,\"RsiCrossThreshold\":40,\"AtrStopMultiplier\":2,\"AtrTakeProfitMultiplier\":4}"
}
```

Сохрани `id` созданного экземпляра. Запусти его:

`POST /api/v1/strategy-instances/{id}/start`

После этого проверь:

- `GET /api/v1/strategy-instances` — экземпляр имеет статус `Running`;
- `GET /api/v1/paper-accounts` — после обработки допустимой закрытой свечи появился отдельный OKX/USDT paper account;
- `GET /api/v1/orders?tradingMode=Paper&exchange=OKX&quoteAsset=USDT` — список бумажных заявок;
- `GET /api/v1/positions?exchange=OKX&quoteAsset=USDT` — открытые виртуальные позиции;
- `GET /health/feeds` — есть свежие свечные события OKX по `BTC-USDT` на 1h и 4h.

Отсутствие заявки само по себе не является ошибкой. Стратегия может не сформировать сигнал: тренд/RSI-условия не выполнены, не хватает истории, нет свежих закрытых свечей либо Risk Manager отклонил сигнал. В логах/метриках различай «сигнала не было» и «сигнал отклонён риск-менеджером».

## Локальный запуск Docker Compose

Сохрани простой запуск из `deploy`:

```bash
cd deploy
cp .env.example .env
```

Для Windows PowerShell добавь эквивалентную команду:

```powershell
Copy-Item .env.example .env
```

В `deploy/.env` оператор должен задать:

- `POSTGRES_USER`;
- `POSTGRES_PASSWORD` — собственный локальный пароль, не placeholder из примера;
- `POSTGRES_DB`;
- `Api__AdminApiKey` — длинный случайный локальный секрет для `X-Api-Key`.

Не добавляй в `.env` OKX API Key, Secret Key или passphrase. Не коммить рабочий `.env`.

Сборка и запуск:

```bash
docker compose up --build -d
```

Остановка без удаления данных:

```bash
docker compose stop
```

Обычное пересоздание контейнеров:

```bash
docker compose down
docker compose up --build -d
```

Никогда не предлагай `docker compose down -v` для штатной остановки или обновления: эта команда удалит именованный volume БД.

Перед запуском проверь `docker compose config`, чтобы конфигурация после наложения environment не отключала OKX, не теряла 4h-подписку и не меняла безопасные Paper-флаги.

## PostgreSQL: хранение и резервная копия

В текущем Compose БД должна продолжать использовать именованный Docker volume:

```yaml
services:
  postgres:
    volumes:
      - cryptotrader-postgres:/var/lib/postgresql/data

volumes:
  cryptotrader-postgres:
    name: cryptotrader-postgres
```

Требования:

- не заменять volume на эфемерный слой контейнера;
- не монтировать каталог с БД внутрь git-репозитория;
- сохранить volume при `docker compose down` и пересборке приложения;
- описать, что физический путь на хосте управляется Docker и зависит от Docker Engine/Desktop;
- дать команду `docker volume inspect cryptotrader-postgres` для просмотра `Mountpoint`;
- объяснить, что внутри контейнера данные находятся в `/var/lib/postgresql/data`;
- документировать, что `docker compose down -v` удаляет volume.

В репозитории уже есть `deploy/scripts/backup.sh` и `deploy/scripts/restore.sh`. Опиши создание дампа с помощью `bash deploy/scripts/backup.sh <путь-к-файлу>` из корня репозитория и восстановление `bash deploy/scripts/restore.sh <путь-к-файлу>`. Дампы сохранять вне репозитория. Не добавлять дампы в git.

## Логи приложения

Текущий Host использует Serilog с `RedactingJsonFormatter` и пишет структурированные JSON-события в **stdout контейнера**. Не утверждай, что приложение пишет их в конкретный файл или каталог проекта.

Документируй команды:

```bash
docker compose logs --tail 200 cryptotrader
docker compose logs -f cryptotrader
docker compose logs --tail 200 postgres
```

Физическое расположение файлов логов зависит от logging driver и Docker Engine. Дай команды для получения фактического пути:

```bash
docker inspect -f '{{.HostConfig.LogConfig.Type}}' "$(docker compose ps -q cryptotrader)"
docker inspect -f '{{.LogPath}}' "$(docker compose ps -q cryptotrader)"
```

Не обещай, что `LogPath` доступен как обычный путь Windows/macOS: Docker Desktop хранит данные внутри своей управляемой VM. При необходимости настройки ротации логов добавь ограничение `max-size` / `max-file` для драйвера Docker Compose и проверь корректность конфигурации. Не меняй формат/маскирование логов и не допускай печати `Api__AdminApiKey`, пароля БД или API credentials.

## URL для health, мониторинга и API

При текущем локальном mapping Compose адрес приложения — `http://127.0.0.1:8080`.

Документируй следующие маршруты:

| URL | Назначение | Аутентификация |
|---|---|---|
| `http://127.0.0.1:8080/health/live` | HTTP-процесс отвечает | Не нужна |
| `http://127.0.0.1:8080/health/ready` | Проверка доступности PostgreSQL | Не нужна |
| `http://127.0.0.1:8080/health/feeds` | Состояние публичных market-data подписок и время последнего события | Не нужна |
| `http://127.0.0.1:8080/metrics` | Prometheus exposition endpoint | Не нужна |
| `http://127.0.0.1:8080/openapi/v1.json` | OpenAPI документ API | Не нужна |
| `http://127.0.0.1:8080/api/v1/...` | Управляющий API | `X-Api-Key` обязателен |

Уточни смысл health endpoint:

- `live` проверяет, что процесс обслуживает HTTP;
- `ready` проверяет PostgreSQL, но не гарантирует подключение к OKX;
- `feeds` нужно проверять отдельно — в нём видны состояния feed для биржи/инструмента/таймфрейма;
- ответ `ready` сам по себе не означает, что торговые данные свежие.

В текущем решении есть Prometheus endpoint, но Compose не поднимает отдельный Prometheus или Grafana. Не придумывай dashboard URL. Укажи, что внешний Prometheus можно настроить на scrape `http://cryptotrader:8080/metrics` из Docker network или `http://127.0.0.1:8080/metrics` с хоста. Не публикуй метрики во внешний интернет.

Перечисли имеющиеся бизнес-метрики (названия instruments в коде):

- `cryptotrader.signals.approved` — сигналы, одобренные Risk Manager;
- `cryptotrader.signals.rejected` — сигналы, отклонённые Risk Manager;
- `cryptotrader.paper.equity` — последняя наблюдаемая equity в валюте котировки;
- `cryptotrader.market_data.websocket_connected` — активность websocket подписок;
- `cryptotrader.market_data.age_seconds` — возраст последней закрытой свечи.

Также укажи, что Host включает встроенные ASP.NET Core / HTTP client OpenTelemetry метрики, если exporter их публикует. Не обещай метрики, которых нет в исходниках. Prometheus exporter может нормализовать имена метрик; оператору следует ориентироваться на фактический ответ `/metrics`.

## Ручное управление Paper Trading: актуальные API

Все следующие управляющие методы вызываются с заголовком:

```http
X-Api-Key: <Api__AdminApiKey из deploy/.env>
```

Документируй реальные методы, сверяя маршруты с `TradingApiExtensions.cs`:

### Стратегии

- `GET /api/v1/strategies` — каталог доступных стратегий.
- `POST /api/v1/strategies/{id}/instances` — создать экземпляр стратегии для инструмента и `parametersJson`.
- `GET /api/v1/strategy-instances` — список экземпляров и их статусы.
- `POST /api/v1/strategy-instances/{id}/start` — запустить экземпляр.
- `POST /api/v1/strategy-instances/{id}/stop` — остановить генерацию/обработку новых сигналов экземпляра.

Особо укажи: остановка экземпляра стратегии **не закрывает автоматически уже открытую paper-позицию**. Сейчас отдельного REST-метода редактирования параметров экземпляра нет: для другой конфигурации нужно создать новый экземпляр.

### Состояние paper-счетов, заявок и позиций (только чтение)

- `GET /api/v1/paper-accounts` — виртуальные счета, баланс/equity/PnL, drawdown, аварийный стоп и открытые позиции.
- `GET /api/v1/orders?tradingMode=Paper&exchange=OKX&quoteAsset=USDT` — бумажные заявки.
- `GET /api/v1/positions?exchange=OKX&quoteAsset=USDT` — открытые виртуальные позиции.

Эти endpoints не создают и не изменяют заявки.

### Аварийная остановка

- `POST /api/v1/risk/emergency-stop` — включить аварийную остановку.
- `POST /api/v1/risk/emergency-stop/release` — снять её.

Для глобального стопа тело можно не передавать или указать только причину:

```json
{ "reason": "operator requested global stop" }
```

Для стопа конкретного paper-счёта указывай одновременно биржу и котируемый актив:

```json
{
  "reason": "operator requested OKX USDT stop",
  "exchange": "OKX",
  "quoteAsset": "USDT"
}
```

Отдельно разъясни семантику: Emergency Stop не является командой закрыть позицию. Пока stop активен, обработка paper-свечей и торговые действия блокируются; не обещай автоматическую ликвидацию или закрытие открытой позиции.

### Рынок и инструменты

- `GET /api/v1/exchanges` — список подключённых адаптеров и текущий execution mode.
- `GET /api/v1/instruments?exchange=OKX&symbol=BTC-USDT` — найденный инструмент.
- `POST /api/v1/market/candles/sync` — синхронизация истории свечей через публичный адаптер.
- `GET /api/v1/market/candles?...` — чтение свечей из PostgreSQL.
- `POST /api/v1/market/candles/import` — ручной импорт подготовленного набора свечей.

### Что сейчас НЕ поддерживается ручными командами

Не выдумывай отсутствующие функции. В текущем API нет ручных команд:

- купить/продать по рынку или лимитной цене;
- принудительно закрыть открытую позицию;
- отменить/изменить существующую заявку;
- изменить стартовый баланс уже созданного paper-счёта;
- изменить параметры уже созданного экземпляра стратегии;
- переключить существующий счёт между Paper и Live.

`GET /api/v1/orders` и `GET /api/v1/positions` — read-only. Не предлагай ручное изменение таблиц БД как штатную операцию трейдера.

## Требование к краткому операторскому сценарию

Подготовь в документации пошаговый happy path:

1. Скопировать `.env.example` в `.env`, заменить пароль БД и `Api__AdminApiKey`.
2. Проверить `docker compose config`.
3. Поднять `postgres` и `cryptotrader`.
4. Дождаться HTTP 200 от `/health/live` и `/health/ready`.
5. Проверить `/health/feeds` и публичную OKX подписку на BTC-USDT / 1h + 4h.
6. Синхронизировать исторические свечи 1h и 4h для прогрева.
7. Создать экземпляр `trend-following`, проверить его статус, запустить.
8. Следить за `/metrics`, `docker compose logs -f cryptotrader`, `paper-accounts`, `orders`, `positions`.
9. Включить/снять Emergency Stop только как блокировку торгового процесса; не путать его с закрытием позиции.
10. Сделать backup PostgreSQL и проверить, что повторный запуск контейнера сохраняет БД.

Для Windows PowerShell дай команды, которые работают в стандартной консоли PowerShell; если JSON в командной строке неудобен, используй временные JSON-файлы и `--data-binary`/`Invoke-RestMethod` с корректным `Content-Type`.

## Проверки и критерии готовности

Выполни и зафиксируй результаты:

- `docker compose config` проходит без ошибок;
- Release build проходит;
- `dotnet test CryptoTrader.slnx -c Release --filter "Category!=Integration"` проходит;
- интеграционные тесты проходят с PostgreSQL/Testcontainers, если Docker доступен;
- `dotnet format CryptoTrader.slnx --verify-no-changes` проходит;
- после запуска контейнер приложения не содержит OKX API credentials;
- `/health/live` и `/health/ready` успешны;
- `/health/feeds` показывает свежие события OKX по 1h и 4h;
- исторический диапазон 4h содержит не менее 200 закрытых баров, а 1h — достаточный прогрев;
- экземпляр стратегии можно создать, запустить и остановить через API;
- OKX/USDT paper account создаётся после обработки пригодной закрытой свечи;
- в Paper создаются только виртуальные сущности, а сетевых приватных OKX trading запросов нет;
- база остаётся после `docker compose down` / `up` и пересоздания app container;
- backup/restore инструкции не требуют удаления volume;
- логи доступны через Docker Compose и не раскрывают секреты.

Не утверждай, что Paper Trading прибыльный или что стратегия обязательно должна открыть сделку в конкретный момент. Для успешного smoke test достаточно корректной обработки публичных свечей, сохранения истории, статуса стратегии, состояния paper account и отсутствия private/live order calls. Если сигналов не возникло по условиям рынка, объясни это отдельно.

## Требуемые итоговые deliverables

1. Рабочая локальная конфигурация Paper Trading (не Demo, не Live).
2. Точные команды запуска/остановки для PowerShell и Bash.
3. Операторская инструкция: health, metrics, logs, база, backup/restore.
4. Таблица доступных ручных методов управления и явный список отсутствующих действий.
5. Примеры запросов для sync history, create/start/stop strategy, просмотра счетов/заявок/позиций и Emergency Stop/release.
6. Результаты сборки, тестов и локальных smoke checks. Если запуск Docker или доступ к OKX недоступен, явно обозначь непроверенные шаги; не выдавай их за выполненные.

Обновляй документацию в соответствующих файлах `docs/` и, если требуется, добавь отдельный runbook в `deploy/` или `docs/`. Не помещай секреты, `.env`, дампы БД и локальные логи в git. Не сливай изменения в `main` автоматически.
