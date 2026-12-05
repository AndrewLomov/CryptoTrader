# Prompt: OKX Demo Trading for CryptoTrader

Ты работаешь как команда senior-инженеров над репозиторием:

- Repository: `https://github.com/AndrewLomov/CryptoTrader`
- Базовая версия для контекста: ветка `feature/okx-multi-exchange`, commit `394c26d89bc7d02851e99b465d6a5fd104fc0616`.
- Текущий стек: C# / .NET 10, ASP.NET Core Minimal API, EF Core, PostgreSQL 16, Docker Compose, архитектура модульного монолита.

Роли при необходимости раздели на подзадачи: Senior .NET Architect, Senior C# Developer, OKX API Integration Engineer, Quantitative Developer, Database Engineer, QA Automation Engineer, DevOps Engineer, Security Engineer. Один ответственный агент должен интегрировать результаты и проверить целостность решения.

## 1. Цель

Добавить в CryptoTrader отдельный режим **OKX Demo Trading** для реальной отправки spot-заявок в демо-среду биржи OKX. Сделки должны существовать в демо-среде OKX и быть видны в её интерфейсе Demo Trading. Реальные средства и production-аккаунт использоваться не должны.

Это не переименование и не замена текущего `Paper` режима. Сохрани три чётко разграниченных понятия:

1. `Paper` — локальная симуляция CryptoTrader. Нет приватных запросов к бирже и внешних заявок.
2. `OKX Demo` — приватные запросы с Demo API Key в симуляционную среду OKX, обязательно с `x-simulated-trading: 1`.
3. `Live` — production-торговля. В рамках этой задачи она остаётся выключенной и не должна быть доступна через конфигурацию OKX Demo.

Существующий Paper Trading для Bybit и OKX должен продолжить работать без API-ключей и без изменения его семантики. Не ломай Backtest.

## 2. Сначала изучи репозиторий

До изменения кода:

1. Проверь фактические `main`, `feature/okx-multi-exchange`, активный PR и последние коммиты. Не предполагай, что указанный SHA всё ещё является HEAD.
2. Посмотри `docs/architecture.md`, `docs/okx-integration.md`, `docs/okx-api-reference-notes.md`, `docs/trading-strategy.md`, `docs/database-schema.md`, `docs/deployment.md`, ADR и текущие integration/contract tests.
3. Проследи текущие потоки `IExecutionVenue`, `ITradingClient`, `IExchangeAdapter`, `ExchangeOrderRequest`, `OrderSubmissionResult`, `TradingMode`, `PaperTradingCoordinator`, `RiskManager`, `PortfolioLedger`, `OrderRepository`, `PositionRepository` и `Program.cs`.
4. Изучи актуальную официальную документацию OKX API V5 перед реализацией. Проверь домены API именно для региона OKX-аккаунта. Не копируй слепо устаревшие URL и примеры SDK.
5. Составь короткий план реализации и список затрагиваемых проектов/миграций. После этого реализуй задачу, не ограничиваясь отчётом или рекомендациями.

Не делай merge в `main`, не удаляй существующие ветки, не выполняй force-push и не меняй настройки GitHub.

## 3. Что уже есть и чего нет

На указанной версии:

- `CryptoTrader.Exchanges.Okx` содержит публичные REST/WS market-data клиенты и `OkxTradingClient`.
- `OkxTradingClient.SubmitAsync` намеренно возвращает `LiveTradingDisabled`; `GetOrderAsync`, `CancelAsync`, `GetOpenOrdersAsync` и `GetPositionsAsync` не реализованы.
- `OkxOptions` содержит настройки публичного REST/WebSocket, но не API key, secret или passphrase.
- Текущая интеграция OKX поддерживает публичные свечи, инструменты и рыночные данные; OKX private account/trading и OKX Demo Trading не реализованы.
- Локальный Paper-контур уже использует PostgreSQL, миграции EF Core и разделение paper-счетов по бирже и quote asset.

Не выдавай текущий OKX Paper за OKX Demo. В документации и API явно показывай, какой именно режим активен.

## 4. Объём первой реализации

Первая версия должна поддерживать **только OKX Spot Demo Trading**:

- получение демо-баланса trading account;
- отправку spot market и limit заявок;
- получение статуса заявки;
- получение списка активных заявок;
- отмену заявки;
- восстановление/сверку состояния после перезапуска приложения;
- сохранение заявок, исполнений, комиссий и локального состояния в PostgreSQL;
- работу стратегий через существующий Risk Manager и execution abstractions.

Не реализовывай в этой задаче:

- production/live торговлю;
- futures / perpetual / margin / leverage;
- вывод/ввод средств, переводы, Earn и другие финансовые операции;
- перенос средств между OKX-аккаунтами;
- автоматический выбор или оптимизацию стратегий.

Spot orders должны использовать `tdMode: "cash"`. Не добавляй `posSide`, leverage или margin-параметры в spot-запросы.

## 5. Обязательная безопасность — никаких реальных заявок

Это главный критерий приёмки.

1. Для OKX Demo используй только API credentials, созданные именно в разделе Demo Trading API. Не принимай production credentials как альтернативу.
2. Для каждого приватного Demo REST-запроса передавай заголовок `x-simulated-trading: 1`. Нельзя пропускать его ни для одного endpoint, включая баланс, получение/отмену/размещение заявок.
3. Demo execution должен fail closed: отсутствует ключ/secret/passphrase, неверное имя окружения, неподдерживаемый environment, некорректная конфигурация или невозможность однозначно подтвердить Demo — приложение не должно отправлять заявки.
4. Не должно быть автоматического fallback с Demo на production, с Demo API URL на production trading client или с Demo credentials на Live.
5. Не позволяй конфигурации OKX Demo установить `x-simulated-trading: 0`. Вынеси Demo header в централизованный, протестированный auth/transport слой, а не добавляй его вручную в отдельных методах.
6. Не добавляй в проект production-переключатель, способный активировать Live. `Execution:LiveTradingEnabled` остаётся `false`; `Risk:AllowFuturesLive` и `Risk:AllowCrossMargin` остаются `false`.
7. Не запрашивай permission `Withdraw`. Для ключа достаточно минимальных прав, необходимых текущему функционалу (Read/Trade).
8. Не записывай API key, secret, passphrase, подпись, Authorization headers или полные приватные request headers в логи, метрики, исключения, таблицы, тестовые snapshots и трассировки.
9. Для неизвестного состояния заявки после network timeout не отправляй её повторно вслепую. Сначала выполни reconcile по `clOrdId`/order id. Идемпотентность обязательна.
10. Не включай настоящие OKX credentials ни в YAML, ни в appsettings, ни в Git, ни в fixtures. Все credentials поступают через переменные окружения/секреты.

Добавь startup validation с понятными сообщениями без утечки секретов. Если Demo включён, но хотя бы один обязательный credential отсутствует, приложение должно завершиться с безопасной ошибкой до начала исполнения.

## 6. OKX API: аутентификация и Demo transport

Реализуй отдельный приватный OKX REST transport/authenticator. Соблюдай актуальную официальную схему подписи OKX V5:

- timestamp в формате UTC ISO-8601 с миллисекундами;
- prehash = `timestamp + METHOD + requestPath + body`;
- HMAC-SHA256 с API Secret;
- Base64 для `OK-ACCESS-SIGN`;
- заголовки `OK-ACCESS-KEY`, `OK-ACCESS-SIGN`, `OK-ACCESS-PASSPHRASE`, `OK-ACCESS-TIMESTAMP`;
- для Demo обязательно `x-simulated-trading: 1`.

Для GET body — пустая строка; в подпись должен попадать ровно тот request path с query string, который отправляется. Для POST подпись строится по фактически отправляемому JSON body. Не сериализуй body второй раз после подписи и не меняй форматирующие байты между signing и отправкой.

Синхронизируй время с публичным endpoint OKX при необходимости. Обрабатывай timestamp skew, rate limits, HTTP ошибки и OKX `code`/`msg`/`sCode`/`sMsg` предсказуемо. Повторяй только безопасные read-запросы и только после оценки идемпотентности. Для place order используй отдельный reconcile path.

Минимально необходимые V5 методы (проверь точные текущие схемы/параметры по официальной документации):

- `GET /api/v5/account/balance` — чтение торгового баланса;
- `POST /api/v5/trade/order` — создание spot заявки;
- `GET /api/v5/trade/order` — детали заявки;
- `GET /api/v5/trade/orders-pending` — активные заявки;
- `POST /api/v5/trade/cancel-order` — отмена заявки.

Для spot order используй `instId`, `tdMode: "cash"`, `clOrdId`, `side`, `ordType`, `sz` и для limit заявки `px`. Сверяй точные правила для `sz`, `px`, min size, tick size и lot size с instrument metadata. Применяй Decimal и форматирование без экспоненциальной записи. Не округляй объём/цену в сторону, которая улучшает риск-профиль сделки.

Региональная конфигурация:

- REST demo использует REST-домен, соответствующий региону OKX-аккаунта; Demo идентифицируется симуляционным ключом и `x-simulated-trading: 1`, а не произвольным выдуманным `/demo` path.
- Для приватного WebSocket используй отдельный Demo WS endpoint, соответствующий региону; не подключай приватный канал к production WS адресу.
- Текущий public market-data WS можно оставить на публичном market-data endpoint; он не требует Demo credentials. Не ломай работающие public market feeds.
- URL для глобального домена в примере YAML — только стартовый пример. Должна быть возможность переопределить REST/WS hosts переменными окружения для региона аккаунта. В документации подчеркни необходимость свериться с текущей официальной таблицей OKX Demo Trading Services.

Сделай отдельные конфигурационные поля для публичных и приватных endpoint-ов, чтобы нельзя было случайно заменить public market data endpoint на demo private endpoint.

## 7. Архитектура исполнения

Не помещай HMAC, HTTP, JSON OKX или secret handling в Domain/Application.

Ожидаемое разделение ответственности:

- Domain: только доменные сущности и инварианты заявки/сделки/торгового режима, без HTTP и OKX DTO.
- Application: сценарии execution, risk approval, reconciliation и порты приватного account/trading клиента.
- `CryptoTrader.Exchanges.Okx`: реализация Demo REST transport, signing, OKX DTO/mappers, error mapper и торгового клиента.
- Infrastructure: EF Core и репозитории/сохранение состояния.
- Host: DI, configuration binding/validation, admin API и background reconciliation.

Используй текущие абстракции, но не пытайся протащить Demo через локальный Paper fill. Если текущие `IExecutionVenue`/`ITradingClient` недостаточны, расширь их минимально и обоснуй контракт. Не делай интерфейс, содержащий методы, которые у других бирж будут молча возвращать фиктивный успех.

Чётко раздели persistent state по как минимум `(exchange, trading mode/environment, quote asset)` или эквивалентному ключу. Paper account и OKX Demo account не должны делить cash, positions, orders, PnL или checkpoints.

Сохрани существующие свойства:

- Risk Manager — единая точка допуска заявки;
- Emergency Stop должен блокировать новые заявки в Demo так же, как в Paper;
- повторная обработка события не должна удваивать исполнение;
- неизвестное состояние заявки должно оставаться явно неизвестным до reconcile;
- stale candle не должен менять equity/PnL/mark/сигналы/исполнение;
- на Demo не отправлять заявки при незакрытой свече.

Если OKX принял заявку, но приложение упало до сохранения подтверждения, после перезапуска приложение должно найти её по `clOrdId` и восстановить локальное состояние без второго ордера.

## 8. Конфигурация и тестовый YAML

Добавь поддерживаемую конфигурационную секцию и пример Compose override. Точные имена секций можно адаптировать к существующему Options pattern, но YAML ниже — целевой контракт. Если меняешь имена, синхронно обнови пример, startup validation, тесты и документацию.

Создай файл `deploy/docker-compose.okx-demo.yml` (или эквивалентный корректный override для текущего Compose). Он должен работать совместно с существующим `deploy/docker-compose.yml` и не заменять основной compose-файл.

### Тестовый Compose YAML

```yaml
# deploy/docker-compose.okx-demo.yml
# Запускать вместе с основным docker-compose.yml.
# Credentials задаются в deploy/.env; не коммитить реальные значения.

services:
  postgres:
    volumes:
      # Важно: тот же именованный volume, что и в основном compose.
      - cryptotrader-postgres:/var/lib/postgresql/data

  cryptotrader:
    environment:
      # Testnet используется как не-production execution mode.
      # Если в доменной модели требуется отдельное имя Demo, выбери его осознанно
      # и согласованно обнови enum, EF mapping, API contracts и tests.
      Execution__Mode: Testnet
      Execution__LiveTradingEnabled: "false"

      # Demo включается только отдельным явным флагом.
      Okx__Trading__Enabled: "true"
      Okx__Trading__Environment: Demo
      Okx__Trading__RestBaseUrl: "${OKX_REST_BASE_URL:-https://openapi.okx.com}"
      Okx__Trading__PrivateWebSocketUrl: "${OKX_DEMO_PRIVATE_WS_URL:-wss://wspap.okx.com/ws/v5/private}"

      # Значения берутся из deploy/.env. Никогда не хранить credentials в YAML.
      Okx__Trading__ApiKey: "${OKX_DEMO_API_KEY:?Set OKX_DEMO_API_KEY in deploy/.env}"
      Okx__Trading__SecretKey: "${OKX_DEMO_SECRET_KEY:?Set OKX_DEMO_SECRET_KEY in deploy/.env}"
      Okx__Trading__Passphrase: "${OKX_DEMO_PASSPHRASE:?Set OKX_DEMO_PASSPHRASE in deploy/.env}"

      # Не разрешать futures/margin; live флаг выше всегда false.
      Risk__AllowFuturesLive: "false"
      Risk__AllowCrossMargin: "false"

      # Trend Following по умолчанию оценивает 1h свечу с контекстом 4h.
      # На текущем appsettings.json OKX подписка настроена только на 1h.
      # Индекс 2 соответствует OKX BTC-USDT в базовом appsettings; проверь
      # фактический массив и обнови индекс/конфигурацию при изменении файла.
      MarketData__Subscriptions__2__Timeframes__0: "1h"
      MarketData__Subscriptions__2__Timeframes__1: "4h"

      # Миграции применяются приложением к той же PostgreSQL базе.
      Persistence__ApplyMigrationsOnStartup: "true"

volumes:
  cryptotrader-postgres:
    name: cryptotrader-postgres
```

В `deploy/.env.example` добавь только пустые/очевидно фиктивные placeholders и пояснения:

```dotenv
# Только Demo API Key, созданный внутри OKX Demo Trading API.
# Настоящие значения хранятся только локально в deploy/.env (gitignored).
OKX_DEMO_API_KEY=replace-me
OKX_DEMO_SECRET_KEY=replace-me
OKX_DEMO_PASSPHRASE=replace-me

# Выбрать host, соответствующий региону OKX-аккаунта.
# Примеры ниже не универсальны для всех регионов/аккаунтов.
OKX_REST_BASE_URL=https://openapi.okx.com
OKX_DEMO_PRIVATE_WS_URL=wss://wspap.okx.com/ws/v5/private
```

Проверь, что `deploy/.env` действительно игнорируется git и не копируется в Docker image. Не копируй секреты в appsettings.

### Требование к PostgreSQL volume

В текущем `deploy/docker-compose.yml` уже есть named volume `cryptotrader-postgres`, смонтированный в `/var/lib/postgresql/data`. Сохрани именно его имя и mount path, не создавай новый volume для Demo и не используй ephemeral `tmpfs` или контейнерный writable layer.

Проверить обязательно:

1. `docker compose -f docker-compose.yml -f docker-compose.okx-demo.yml up --build` запускает тот же PostgreSQL data volume.
2. Применение EF migrations не стирает старые данные.
3. После `docker compose down` и повторного `up` стратегии, заявки, сделки, balances/snapshots, checkpoints и audit data (если соответствующие сущности добавлены) остаются в БД.
4. После удаления/пересоздания только контейнера PostgreSQL данные остаются.
5. Не использовать `docker compose down -v` в обычном runbook. Отдельно и ясно документировать, что `-v` удаляет БД volume.
6. Добавить шаги проверки `docker volume inspect cryptotrader-postgres` и проверки данных до/после перезапуска.

Не нужно переносить PGDATA в host bind mount: именованный volume — требуемый вариант для этого проекта.

## 9. Оркестрация заявки и reconciliation

Сделай надёжный жизненный цикл заявки:

1. Закрытая свеча поступила и прошла stale/future checks.
2. Strategy оценила историю и сформировала сигнал.
3. Risk Manager одобрил заявку и рассчитал размер с учётом ограничений и доступного Demo balance.
4. До внешнего вызова сохраняется локальный intent/outbox или эквивалентная запись с детерминированным `clOrdId` и статусом `PendingSubmission`.
5. Отправляется запрос в OKX Demo.
6. Подтверждение/отказ/неизвестный результат сохраняется транзакционно насколько это возможно.
7. Статус ордера и fills сверяются через REST polling и/или приватный Demo WS.
8. После рестарта выполняется reconciliation локальных открытых/неизвестных заявок с Demo account.

Не считай ответ об успешном приёме заявки доказательством полного fill. Разделяй `accepted`, `partially filled`, `filled`, `canceled`, `rejected`, `unknown`/эквивалентные состояния. Учитывай частичные fills, комиссии и валюту комиссии. Сохраняй exchange order id и client order id.

Если Demo WS не реализуется в MVP, REST polling должен быть достаточным для восстановления статусов; это решение объясни в ADR. Не делай вид, что private WS уже работает.

Для market orders учитывай, что фактическая цена/объём исполнения неизвестны до прихода fills. Не используй последнюю свечную цену как фактическую цену Demo fill.

## 10. API и наблюдаемость

Сохрани `X-Api-Key` для внутренних `/api/v1/*` административных endpoint-ов.

Добавь/расширь только необходимые endpoint-ы для:

- просмотра текущего execution environment (обязательно возвращать `Paper` или `OKX Demo`, без credentials);
- просмотра состояния подключения и последнего успешного private API call;
- чтения баланса Demo;
- просмотра Demo orders/fills/positions (spot positions — если модель требует их представления);
- ручного reconcile безопасным read-only запросом.

Не добавляй endpoint, который может переключить Demo -> Live. Не отдавай через API настройки с секретами. Отображай ошибки OKX с кодами и безопасным сообщением, но без подписей и credentials.

Добавь метрики для private API health, запросов, latency, rate-limit responses, order states и reconcile. Labels не должны включать API key, passphrase, полный client order ID или другие секреты.

## 11. Стратегии: не менять смысл текущей версии

В репозитории сейчас одна встроенная стратегия `trend-following` версии `0.1.0`. Не называй её auto-generated или AI strategy.

Текущая схема:

- Strategy instance создаётся с `strategyId`, инструментом и `parametersJson`, сохраняется в БД и запускается отдельным API вызовом.
- При поступлении подходящей закрытой свечи Coordinator находит `Running` instances этого инструмента, строит `StrategyContext` из закрытой истории, вызывает `ITradingStrategy.EvaluateAsync`, передаёт сигналы в Risk Manager.
- Для `trend-following` используются EMA 50/200 на старшем таймфрейме, RSI 14 и ATR 14 на рабочем, RSI crossover threshold 40, stop 2x ATR, take profit 4x ATR (если параметр TP > 0). Выход генерируется при сломе старшего тренда.
- `MarketData:DefaultTimeframes` по умолчанию равен `[1h, 4h]`; 4h — следующий старший период для 1h. Но ingest хранит только настроенные `MarketData:Subscriptions`: текущая OKX-подписка в `appsettings.json` содержит только 1h. Для сигналов этой стратегии необходимо отдельно получать/сохранять 4h свечи; добавь обе подписки и проверяй готовность нужной истории.
- В текущей модели `StrategyInstance` не сохраняет рабочий timeframe: coordinator выбирает запущенные instances только по инструменту и может вызвать тот же instance для каждого таймфрейма этого инструмента. Не скрывай это ограничение. Предложи минимальное явное поле `WorkingTimeframe` (с миграцией/API/tests), если корректная изоляция instance по таймфрейму требуется для безопасного Demo запуска.
- Параметры хранятся в `ParametersJson`; создание другой конфигурации сейчас означает создание новой StrategyInstance. Существующего механизма автоматического parameter optimizer/online learning нет.
- На каждой новой допустимой закрытой свече стратегия переоценивается по доступной истории. Это пересчёт индикаторов/сигналов, а не обучение модели.

Для этой задачи не добавляй автоматическую оптимизацию стратегии. Убедись, что Demo execution использует тот же сигнал и risk approval path, что и Paper, но другой execution adapter/venue. Backtest и Paper должны остаться детерминированными.

## 12. Тестирование

Все automated tests должны работать без настоящих API keys и без реальных вызовов OKX. Используй `HttpMessageHandler`/transport abstraction, WebSocket fake при необходимости и fixtures с обезличенными/синтетическими ответами.

Обязательные тесты:

### Auth и Demo isolation

- Проверка подписи OKX на фиксированном timestamp, method, request path/query, body и secret.
- Проверка Base64 HMAC-SHA256.
- Проверка, что каждый private Demo REST request содержит `x-simulated-trading: 1`.
- Проверка, что production/live header `0` невозможно выставить через Demo options.
- Проверка, что отсутствие любого credential блокирует старт Demo execution.
- Проверка, что production credentials не подставляются fallback-ом.
- Проверка, что логи и exceptions не содержат secret/passphrase/signature.
- Проверка на разных региональных base URL без смены Demo semantics.

### Trading lifecycle

- успешная отправка market и limit spot orders;
- min size, tick size, lot size и Decimal precision;
- rejected order;
- частичный fill и полный fill;
- cancel и гонка cancel/fill;
- duplicate candle / duplicate signal / повторный API вызов не создаёт второй ордер;
- timeout после отправки: сначала reconcile по `clOrdId`, не отправлять повторно;
- перезапуск приложения с pending/unknown/open order;
- аварийный стоп запрещает новые заявки;
- отсутствие средств и несовпадающий quote asset;
- stale/future candle не создаёт заявки.

### Database / Docker

- EF migration up/down strategy (если downgrade поддерживается; иначе документируй forward-only recovery);
- integration tests PostgreSQL 16 через Testcontainers;
- независимость Paper и OKX Demo счетов/ордеров;
- persistence после перезапуска приложения и пересоздания контейнера при сохранном `cryptotrader-postgres` volume;
- тест, который демонстрирует, что обычный `docker compose down` не удаляет named volume. Не запускать тест, удаляющий developer volume.

### Regression

- весь существующий Domain/Application/Strategies/Backtesting/Architecture/Exchange Contract test suite;
- `dotnet format CryptoTrader.slnx --verify-no-changes`;
- `dotnet build CryptoTrader.slnx -c Release`;
- Integration tests с PostgreSQL 16.

CI не должен использовать реальные secrets, реальные Demo API и тем более production API. Реальный smoke test OKX Demo — отдельный opt-in manual checklist вне CI.

## 13. Acceptance criteria

Задача готова, когда:

- `Paper` работает как раньше и остаётся локальной симуляцией;
- OKX Demo может получить реальный Demo balance и создать тестовый spot order, который отображается в OKX Demo UI;
- каждая private REST request имеет `x-simulated-trading: 1`;
- в коде отсутствует production/live fallback;
- fills/fees/order states надёжно переносятся в локальную БД;
- повторная обработка не удваивает order/fill;
- приложение может восстановить локальное состояние после рестарта;
- PostgreSQL использует named volume `cryptotrader-postgres` и данные сохраняются после `down` + `up` без `-v`;
- старые тесты и новые тесты проходят;
- добавлены документы: setup guide, runbook, security notes, ADR о выборе execution model;
- итоговый отчёт включает commit SHA, список изменённых файлов, миграции, команды запуска, результаты CI и ограничения реализации.

## 14. Команды запуска, которые должны быть описаны в документации

После реализации пользователь должен иметь возможность:

```bash
cd deploy
cp .env.example .env
# В deploy/.env вручную заполнить OKX_DEMO_API_KEY,
# OKX_DEMO_SECRET_KEY, OKX_DEMO_PASSPHRASE и локальный Api__AdminApiKey.

docker compose -f docker-compose.yml -f docker-compose.okx-demo.yml config
docker compose -f docker-compose.yml -f docker-compose.okx-demo.yml up --build
```

Проверить:

```bash
docker compose -f docker-compose.yml -f docker-compose.okx-demo.yml ps
docker compose -f docker-compose.yml -f docker-compose.okx-demo.yml logs -f cryptotrader
docker volume inspect cryptotrader-postgres
curl http://127.0.0.1:8080/health/ready
```

Документация должна отдельно пояснять, как получить Demo API Key в OKX UI и как выбрать региональный API host. Никогда не просить пользователя вставлять ключи в чат или PR.

## 15. Итоговый формат работы

В конце выдай:

1. краткое архитектурное решение и пояснение, чем OKX Demo отличается от текущего Paper;
2. перечень изменённых файлов и новых миграций;
3. точную конфигурацию запуска и пример `.env` без реальных секретов;
4. подтверждение, что PostgreSQL использует persistent named volume `cryptotrader-postgres`;
5. команды запуска/остановки и проверки состояния;
6. результаты build, unit, integration, architecture, contract tests и format;
7. список известных ограничений и дальнейших задач;
8. отдельное подтверждение: **CI не отправлял ни одной реальной заявки и не использовал production API**.

Не заявляй об успешном Demo smoke test, если он не выполнялся на реальном OKX Demo аккаунте. Не заявляй о сохранении данных, если не проверил volume после перезапуска.
