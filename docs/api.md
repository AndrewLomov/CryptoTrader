# HTTP API CryptoTrader 0.1

Процесс не запускается, пока не заданы переменные окружения `Persistence__ConnectionString` и `Api__AdminApiKey`. В `appsettings.json` строка подключения и ключ намеренно пустые. Реальный секрет в файл не записывается.

Режим по умолчанию — Paper. `Execution:LiveTradingEnabled`, `Risk:AllowFuturesLive` и `Risk:AllowCrossMargin` равны false. Живые заявки не отправляются: `ITradingClient.SubmitAsync` из бумажного контура не вызывается. Публичные рыночные запросы Bybit разрешены.

## Аутентификация

Все маршруты под `/api/v1` требуют заголовок `X-Api-Key`. Значение сравнивается с `Api:AdminApiKey` за постоянное время. Нет ключа или ключ неверен — ответ `401` и тело `ApiErrorResponse`:

```json
{ "code": "Unauthorized", "message": "A valid X-Api-Key header is required." }
```

Без ключа доступны:

- `GET /health/live` — процесс обслуживает HTTP
- `GET /health/ready` — доступен PostgreSQL. Биржа этим ответом не проверяется
- `GET /health/feeds` — состояние подписок market data и время последнего события
- OpenAPI: `GET /openapi/v1.json`
- Prometheus, если `Observability:ExposePrometheus` равен true: `GET /metrics` (путь из `Observability:PrometheusPath`). Это внутренний сбор метрик, не публичный торговый API

`GET /health/ready` проверяет только PostgreSQL. Недоступность OKX или Bybit не переводит готовность в ошибку. База недоступна — `503` и `databaseReady: false`. Свежесть свечей смотрят отдельно в `/health/feeds`.

## Маршруты

| Метод | Путь | Назначение |
|---|---|---|
| GET | `/health/live` | Процесс жив |
| GET | `/health/ready` | База доступна. Биржу не проверяет |
| GET | `/health/feeds` | Состояние подписок и время последнего события |
| GET | `/api/v1/exchanges` | Зарегистрированные адаптеры и режим исполнения. Соединение с биржей не опрашивается |
| GET | `/api/v1/instruments` | Инструменты. Фильтры `exchange`, `symbol` |
| GET | `/api/v1/market/candles` | Свечи из базы. Параметры `exchange`, `instrument`, `timeframe`, `fromUtc`, `toUtc` |
| POST | `/api/v1/market/candles/import` | Загрузка закрытых свечей без сети |
| POST | `/api/v1/market/candles/sync` | История через публичный адаптер выбранной биржи. Неполный ряд — `400`, в базу не пишется |
| GET | `/api/v1/strategies` | Каталог стратегий |
| POST | `/api/v1/strategies/{id}/instances` | Создать экземпляр. Ответ `201`. Отдельного изменения параметров нет |
| POST | `/api/v1/strategy-instances/{id}/start` | Запустить экземпляр |
| POST | `/api/v1/strategy-instances/{id}/stop` | Остановить новые сигналы. Открытая позиция не закрывается |
| GET | `/api/v1/strategy-instances` | Список экземпляров |
| POST | `/api/v1/backtests` | Прогон бэктеста по свечам из базы. Ответ `201` и `runId` |
| GET | `/api/v1/backtests/{id}` | Отчёт прогона |
| GET | `/api/v1/paper-accounts` | Виртуальные счета. Только чтение |
| GET | `/api/v1/orders` | Заявки. Только чтение. `tradingMode`: Backtest, Paper или Testnet |
| GET | `/api/v1/positions` | Позиции. Только чтение |
| POST | `/api/v1/risk/emergency-stop` | Включить аварийную остановку. Позицию не закрывает |
| POST | `/api/v1/risk/emergency-stop/release` | Снять аварийную остановку |

`GET /api/v1/orders` и `GET /api/v1/positions` состояние не меняют. Размер позиции и переходы заявки считаются в риск-менеджере и журнале портфеля. Пошаговый запуск OKX Paper — в [okx-paper-trading.md](okx-paper-trading.md).

Если для бэктеста нет закрытых свечей рабочего или старшего таймфрейма, сервис возвращает ошибку и не достраивает ряд.

Профиль `dotnet run` из `launchSettings.json` слушает `http://localhost:56186`. Локальный Compose публикует приложение на `http://127.0.0.1:8080`. В примерах ниже оставлен порт профиля запуска. Для Compose замените хост и порт на `127.0.0.1:8080`. `$API_KEY` — значение `Api__AdminApiKey`.

## Примеры

Проверка живости, без ключа:

```bash
curl http://localhost:56186/health/live
curl http://localhost:56186/health/ready
```

Импорт закрытых свечей:

```bash
curl -X POST http://localhost:56186/api/v1/market/candles/import \
  -H "Content-Type: application/json" \
  -H "X-Api-Key: $API_KEY" \
  -d "{\"exchange\":\"BYBIT\",\"symbol\":\"BTCUSDT\",\"timeframe\":\"1h\",\"candles\":[{\"openTimeUtc\":\"2026-01-01T00:00:00Z\",\"closeTimeUtc\":\"2026-01-01T01:00:00Z\",\"open\":100,\"high\":110,\"low\":90,\"close\":105,\"volume\":12}]}"
```

Бэктест по уже загруженным свечам. Живой ордер при этом не создаётся:

```bash
curl -X POST http://localhost:56186/api/v1/backtests \
  -H "Content-Type: application/json" \
  -H "X-Api-Key: $API_KEY" \
  -d "{\"strategyId\":\"trend-following\",\"strategyVersion\":\"0.1.0\",\"parametersJson\":\"{}\",\"exchange\":\"BYBIT\",\"instrument\":\"BTCUSDT\",\"fromUtc\":\"2026-01-01T00:00:00Z\",\"toUtc\":\"2026-02-01T00:00:00Z\",\"initialEquity\":10000,\"feeRate\":0.001,\"slippageBps\":5,\"exitOnTrendBreak\":true,\"risk\":{\"riskPerTradePercent\":0.5,\"maxDailyLossPercent\":1,\"maxOpenPositions\":2,\"maxExposurePercent\":100,\"feeRate\":0.001,\"slippageBps\":5,\"averagingDownEnabled\":false,\"maxDrawdownPercent\":10}}"
```

Аварийная остановка:

```bash
curl -X POST http://localhost:56186/api/v1/risk/emergency-stop \
  -H "Content-Type: application/json" \
  -H "X-Api-Key: $API_KEY" \
  -d "{\"reason\":\"operator\"}"
```
