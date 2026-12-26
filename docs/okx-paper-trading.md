# Локальный Paper Trading: OKX BTC-USDT

Сценарий поднимает уже собранный контур CryptoTrader в режиме **Paper** на публичных рыночных данных OKX. Это не OKX Demo Trading и не live. Приватные методы, API key, secret и passphrase биржи не используются и в `deploy/.env` их не добавляют.

Виртуальные числа ниже — параметры модели, а не баланс, комиссия или исполнение на OKX. `Execution:PaperInitialEquity` = 10000 — стартовая виртуальная equity счёта OKX/USDT в валюте котировки. `Risk:FeeRate` = 0.001 и `Risk:SlippageBps` = 5 — комиссия и проскальзывание этой модели. Счёт изолирован по паре `(Exchange, QuoteAsset)` и не является балансом биржи.

## Безопасные флаги

Их задаёт `deploy/docker-compose.yml` и они перекрывают `.env`:

- `Execution:Mode` = `Paper`
- `Execution:LiveTradingEnabled` = `false`
- `Risk:AllowFuturesLive` = `false`
- `Risk:AllowCrossMargin` = `false`
- `MarketData:UseClosedCandlesForStrategies` = `true`

`ITradingClient.SubmitAsync` из бумажного контура не вызывается. Менять режим на `Testnet`, `Demo` или `Live` для этого сценария нельзя.

## Что подписано

`src/CryptoTrader.Host/appsettings.json`:

- `Okx:Enabled` = `true`
- `MarketData:DefaultTimeframes` = `1h`, `4h`
- `MarketData:StaleAfterSeconds` = `180`
- одна подписка: `OKX` / `BTC-USDT` / `1h` и `4h`

Символ остаётся `BTC-USDT`. Формат Bybit `BTCUSDT` для OKX не используется. Адаптер Bybit в процессе остаётся зарегистрированным, но в `MarketData:Subscriptions` его нет, поэтому ingestion не открывает потоки Bybit и бумажный счёт Bybit в этом профиле не создаёт. Пустой список подписок так не эквивалентен: при пустом списке и включённом Bybit ingestion возвращается к `Bybit:Symbols` на `1h`.

Свечи OKX идут в бизнес-сокет `Okx:BusinessWebSocketUrl` (`wss://ws.okx.com/ws/v5/business`), каналы `candle1H` и `candle4H`. Тикер, сделки и книга на этом сценарии не подписаны. Публичный сокет `Okx:PublicWebSocketUrl` для свечей не используется.

История читается публичным REST `Okx:RestBaseUrl` (`https://openapi.okx.com`): недавние бары `/api/v5/market/candles`, более старые `/api/v5/market/history-candles`. Страница не больше 300 баров, `Okx:MaxPages` по умолчанию 500. Эти URL уже настраиваются без секретов: `Okx__RestBaseUrl`, `Okx__PublicWebSocketUrl`, `Okx__BusinessWebSocketUrl`. Один домен не гарантирован для всех регионов. С машины оператора проверьте публичный тикер. Если хост не отвечает, подставьте другой **production public** хост, который отвечает на тот же запрос. Демо-хост `wspap.okx.com` и приватные торговые URL не используют.

```powershell
Invoke-WebRequest -Uri "https://openapi.okx.com/api/v5/market/ticker?instId=BTC-USDT" -UseBasicParsing
```

```bash
curl -fsS "https://openapi.okx.com/api/v5/market/ticker?instId=BTC-USDT"
```

## Запуск

Команды Compose выполняются в каталоге `deploy`. Рабочий `.env` не коммитится.

PowerShell:

```powershell
Copy-Item .env.example .env
```

bash:

```bash
cp .env.example .env
```

В `deploy/.env` задайте свои значения, не placeholder из примера:

- `POSTGRES_USER`
- `POSTGRES_PASSWORD` — локальный пароль без символов `;`, `$` и кавычек
- `POSTGRES_DB`
- `Api__AdminApiKey` — длинный случайный секрет заголовка `X-Api-Key`

Ключ OKX, secret и passphrase в файл не добавляют. `docker compose config` перед стартом должен сохранить `Execution__Mode: Paper`, `Execution__LiveTradingEnabled: "false"`, оба risk-флага `false` и не отключать OKX.

```text
docker compose config
docker compose up --build -d
```

Остановка без удаления данных: `docker compose stop`. Пересоздание контейнеров без тома: `docker compose down`, затем `docker compose up --build -d`. `docker compose down -v` удаляет именованный том `cryptotrader-postgres` и для штатной остановки не используется.

Порты опубликованы только на loopback: `127.0.0.1:8080` и `127.0.0.1:5432`.

## Health, метрики, логи

| URL | Назначение | Аутентификация |
|---|---|---|
| `http://127.0.0.1:8080/health/live` | Процесс обслуживает HTTP | Не нужна |
| `http://127.0.0.1:8080/health/ready` | PostgreSQL доступен. OKX не проверяется | Не нужна |
| `http://127.0.0.1:8080/health/feeds` | Состояние подписок и время последнего события | Не нужна |
| `http://127.0.0.1:8080/metrics` | Prometheus exposition | Не нужна |
| `http://127.0.0.1:8080/openapi/v1.json` | OpenAPI | Не нужна |
| `http://127.0.0.1:8080/api/v1/...` | Управляющий API | `X-Api-Key` |

`ready` не означает, что свечи свежие. Это смотрят в `/health/feeds`. Для этого профиля там две строки: `OKX`, `BTC-USDT`, `1h` и `4h`.

Отдельных Prometheus и Grafana в Compose нет. Внешний сборщик может скрейпить `http://127.0.0.1:8080/metrics` с хоста или `http://cryptotrader:8080/metrics` из сети Compose. В интернет метрики не публикуют. Имена в коде:

- `cryptotrader.signals.approved` — сигналы, одобренные Risk Manager
- `cryptotrader.signals.rejected` — сигналы, отклонённые Risk Manager
- `cryptotrader.paper.equity` — последняя наблюдаемая виртуальная equity в валюте котировки
- `cryptotrader.market_data.websocket_connected` — 1, пока выполняется хотя бы одна подписка на свечи
- `cryptotrader.market_data.age_seconds` — возраст последней закрытой свечи, которую увидела ingestion

Host также публикует встроенные метрики ASP.NET Core и HTTP-клиента, если экспортёр их отдаёт. Фактические имена смотрят в ответе `/metrics`: экспортёр Prometheus может нормализовать точки в подчёркивания.

Serilog пишет тот же JSON через `RedactingJsonFormatter` в stdout контейнера и, когда задан `Observability:LogDirectory`, в файлы этого каталога. Compose монтирует `deploy/logs` в `/var/log/cryptotrader` и задаёт каталог. Файлы катятся по суткам и по 20 МБ, хранятся не больше 30 штук. В git они не входят. Свойства, в имени которых есть key, secret, token, password или signature, маскируются. В PostgreSQL логи не пишутся: база хранит свечи, сигналы и бумажное состояние.

```text
docker compose logs --tail 200 cryptotrader
docker compose logs -f cryptotrader
docker compose logs --tail 200 postgres
```

Ротация драйвера `json-file` у сервиса `cryptotrader`: `max-size` 10m, `max-file` 5. Тип и путь:

```bash
docker inspect -f '{{.HostConfig.LogConfig.Type}}' "$(docker compose ps -q cryptotrader)"
docker inspect -f '{{.LogPath}}' "$(docker compose ps -q cryptotrader)"
```

PowerShell:

```powershell
docker inspect -f '{{.HostConfig.LogConfig.Type}}' (docker compose ps -q cryptotrader)
docker inspect -f '{{.LogPath}}' (docker compose ps -q cryptotrader)
```

`LogPath` на Docker Desktop часто лежит внутри управляемой VM и не является обычным файлом Windows. `Api__AdminApiKey` и пароль базы в логи не копируют.

В логах paper различайте отсутствие сигнала и отказ риска. Строка `Signal {SignalId} {Action} was rejected with {RejectionCode}` — Risk Manager отклонил сигнал. Строка `Signal {SignalId} {Action} was approved` — сигнал одобрен и проведён как виртуальная заявка. Если после обработки закрытой свечи ни одной из этих строк нет, стратегия сигнал не сформировала. Отсутствие заявки само по себе не ошибка.

## База и резервная копия

PostgreSQL хранится в именованном томе `cryptotrader-postgres`, смонтированном в `/var/lib/postgresql/data`. Каталог базы в git-репозиторий не монтируется. `docker compose down` и пересборка приложения том сохраняют. Физический `Mountpoint` задаёт Docker Engine:

```text
docker volume inspect cryptotrader-postgres
```

Дамп из корня репозитория, файл вне дерева исходников:

```bash
bash deploy/scripts/backup.sh /d/backups/cryptotrader.dump
```

Восстановление:

```bash
bash deploy/scripts/restore.sh /d/backups/cryptotrader.dump
```

Скрипты не удаляют том. Дамп в git не добавляют. Подробности drill — в [operations-runbook.md](operations-runbook.md).

## Прогрев истории

Стратегия `trend-following` `0.1.0` торгует только Long Spot. EMA 50/200 считается по старшему ряду `4h`, RSI 14 и ATR 14 — по рабочему ряду `1h`. Порог RSI — 40, stop — 2 × ATR, take profit — 4 × ATR. Вход возможен, когда на `4h` быстрый EMA выше медленного и закрытие выше медленного EMA, а RSI на `1h` пересекает 40 снизу вверх. Нужны только уже закрытые свечи.

Для первого значения EMA 200 нужно не меньше 200 закрытых `4h`. Для локального старта берут примерно 40–45 суток `4h` (около 240–270 баров) и не меньше 100 закрытых `1h`. Даты считают в момент запуска.

`POST /api/v1/market/candles/sync` ходит в публичный адаптер выбранной биржи и пишет ряд в PostgreSQL. Неполный ряд не сохраняется как успех: API отвечает `400` и `InvalidOperation` с причиной, например лимит страниц OKX или дыра в ряде. Такой ответ не скрывают и стратегию на неполном ряде не запускают.

PowerShell, каталог `deploy`, ключ из `.env`:

```powershell
$apiKey = (Get-Content .env | Where-Object { $_ -like 'Api__AdminApiKey=*' }).Substring('Api__AdminApiKey='.Length)
$headers = @{ "X-Api-Key" = $apiKey }
$to = [DateTimeOffset]::UtcNow
$from4h = $to.AddDays(-42)
$from1h = $to.AddDays(-14)
function Sync-Candles($timeframe, $from) {
  $body = @{
    exchange = "OKX"
    symbol = "BTC-USDT"
    timeframe = $timeframe
    fromUtc = $from.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ")
    toUtc = $to.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ")
  } | ConvertTo-Json
  Invoke-RestMethod -Method Post -Uri "http://127.0.0.1:8080/api/v1/market/candles/sync" -Headers $headers -ContentType "application/json" -Body $body
}
Sync-Candles "4h" $from4h
Sync-Candles "1h" $from1h
```

Проверка записанного ряда. В ответе `upsertedCount`. Затем `GET /api/v1/market/candles` с теми же `exchange`, `instrument`, `timeframe`, `fromUtc`, `toUtc`. Для `4h` нужно не меньше 200 закрытых баров, для `1h` — не меньше 100.

Синхронизация истории сама по себе бумажный счёт и сигнал не создаёт. Paper принимает закрытую свечу, только если её возраст не больше `MarketData:StaleAfterSeconds` (180). Более старый бар остаётся в истории и в paper не идёт. Счёт OKX/USDT появляется после обработки такой свежей свечи. Оценка входа выполняется на закрытии `1h`: рабочий ряд — `1h`, старший — `4h`. Закрытие `4h` счёт тоже может обновить, но старшего ряда длиннее `4h` в `DefaultTimeframes` нет, поэтому сигнала тренда на самом `4h`-баре стратегия не строит.

## Стратегия

```powershell
Invoke-RestMethod -Uri "http://127.0.0.1:8080/api/v1/strategies" -Headers $headers
```

Создание экземпляра. `parametersJson` — строка, не вложенный объект:

```powershell
$create = @{
  instrument = "BTC-USDT"
  parametersJson = '{"EmaFastPeriod":50,"EmaSlowPeriod":200,"RsiPeriod":14,"AtrPeriod":14,"RsiCrossThreshold":40,"AtrStopMultiplier":2,"AtrTakeProfitMultiplier":4}'
} | ConvertTo-Json
$instance = Invoke-RestMethod -Method Post -Uri "http://127.0.0.1:8080/api/v1/strategies/trend-following/instances" -Headers $headers -ContentType "application/json" -Body $create
Invoke-RestMethod -Method Post -Uri "http://127.0.0.1:8080/api/v1/strategy-instances/$($instance.id)/start" -Headers $headers
Invoke-RestMethod -Uri "http://127.0.0.1:8080/api/v1/strategy-instances" -Headers $headers
```

Инструмент `BTC-USDT` должен уже быть в базе: его записывает sync или ingestion. Успешный старт виден как `status` = `Running`.

Остановка генерации новых сигналов:

```powershell
Invoke-RestMethod -Method Post -Uri "http://127.0.0.1:8080/api/v1/strategy-instances/$($instance.id)/stop" -Headers $headers
```

Остановка экземпляра не закрывает уже открытую виртуальную позицию. Отдельного метода смены параметров нет: для другой конфигурации создают новый экземпляр.

Наблюдение:

```powershell
Invoke-RestMethod -Uri "http://127.0.0.1:8080/api/v1/paper-accounts" -Headers $headers
Invoke-RestMethod -Uri "http://127.0.0.1:8080/api/v1/orders?tradingMode=Paper&exchange=OKX&quoteAsset=USDT" -Headers $headers
Invoke-RestMethod -Uri "http://127.0.0.1:8080/api/v1/positions?exchange=OKX&quoteAsset=USDT" -Headers $headers
Invoke-RestMethod -Uri "http://127.0.0.1:8080/health/feeds"
```

`orders` и `positions` только читают состояние. Они не создают и не меняют заявки.

## Аварийная остановка

Emergency Stop блокирует обработку paper-свечей и торговые действия. Это не команда закрыть позицию и не ликвидация.

Глобально:

```powershell
Invoke-RestMethod -Method Post -Uri "http://127.0.0.1:8080/api/v1/risk/emergency-stop" -Headers $headers -ContentType "application/json" -Body '{"reason":"operator requested global stop"}'
Invoke-RestMethod -Method Post -Uri "http://127.0.0.1:8080/api/v1/risk/emergency-stop/release" -Headers $headers -ContentType "application/json" -Body '{"reason":"operator released global stop"}'
```

Только счёт OKX/USDT — в теле одновременно биржа и котируемый актив:

```powershell
Invoke-RestMethod -Method Post -Uri "http://127.0.0.1:8080/api/v1/risk/emergency-stop" -Headers $headers -ContentType "application/json" -Body '{"reason":"operator requested OKX USDT stop","exchange":"OKX","quoteAsset":"USDT"}'
Invoke-RestMethod -Method Post -Uri "http://127.0.0.1:8080/api/v1/risk/emergency-stop/release" -Headers $headers -ContentType "application/json" -Body '{"exchange":"OKX","quoteAsset":"USDT"}'
```

## Ручные методы

Все пути `/api/v1/*` требуют `X-Api-Key` со значением `Api__AdminApiKey`.

| Метод | Путь | Действие |
|---|---|---|
| GET | `/api/v1/strategies` | Каталог стратегий |
| POST | `/api/v1/strategies/{id}/instances` | Создать экземпляр |
| GET | `/api/v1/strategy-instances` | Список и статусы |
| POST | `/api/v1/strategy-instances/{id}/start` | Запустить |
| POST | `/api/v1/strategy-instances/{id}/stop` | Остановить новые сигналы. Позицию не закрывает |
| GET | `/api/v1/paper-accounts` | Виртуальные счета: cash, equity, PnL, drawdown, emergency stop, число позиций |
| GET | `/api/v1/orders?tradingMode=Paper&exchange=OKX&quoteAsset=USDT` | Чтение бумажных заявок |
| GET | `/api/v1/positions?exchange=OKX&quoteAsset=USDT` | Чтение открытых виртуальных позиций |
| POST | `/api/v1/risk/emergency-stop` | Включить блокировку |
| POST | `/api/v1/risk/emergency-stop/release` | Снять блокировку |
| GET | `/api/v1/exchanges` | Зарегистрированные адаптеры и режим исполнения |
| GET | `/api/v1/instruments?exchange=OKX&symbol=BTC-USDT` | Инструмент в базе |
| POST | `/api/v1/market/candles/sync` | История через публичный адаптер |
| GET | `/api/v1/market/candles` | Свечи из PostgreSQL |
| POST | `/api/v1/market/candles/import` | Импорт подготовленного ряда |

Сейчас нет команд: купить или продать по рынку или лимиту, принудительно закрыть позицию, отменить или изменить заявку, изменить стартовый баланс уже созданного счёта, изменить параметры уже созданного экземпляра, переключить счёт между Paper и Live. Таблицы базы вручную для этого не правят.

## Короткий сценарий

1. Скопировать `deploy/.env.example` в `deploy/.env` и заменить пароль базы и `Api__AdminApiKey`.
2. В каталоге `deploy` выполнить `docker compose config`.
3. `docker compose up --build -d`.
4. Дождаться HTTP 200 на `/health/live` и `/health/ready`.
5. В `/health/feeds` увидеть OKX `BTC-USDT` на `1h` и `4h`.
6. Синхронизировать около 40 суток `4h` и не меньше 100 закрытых `1h`. При `400` из-за неполного ряда стратегию не запускать.
7. Создать экземпляр `trend-following`, убедиться в статусе и запустить его.
8. Смотреть `/metrics`, `docker compose logs -f cryptotrader`, `paper-accounts`, `orders`, `positions`.
9. Emergency Stop использовать только как блокировку процесса, не как закрытие позиции.
10. Снять дамп `bash deploy/scripts/backup.sh <путь-вне-репозитория>` и проверить, что `docker compose down` и повторный `up` сохраняют том.

Успешный smoke test — это публичные свечи, сохранённая история, статус стратегии, состояние бумажного счёта и отсутствие приватных торговых вызовов OKX. Прибыльность Paper не утверждается. Сигнал может не появиться, потому что тренд или RSI не выполнены, история короче окна индикатора, нет свежей закрытой свечи внутри 180 секунд, либо риск отклонил сигнал.
