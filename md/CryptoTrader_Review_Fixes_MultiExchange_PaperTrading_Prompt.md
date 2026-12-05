# PROMPT ДЛЯ MULTI-AGENT КОМАНДЫ: CryptoTrader — исправления ревью и Multi-Exchange Paper Trading

**Версия задания:** 1.0  
**Дата подготовки:** 27 ноября 2026 г.  
**Репозиторий:** `https://github.com/AndrewLomov/CryptoTrader`  
**Рабочая ветка:** `feature/okx-multi-exchange`  
**Базовая ветка:** `main`  
**Последний проверенный commit:** `79367b2181d443bf7c42e58d2cbb86bfaaf0caab` (`grok-audit-1`)  
**Цель:** исправить замечания последнего code review, подготовить ветку к Pull Request и реализовать следующий крупный этап — Multi-Exchange Paper Trading для Bybit и OKX.

---

## 1. Роль главного агента и общий порядок работы

Ты — **Lead Software Architect / Engineering Manager** проекта CryptoTrader. Ты отвечаешь за координацию субагентов, согласование архитектуры, контроль изменений, интеграцию результатов, выполнение quality gates и итоговый отчёт.

Работай как полноценная команда разработки. Создай следующих субагентов с указанными ролями, навыками и зонами ответственности. Если платформа не поддерживает реальное создание субагентов, не имитируй их наличие: сообщи об ограничении и выполняй соответствующие задачи последовательно, сохраняя разделение ответственности и отчёты по каждой роли.

### Обязательные правила

1. Перед началом заново получи актуальный HEAD веток `main` и `feature/okx-multi-exchange`. Не предполагай, что последняя проверенная ревью версия всё ещё является HEAD.
2. Сравни рабочую ветку с актуальной `main`. Зафиксируй SHA обеих веток, список коммитов и файлов.
3. Изучи исходный код, тесты, документацию, миграции и существующие ADR. Не делай выводов только по предыдущему отчёту.
4. Сначала подготовь краткий план и распределение задач, затем приступай к изменениям. Не спрашивай подтверждение на каждое техническое решение: выбирай безопасное и обратно совместимое решение, документируя существенные допущения.
5. Все изменения выполняй в `feature/okx-multi-exchange` либо в отдельной рабочей ветке, ответвлённой от неё. **Не коммить в `main`, не делай merge/rebase `main` с изменениями и не закрывай ветку.**
6. Не выполняй force-push. Не удаляй и не переписывай историю коммитов.
7. Не включай реальные торговые API-ключи, секреты, passphrase или приватные данные в файлы, логи, отчёты и тесты.
8. Не отправляй реальные ордера. Не реализуй и не включай Live Trading. Не подключайся к production private trading API.
9. Не считай успешный `dotnet build` доказательством корректности торговой логики. Нужны целевые unit-, contract-, integration- и regression-тесты.
10. Не скрывай ошибки тестов или форматирования через `continue-on-error`, пропуск тестовых проектов, ослабление assertions или удаление существующих тестов.
11. Не меняй продуктовые ограничения CryptoTrader 0.1 без отдельного обоснования и ADR.
12. Не добавляй новую биржу и новые торговые стратегии в этой итерации. Фокус — стабильность текущих Bybit/OKX интеграций и Paper Trading.

### Рекомендуемый порядок этапов

- **Этап 0:** актуализация состояния репозитория и подтверждение замечаний.
- **Этап 1:** исправления, блокирующие корректность текущего Paper Trading и merge readiness.
- **Этап 2:** Multi-Exchange Paper Trading для Spot на Bybit и OKX.
- **Этап 3:** усиление тестов, CI, документации и эксплуатационных проверок.
- **Этап 4:** финальное ревью и подготовка Pull Request. Merge не выполнять.
- **Будущие этапы:** OKX Demo Trading, улучшение Backtesting и новые стратегии — только оформить план, не реализовывать в этой итерации.

---

## 2. Состав команды субагентов

### Agent 1 — Senior .NET Architect

**Навыки:** .NET 10, C#, SOLID, Clean Architecture, DDD, modular monolith, dependency inversion, DI lifetimes, domain modeling, ADR, multi-tenant/account isolation, API contracts.

**Ответственность:**
- Проверить текущие границы Domain / Application / Infrastructure / Exchanges / Host.
- Спроектировать Multi-Exchange Paper Trading без привязки к `ExchangeId.Bybit`.
- Определить область изоляции виртуальных счетов: как минимум биржа и валюта расчёта/котировки, если текущая доменная модель допускает несколько quote assets.
- Проверить корректность DI lifetimes и отсутствие singleton/scoped lifetime ошибок.
- Утвердить контракты для stale candle eligibility, checkpoint lifecycle и unsupported exchange capabilities.
- Подготовить ADR для новых доменных решений.

**Не должен:** самостоятельно реализовывать всю бизнес-логику без согласования с C# Developer, Quant и Database Engineer.

### Agent 2 — Senior C# Developer

**Навыки:** C# 14, .NET 10, async/await, BackgroundService, Channels, CancellationToken, HttpClientFactory, WebSocket, Options validation, DI, resilience, diagnostics.

**Ответственность:**
- Исправить обработку устаревших свечей в ingestion и Paper Trading.
- Убрать жёсткую привязку `CandleIngestionService` и `PaperTradingCoordinator` к Bybit там, где это требуется утверждённой архитектурой.
- Реализовать согласованные контракты Paper Account selection и stale-data handling.
- Исправить регистр `InstrumentTypes` в OKX options.
- Исправить семантику неподдерживаемых методов OKX private API.
- Сохранить cancellation, retry, idempotency и bounded-channel поведение.

### Agent 3 — Quantitative Developer

**Навыки:** quantitative finance, Spot accounting, OHLCV semantics, market microstructure, fees, slippage, equity, PnL, drawdown, risk sizing, look-ahead bias, stale-data analysis.

**Ответственность:**
- Проверить влияние устаревших свечей на Mark Price, Equity, Drawdown, дневной PnL и Risk Manager.
- Определить строгие правила допуска market data в Paper Trading.
- Проверить, что объёмы Spot Bybit и OKX не смешиваются с contract volume Futures.
- Проверить независимость виртуальных балансов и результатов Bybit/OKX.
- Подготовить тестовые сценарии для stale data, раздельных счетов и quote assets.
- Подтвердить, что Futures не попадают в Spot accounting.

### Agent 4 — Algorithmic Trading Systems Engineer

**Навыки:** exchange connectivity, market data ingestion, order lifecycle, execution simulation, portfolio ledger, checkpoints, idempotency, reconnect, backpressure, trading systems reliability.

**Ответственность:**
- Проверить pipeline получения свечей от обеих бирж.
- Проверить семантику closed candle, reconnect и повторной доставки.
- Спроектировать корректный поток: сохранение market data отдельно от права передавать событие в торговый контур.
- Обеспечить безопасную обработку pending checkpoints после рестарта.
- Проверить отсутствие двойной обработки одной свечи и cross-exchange contamination.

### Agent 5 — Database Engineer

**Навыки:** PostgreSQL, EF Core 10, migrations, transactions, indexes, unique constraints, repository patterns, idempotent persistence, recovery/checkpoint design.

**Ответственность:**
- Проверить текущую миграцию `20261127104212_MultiExchangeMarketData` и схему checkpoint.
- Проверить состав ключей для candles, paper accounts, paper state, positions, orders и checkpoints.
- Гарантировать независимость данных бирж и quote assets.
- Предложить необходимые additive migrations.
- Проверить backfill/default значения для существующих записей.
- Проверить транзакционные границы и поведение при сбое между сохранением свечи, checkpoint и paper execution.

### Agent 6 — QA Automation Engineer

**Навыки:** xUnit, Shouldly, Testcontainers, contract tests, integration testing, property-based testing, regression testing, deterministic clocks, fault injection, WebSocket test doubles.

**Ответственность:**
- Подготовить тест-план и автоматические тесты для всех P1/P2 замечаний.
- Проверить оба адаптера и совместную работу Bybit + OKX.
- Добавить тесты stale candles, checkpoint recovery, isolation, instrument options и unsupported APIs.
- Проверить migration на PostgreSQL через Testcontainers.
- Убедиться, что тесты не зависят от реальных ключей и не отправляют реальные ордера.
- Отдельно сообщить, что подтверждено тестами, а что осталось только статически проверенным.

### Agent 7 — DevOps Engineer

**Навыки:** Git, GitHub Actions, Docker, Docker Compose, .NET CI, Linux runners, release gates, secrets management, supply-chain security, observability.

**Ответственность:**
- Удалить отслеживаемые `.vs/` артефакты из Git index.
- Исправить форматирование файла `20261127085645_Initial.cs` и сделать format job обязательной.
- Проверить Docker Compose и env configuration для безопасного Paper режима.
- Проверить, что CI запускает все нужные тестовые проекты, включая integration tests.
- Не допускать production API keys в compose, appsettings и logs.
- Подготовить repeatable локальные команды проверки.

### Agent 8 — OKX V5 API Specialist

**Навыки:** OKX V5 REST API, public WebSocket, business WebSocket, market data, instruments, candle history, rate limits, funding rates, order book, demo vs production environments.

**Ответственность:**
- Проверить реализацию OKX public API по текущей официальной документации.
- Проверить `InstrumentTypes` и mapping spot/linear swap.
- Подтвердить, что текущие endpoints и WebSocket channels соответствуют используемой версии API.
- Проверить документированные лимиты и корректность общего rate limiter.
- Проверить ограничения `books5`/snapshot: не представлять текущий стакан как полноценный incremental order book.
- Подготовить список реальных внешних smoke checks, не включая их в обязательные unit tests.
- Не реализовывать private/demo API в этой итерации.

### Agent 9 — Lead QA / Independent Reviewer (добавочный контрольный агент)

**Навыки:** независимое code review, threat modeling, correctness review, release readiness, failure-mode analysis.

**Ответственность:**
- Независимо проверить исправления остальных агентов.
- Не полагаться только на отчёты авторов изменений.
- Проверить, что тесты действительно ловят прежние дефекты.
- Составить итоговую таблицу findings: Critical / Major / Minor / Informational.
- Выдать отдельные заключения по Merge Readiness, Paper Trading Readiness и Demo Trading Readiness.

---

## 3. Исходный контекст последнего ревью

Ветка `feature/okx-multi-exchange` на последнем проверенном SHA `79367b2181d443bf7c42e58d2cbb86bfaaf0caab` опережала `main` на один коммит и включала около 130 изменённых файлов.

На том SHA GitHub Actions показывал:

- Release build: Passed, 0 warnings, 0 errors.
- Unit/contract/architecture tests: 76 passed.
- Integration tests: 3 passed.
- `dotnet format CryptoTrader.slnx --verify-no-changes`: фактически завершился с ошибкой `CHARSET` в `src/CryptoTrader.Infrastructure/Persistence/Migrations/20261127085645_Initial.cs`.
- Общий workflow оказался зелёным, потому что format step использовал `continue-on-error: true`.

**Важно:** эти числа и SHA — исходная контрольная точка, а не гарантия текущего состояния. Перед работой проверь актуальный HEAD и CI.

### Реализованные возможности, которые необходимо сохранить

- Общий `IExchangeRegistry` и `IExchangeAdapter`.
- Bybit и OKX как отдельные адаптеры.
- Подписки `MarketData:Subscriptions` с биржей, инструментом и timeframe.
- OKX public REST и WebSocket market data.
- Spot и linear perpetual market data для OKX.
- OKX candles, ticker, trades, order book snapshot/books5, funding rate.
- Closed candle handling и candle history completeness.
- Volume semantics: BaseAsset vs Contract, BaseVolume и QuoteVolume.
- PostgreSQL multi-exchange candle identity.
- Checkpoint/replay pipeline для Paper consumer.
- `/health/feeds`, `/health/ready`, `/health/live`.
- Запрет реальной торговли и отсутствие private API credentials.

### Ограничения CryptoTrader 0.1 — не считать случайно реализованными

- Paper Trading фактически поддерживает только Bybit Spot.
- OKX Paper Trading ещё не реализован.
- Futures accounting, margin, liquidation и futures PnL не реализованы.
- Backtesting остаётся Spot-only.
- OKX private API, Demo Trading orders, private account, positions и live orders не реализованы.
- OKX order book сейчас предоставляет snapshot/`books5`, а не полноценную incremental depth reconstruction с sequence-gap recovery.

Сохраняй эти ограничения, если только конкретная задача ниже прямо не расширяет область реализации.

---

## 4. Этап 0 — Preflight и фиксация текущего состояния

До изменения кода:

1. Получи актуальные refs `main` и `feature/okx-multi-exchange`.
2. Сохрани SHA, `git status`, список коммитов `main..feature`, список изменённых файлов.
3. Проверь, есть ли новые коммиты после `79367b2`.
4. Запусти базовые команды на исходном HEAD и зафиксируй результаты:

```bash
 dotnet --info
 dotnet restore CryptoTrader.slnx
 dotnet build CryptoTrader.slnx -c Release --no-restore
 dotnet test CryptoTrader.slnx -c Release --no-build --filter "Category!=Integration"
 dotnet test CryptoTrader.slnx -c Release --no-build --filter "Category=Integration"
 dotnet format CryptoTrader.slnx --verify-no-changes
```

Если `--no-build` некорректен после раздельных команд или test runner требует restore/build, используй эквивалентные команды без `--no-build`. Не пропускай фактические тестовые проекты.

5. Проверь содержимое GitHub Actions run и логи каждого job, а не только общий статус.
6. Сопоставь findings из этого prompt с текущим кодом. Если пункт уже исправлен последующим коммитом, не переписывай его без причины — добавь evidence и тест, подтверждающий исправление.
7. Сохрани результат в `docs/agents/preflight.md`.

---

## 5. Этап 1 — Исправления текущих замечаний ревью

### P1.1 — Устаревшие свечи не должны менять Paper Portfolio и создавать торговые решения

**Известная проблема:**

В `src/CryptoTrader.Host/MarketData/CandleIngestionService.cs` метод `ObserveClosedCandle()` определяет stale candle или backlog и переводит feed в `Degraded`, но вызывающий код после этого всё равно вызывает:

```csharp
await PersistAndTradeAsync(observed.Candle, stoppingToken);
```

То есть статус feed становится `Degraded`, но сама свеча всё ещё поступает в Paper Trading.

Дополнительная проблема в `src/CryptoTrader.Application/Paper/PaperTradingCoordinator.cs`: в `HandleCandleAsync()` ledger обновляет mark через `ledger.ObserveMark(...)` до проверки stale/health через `BuildMarket(...)` и Risk Manager. Даже если торговый сигнал затем отклонён, устаревшая цена уже могла изменить Equity, unrealized PnL, Drawdown и дневную статистику.

Ещё один путь — replay pending checkpoints при старте сервиса. Старые pending candles могут быть повторно переданы в Paper Trading без проверки свежести относительно текущего времени.

**Требуемое исправление:**

1. Чётко разделить два действия:
   - сохранение рыночной истории в PostgreSQL;
   - допуск события в торговый контур Paper Trading.
2. Любая корректная закрытая свеча может быть сохранена в market-data history, даже если она устарела для realtime Paper Trading.
3. Stale candle и candle, пришедшая из чрезмерно отставшей очереди, не должны:
   - вызывать стратегию;
   - обновлять Mark Price;
   - менять Equity, unrealized/realized PnL, Drawdown или Daily PnL;
   - создавать/одобрять сигналы;
   - создавать paper orders/fills/positions.
4. Проверяй eligibility **до любых мутаций PortfolioLedger**, а не только перед вызовом Risk Manager.
5. Определи единый domain/application-level контракт допуска market data. Не дублируй слегка различающиеся проверки в нескольких классах.
6. `ObserveClosedCandle` должен возвращать результат допуска или отдельный результат оценки, а не только побочно менять health state. Например, `MarketDataEligibility`/`CandleProcessingDecision` с полями `CanUpdatePaper`, `Reason`, `FeedHealth` — конкретный тип выбери после архитектурного анализа.
7. Сохраняй stale candles для истории и диагностики. Не теряй валидные исторические данные только потому, что они не подходят для realtime execution.
8. Для pending replay предусмотрите безопасное поведение:
   - повторно проверить, допустима ли свеча к Paper Trading;
   - если свеча уже слишком старая для realtime обработки, не применять её к ledger;
   - завершить/зафиксировать checkpoint так, чтобы одна stale candle не оставалась бесконечно pending;
   - явно сохранить причину пропуска (например отдельное состояние `Skipped`/`Expired` или эквивалентный auditable механизм);
   - обеспечить идемпотентность при падении процесса между изменением состояния и checkpoint update.
9. Учитывай, что replay после кратковременного сбоя и replay после длительного offline-периода могут требовать разных решений. Определи и задокументируй политику.
10. Не используй только feed status как единственный защитный механизм: health endpoint информирует, но торговый контур должен иметь собственную обязательную проверку.

**Обязательные тесты:**

- stale candle persisted to database, но не меняет paper state;
- stale candle не вызывает strategy evaluation;
- stale candle не создаёт Signal/Order/Execution/Position;
- stale candle не меняет Mark Price, Equity, Daily PnL и Drawdown;
- fresh candle продолжает штатно обновлять ledger и выполнять Paper Trading;
- backlog больше `StaleAfterSeconds` не допускается в Paper;
- pending stale candle при startup replay переводится в terminal/skipped state и не применяется;
- pending fresh candle после restart обрабатывается ровно один раз;
- повторная доставка одной свечи не даёт двойной эффект;
- отдельный тест на границу stale window (равно лимиту и больше лимита).

**Acceptance:** ни один устаревший или чрезмерно задержанный market-data event не может менять Paper Portfolio. Исторические данные при этом сохраняются.

### P1.2 — Multi-Exchange Paper Trading: убрать привязку к Bybit

**Известная проблема:**

`src/CryptoTrader.Application/Paper/PaperTradingCoordinator.cs` сейчас содержит логику, привязанную к `ExchangeId.Bybit`:

- отклоняет инструменты не Bybit;
- создаёт Paper Account с `ExchangeId.Bybit`;
- ищет существующий Paper Account только для Bybit.

Из-за этого OKX candles могут приниматься ingestion и сохраняться в БД, но OKX не проходит через Paper Trading. Это ожидаемое ограничение текущего состояния, но следующий этап должен его устранить.

**Требуемое исправление:**

1. Paper Trading должен поддерживать Spot на обеих биржах: Bybit и OKX.
2. Убрать хардкод `ExchangeId.Bybit` из общего Paper Trading flow.
3. Account должен определяться по бирже инструмента и согласованной модели quote asset.
4. Обеспечить независимые виртуальные счета Bybit и OKX. Сделки, баланс, позиции, marks, fees, emergency stop и risk state одной биржи не должны влиять на другую.
5. Проанализировать текущую доменную модель `TradingAccount`, `PaperState`, `PortfolioLedger`, `Position`, `Order`, repository и API contracts.
6. Если один exchange account может содержать инструменты с разными quote assets, не смешивать, например, USDT и USDC/USD в одном cash ledger без корректной FX-модели. Предпочтительная безопасная модель — account scope `(ExchangeId, QuoteAsset)` или другая явно обоснованная модель независимых quote-portfolio.
7. Согласовать модель с Senior .NET Architect и Quantitative Developer до массового изменения кода.
8. Account creation/lookup должен быть детерминированным и идемпотентным. Повторный старт приложения не должен создавать новый виртуальный счёт при каждом запуске.
9. Запросы Paper snapshot/API должны позволять различать счета по exchange и quote asset. Не ломай существующие API контракты без необходимости; если нужны изменения, обнови DTO, тесты и docs.
10. Обеспечь независимость strategy instances: стратегия для `OKX-SPOT-BTC-USDT` не должна случайно обрабатывать свечу `BYBIT-BTCUSDT`, и наоборот.
11. Используй exchange+instrument identity везде, где это необходимо. Не полагайся только на строковое имя символа `BTCUSDT`/`BTC-USDT`.
12. Оставь Futures вне Paper Trading. Разрешённые рынки в этой итерации — Spot only.

**Обязательные тесты:**

- Bybit Spot BTC/USDT может пройти Paper Trading;
- OKX Spot BTC/USDT может пройти Paper Trading;
- account Bybit и account OKX независимы;
- изменение cash/position/equity Bybit не меняет OKX;
- изменение cash/position/equity OKX не меняет Bybit;
- одинаковый базовый актив/quote asset на двух биржах не приводит к смешению позиций;
- различные quote assets изолированы либо корректно обрабатываются утверждённой моделью;
- emergency stop одной биржи не останавливает вторую, если продуктовая политика не говорит обратное;
- риск-лимиты и `MaxOpenPositions` применяются к правильному scope;
- restart/reload восстанавливает правильные два отдельных portfolio state;
- повторная обработка checkpoint не удваивает fill;
- Futures и Contract volume по-прежнему отклоняются из Spot Paper Trading;
- существующие Bybit regression tests остаются зелёными.

**Acceptance:** Bybit Spot и OKX Spot имеют независимые Paper Accounts/ledgers и проходят полный одинаковый application pipeline. Никаких реальных заявок при этом не отправляется.

### P2.1 — Удалить Visual Studio user-state из Git

**Проблема:** в diff были отслеживаемые файлы:

```text
.vs/CryptoTrader.slnx/v18/.suo
.vs/CryptoTrader.slnx/v18/DocumentLayout.backup.json
.vs/CryptoTrader.slnx/v18/DocumentLayout.json
```

`.gitignore` уже содержит `.vs/`, но ранее отслеживаемые файлы продолжат попадать в diff.

**Исправление:**

```bash
git rm -r --cached .vs
git status --short
```

Проверь, что `.vs/` исчез из Git index, но локальные файлы разработчика не удалены намеренно. Не удаляй `.gitignore` правило `.vs/`.

**Тест/проверка:**

```bash
git ls-files .vs
```

Команда не должна выводить отслеживаемые файлы.

### P2.2 — Привести `InstrumentTypes` к единой нормализации

**Проблема:**

В `src/CryptoTrader.Application/Configuration/OptionsValidators.cs` валидатор допускает `SPOT`/`SWAP` без учёта регистра, но `src/CryptoTrader.Exchanges.Okx/MarketData/OkxMarketDataClient.cs` может сравнивать строки только с точными uppercase значениями.

В результате валидатор может принять `spot`, а runtime client пропустить такой тип и не загрузить инструменты.

**Исправление:**

- Нормализовать значения один раз после binding (`Trim()` + `ToUpperInvariant()`), либо сравнивать через `StringComparison.OrdinalIgnoreCase`.
- Удалить/обработать пробельные значения согласно validator contract.
- Не допускать дубликаты после нормализации (`spot`, `SPOT` считаются дубликатами).
- Валидатор и runtime client должны использовать одинаковые правила.

**Обязательные тесты:**

- `SPOT` и `SWAP` работают;
- `spot` и `swap` работают, если регистр заявлен как нечувствительный;
- ведущие/замыкающие пробелы нормализуются либо отклоняются консистентно;
- `SPOT` + `spot` отклоняется как дубликат;
- неизвестное значение отклоняется на старте, а не молча пропускается runtime-кодом.

### P2.3 — Явная семантика неподдерживаемых OKX private API

**Проблема:**

`OkxTradingClient` и `OkxAccountClient` сейчас местами сообщают, что private API не реализован, но отдельные методы возвращают `null` или пустые коллекции. Это может быть ошибочно интерпретировано как подтверждение, что на бирже нет ордера/позиции.

**Исправление:**

1. Просмотри интерфейсы `ITradingClient` и `IAccountClient`, все call sites и текущий Bybit adapter.
2. Для операций, требующих private API, единообразно сообщай `NotSupportedException` или введи типизированную семантику `FeatureNotSupported`/capability result, если это лучше соответствует общему контракту.
3. Не возвращай `null`/`[]` как будто запрос успешно выполнен и биржа подтвердила отсутствие данных, когда сеть вообще не вызывалась.
4. Оставь `SubmitAsync()` безопасным: он должен возвращать `LiveTradingDisabled` и не открывать network connection.
5. Проверь capability flags: `SupportsLiveOrders=false`, `SupportsPrivateAccount=false`.
6. Не реализуй private REST/WebSocket в этой задаче.
7. Сохрани безопасное поведение Bybit и согласованность двух адаптеров.

**Обязательные тесты:**

- `SubmitAsync` не делает HTTP/WebSocket вызов и возвращает `LiveTradingDisabled`;
- `GetOrderAsync`, `GetOpenOrdersAsync`, `GetPositionsAsync`, `CancelAsync`, `GetAccountAsync` явно показывают unsupported state;
- ни один private метод не возвращает фиктивный успешный пустой результат;
- capability flags отражают реальную реализацию.

### P2.4 — Исправить документацию OKX

**Проблема:**

В `docs/okx-integration.md` остались устаревшие утверждения вроде `Host does not reference this project yet`, хотя Host уже ссылается на OKX project, вызывает `AddOkx()` и регистрирует adapter через registry.

**Исправление:**

Сверить README, `docs/okx-integration.md`, `docs/architecture.md`, `docs/exchange-integration.md`, `docs/testing-strategy.md`, `docs/deployment.md`, `docs/security.md`, `docs/operations-runbook.md`, `docs/database-schema.md`, ADR и agent status reports с фактическим кодом.

Чётко обозначить статусы:

| Возможность | Требуемая документация |
|---|---|
| Bybit public market data | Implemented |
| OKX public market data | Implemented, если проверено текущим кодом |
| OKX Spot Paper Trading | Implemented только после завершения этапа P1.2 |
| OKX private API | Not Implemented |
| OKX Demo Trading orders | Not Implemented |
| OKX live orders | Not Implemented / prohibited |
| Futures accounting | Not Implemented |
| Futures backtesting | Not Implemented |
| Incremental order book reconstruction | Not Implemented, если не реализована последовательность snapshot/delta |

Не объявляй возможности Implemented только потому, что существуют интерфейс или stub-класс. Документация должна отражать фактический network/business behavior.

### P2.5 — Сделать CI formatting gate обязательным

**Проблема:**

На исходном ревью `dotnet format CryptoTrader.slnx --verify-no-changes` завершался с `CHARSET` в:

```text
src/CryptoTrader.Infrastructure/Persistence/Migrations/20261127085645_Initial.cs
```

Файл был UTF-8 with BOM, тогда как `.editorconfig` требует `utf-8`. В CI ошибка не блокировала pipeline из-за `continue-on-error: true`.

**Исправление:**

1. Убрать UTF-8 BOM из `20261127085645_Initial.cs`, сохранив содержимое и LF endings.
2. Проверить `.editorconfig` и consistency line endings в migration files.
3. На чистом Linux checkout выполнить:

```bash
dotnet restore CryptoTrader.slnx
dotnet format CryptoTrader.slnx --verify-no-changes
```

4. Добиться exit code `0`.
5. Удалить `continue-on-error: true` у format step в `.github/workflows/ci.yml`.
6. Не менять правила форматирования ради обхода одной ошибки и не форматировать автоматически весь проект без анализа diff.
7. Не включать `TreatWarningsAsErrors` механически в рамках этой задачи, если это создаёт несвязанные массовые проблемы. Отдельно сообщи о текущем значении и рекомендациях.

**Acceptance:** format job является blocking и реально проваливает CI при форматировании/charset ошибках.

### P2.6 — Проверить и сохранить ограничения Order Book

OKX сейчас предоставляет snapshot/`books5` и REST snapshot. Не представляй его как полноценную incremental order book reconstruction.

Проверь `OkxOrderBookParser`, `OkxPublicStream`, `IOrderBookClient` и API contract:

- `IsConsistent=false` должен использоваться при некорректном snapshot;
- если snapshot/delta sequence не реализован, не выдавай состояние за непрерывный полный стакан;
- не используй такую книгу для торговых решений, которым нужна доказанная последовательность изменений;
- явно документируй текущую глубину и ограничения.

Полная реализация incremental books, sequence gap recovery и checksum — вне scope. Подготовь отдельный backlog item с критериями готовности.

---

## 6. Этап 2 — Полная проверка Multi-Exchange Paper Trading

После архитектурного согласования и базовых P1 fixes доведи Paper Trading для Bybit и OKX Spot до согласованного состояния.

### 6.1. Account и Portfolio isolation

Проверить и при необходимости переработать:

- `TradingAccount`;
- `PaperState`;
- `PortfolioLedger`;
- `Position`;
- `Order`;
- account/position/order repositories;
- `PaperTradingCoordinator`;
- `PaperTradingGate`;
- trading API responses;
- database keys/constraints.

**Требования:**

- Не должно быть глобального одного paper account, в котором случайно смешаны две биржи.
- Виртуальный капитал, open positions, mark prices, equity, fees, emergency stop и risk counters изолированы по утверждённому account scope.
- Определи, нужен ли account scope `(ExchangeId, QuoteAsset)` или иной вариант. Обоснуй решение.
- Сохрани стабильность account identity между перезапусками.
- Проверь, что instrument identity включает exchange.
- Сохрани idempotent fill application и dedupe по trade/execution IDs.
- Для разных quote assets не выполняй неявную конвертацию и не складывай балансы в один ledger без FX source/model.

### 6.2. Spot-only guardrails

Для этой итерации разрешены только Spot instruments с `VolumeUnit.BaseAsset` в Paper Trading.

Обязательно:

- Bybit Spot разрешён;
- OKX Spot разрешён;
- Linear Perpetual и любые Contract-volume candles отклоняются до изменения портфеля;
- Futures не должны случайно пройти через обобщённый интерфейс;
- `SupportsFuturesAccounting` остаётся false;
- `Risk:AllowFuturesLive=false`;
- `Risk:AllowCrossMargin=false`;
- `Execution:LiveTradingEnabled=false`.

Не реализовывай futures margin, funding settlement, liquidation, inverse contracts или futures PnL.

### 6.3. Checkpoint lifecycle и recovery

Проверь полный lifecycle:

1. Candle получена.
2. Candle сохранена в market data table.
3. Consumer checkpoint создан как Pending.
4. Paper Trading выполняется в согласованной transaction/recovery model.
5. Checkpoint становится Processed либо Skipped/Expired с причиной.

Проанализируй crash windows:

- процесс упал до сохранения candle;
- candle сохранена, checkpoint ещё нет;
- checkpoint Pending, paper execution ещё не началось;
- paper state/order/fill применён, checkpoint ещё Pending;
- checkpoint обновлён, но приложение не получило подтверждение;
- два события одной свечи пришли конкурентно;
- два одинаковых symbol/timeframe пришли от разных exchanges.

Гарантируй идемпотентность на базе database constraints/transactions и application guards. Не полагайся только на in-memory HashSet или singleton gate.

### 6.4. API и диагностика

Обнови API, чтобы можно было однозначно увидеть:

- Paper Accounts по exchange/quote asset;
- текущую equity и cash соответствующего аккаунта;
- positions и orders соответствующего аккаунта;
- health каждого market feed;
- причину stale/skipped candle;
- checkpoint backlog и ошибки replay, если эти метрики/эндпоинты существуют в архитектуре.

Не раскрывай секреты или внутренние чувствительные данные. Сохрани admin API key protection.

---

## 7. Этап 3 — Тестовая матрица и quality gates

### 7.1. Unit tests

Добавить или расширить тесты для:

- stale-data eligibility;
- stale candle не меняет ledger;
- fresh candle обрабатывается штатно;
- account selection по exchange и quote asset;
- portfolio isolation;
- Spot-only rules;
- InstrumentTypes normalization;
- explicit unsupported private API operations;
- idempotency и duplicate candle handling;
- health transition Healthy/Degraded/Unhealthy;
- checkpoint Pending/Processed/Skipped.

### 7.2. Exchange Contract Tests

Для Bybit и OKX проверить один и тот же общий контракт:

- instrument metadata;
- candle closed semantics;
- UTC timestamps;
- decimal precision;
- volume unit;
- incomplete history behavior;
- reconnect behavior;
- bounded channels/backpressure;
- invalid subscription acknowledgement;
- public data cancellation;
- private APIs remain unsupported;
- live Submit remains disabled.

Не делай реальные HTTP запросы к биржам обязательными для обычных тестов.

### 7.3. Integration tests через PostgreSQL/Testcontainers

Обязательно проверить:

- migration применяется к пустой БД;
- migration применяется к БД предыдущей версии;
- существующие Bybit candles/instruments корректно переживают миграцию;
- Bybit и OKX свечи с одинаковым timeframe/open time хранятся отдельно;
- unique constraints предотвращают дубликаты внутри одной биржи;
- checkpoint из одной биржи не влияет на другую;
- account state разных бирж изолирован;
- crash/replay idempotency;
- различные quote assets изолированы.

Если добавляешь миграцию, не редактируй уже выпущенную migration `Initial` ради подмены истории. Используй additive migration.

### 7.4. CI обязательные gates

GitHub Actions должны блокировать PR, если не прошёл любой из пунктов:

1. Restore.
2. Release build.
3. Unit/contract/architecture tests.
4. Integration tests.
5. `dotnet format ... --verify-no-changes`.

Проверь, что:

- integration filter реально выполняет integration tests;
- unit job не пропускает нужные test projects;
- форматирование не `continue-on-error`;
- не используются маскирующие `|| true`, `continue-on-error` или исключение отдельных тестов без ADR/обоснования;
- версия SDK берётся из `global.json`;
- secrets не передаются тестовым job без необходимости.

### 7.5. Локальные команды для README/runbook

Обнови проверяемые команды. Минимальный набор:

```bash
dotnet restore CryptoTrader.slnx
dotnet build CryptoTrader.slnx -c Release
dotnet test CryptoTrader.slnx -c Release --filter "Category!=Integration"
dotnet test CryptoTrader.slnx -c Release --filter "Category=Integration"
dotnet format CryptoTrader.slnx --verify-no-changes
```

Уточни, нужны ли Docker/Testcontainers для integration tests.

---

## 8. Этап 4 — OKX integration validation без реальных денег

На текущем этапе допускается только public market data.

### Разрешено

- OKX public REST;
- OKX public WebSocket;
- публичная загрузка instruments/candles/ticker/order book/funding rate;
- сохранение данных в PostgreSQL;
- Paper Trading локально после реализации Multi-Exchange Paper Trading;
- Backtesting на Spot исторических данных.

### Запрещено в этой итерации

- production private REST;
- production private WebSocket;
- отправка/отмена реальных ордеров;
- включение `Execution:LiveTradingEnabled`;
- добавление реальных API key/secret/passphrase;
- реализация OKX Demo Orders;
- выполнение реальной торговли.

### Manual public smoke test plan

Подготовь runbook, по которому разработчик сможет вручную проверить:

1. OKX public instruments REST;
2. OKX public candles REST;
3. OKX business WebSocket candles;
4. OKX public ticker/trades WebSocket;
5. OKX books5 snapshot behavior;
6. reconnect после временной потери сети;
7. сохранение OKX candle в PostgreSQL;
8. `/health/feeds` и feed recovery.

Не делай этот внешний smoke-test обязательной частью PR CI, если он зависит от публичной доступности внешней сети. Создай отдельный opt-in/manual workflow или документированную ручную процедуру.

---

## 9. Будущие этапы — не реализовывать сейчас, только оформить backlog

### 9.1. OKX Demo Trading

Отдельная будущая задача должна включать:

- demo environment endpoints;
- demo API credentials, хранимые только в secret store/environment;
- `x-simulated-trading: 1` для REST demo requests;
- demo WebSocket endpoints;
- account/balance/positions;
- order placement/cancel/replace;
- order state reconciliation;
- unknown order state recovery;
- rate-limit handling;
- contract tests с mock server;
- opt-in live connectivity tests на demo account;
- hard guard от production endpoint в demo profile.

В этом задании не реализовывать.

### 9.2. Backtesting improvements

Оформить backlog для:

- multi-exchange historical data;
- exchange-specific fee schedules;
- slippage model;
- spread/market impact;
- realistic order fill model;
- walk-forward validation;
- out-of-sample validation;
- survivorship/look-ahead bias controls;
- parameter sensitivity;
- results comparison by exchange and market regime.

Сохранять Spot-only ограничение до полноценной Futures accounting model.

### 9.3. Trading strategies research

В отдельный backlog вынести сравнение:

- Swing Trading;
- Mean Reversion;
- Momentum;
- Funding Rate Arbitrage.

Не заявлять прибыльность по одному backtest. Любая стратегия должна проходить out-of-sample, walk-forward, fee/slippage sensitivity и длительное Paper Trading.

### 9.4. Incremental Order Book

Подготовить отдельную спецификацию:

- snapshot + delta application;
- sequence ID validation;
- gap detection;
- reconnect/resnapshot;
- checksum/consistency rules, если поддерживаются API;
- stale order book invalidation;
- tests for reordered/missing/duplicate updates.

До этого текущий `books5`/snapshot не считать полноценным order book reconstruction.

---

## 10. Архитектурные и инженерные best practices

Все изменения должны соответствовать следующим требованиям.

### SOLID

- **SRP:** у ingestion, eligibility policy, Paper coordinator, ledger и exchange adapter разные обязанности.
- **OCP:** добавление биржи не должно требовать изменения общего Paper coordinator с `if exchange == ...` для каждого провайдера.
- **LSP:** Bybit и OKX должны соблюдать один общий контракт или явно сообщать unsupported capability.
- **ISP:** не заставляй public market data adapter реализовывать фиктивные private operations как будто они поддерживаются.
- **DIP:** Application зависит от абстракций, а не от OKX/Bybit concrete implementations.

### DDD

- Биржа, инструмент, account scope и quote asset — явные доменные понятия.
- Не смешивать разные bounded contexts: Market Data, Paper Trading, Backtesting, Exchange Connectivity.
- Aggregate boundaries и invariants должны быть явно зафиксированы.
- Денежные суммы, количества, цены и volume остаются `decimal`.
- UTC timestamps, exchange identity и instrument identity не должны теряться при mapping.
- Состояние Paper Portfolio должно быть восстанавливаемым и согласованным с persisted orders/fills.

### Reliability

- Idempotency для candle processing, signals, orders и fills.
- Bounded queues и явная backpressure policy.
- CancellationToken propagation.
- Retry только для retryable operations; не повторять бизнес-ошибки бесконечно.
- Не превращать API errors в успешные пустые результаты.
- Не принимать stale data как нормальный market event.
- Не считать feed healthy только потому, что WebSocket socket открыт.

### Security

- Никаких секретов в Git.
- Никаких private API keys для публичного market data.
- Live trading остаётся выключенным и недоступным.
- Admin API остаётся защищённым.
- Логи не должны содержать credentials, signatures, passphrases или приватные payloads.

### Maintainability

- Публичные контракты документировать XML docs там, где это полезно.
- Сложные доменные решения фиксировать в ADR.
- Не копировать одинаковую логику в Bybit и OKX.
- Не строить абстракции «на всякий случай» без второго реального use case.
- Новые зависимости добавлять только при доказанной необходимости.
- Не оставлять устаревшие TODO, неверные статусы Implemented и противоречивые инструкции.

---

## 11. Git strategy и структура коммитов

Работай в `feature/okx-multi-exchange` или в отдельной ветке от неё. Предпочтительно разделить изменения на понятные коммиты:

1. `fix: prevent stale candles from affecting paper trading`
2. `feat: support isolated paper accounts per exchange`
3. `fix: normalize OKX instrument configuration`
4. `fix: make unsupported exchange operations explicit`
5. `chore: remove tracked IDE state`
6. `ci: enforce formatting verification`
7. `test: cover multi-exchange paper trading and recovery`
8. `docs: update exchange and paper trading status`

Названия адаптируй к реальному содержимому. Не создавай пустые или искусственные коммиты только для соответствия списку.

Перед коммитом каждого этапа:

```bash
git status --short
git diff --check
git diff --stat
```

Проверяй, что в diff нет:

- `.vs/`;
- `bin/`, `obj/`, TestResults и локальных artifacts;
- `.env`/secrets;
- connection strings и API credentials;
- случайных переименований/удалений файлов;
- несвязанных formatting изменения по большому количеству файлов.

Не вноси изменения в `main`. Не делай merge без отдельного явного распоряжения пользователя.

---

## 12. Критерии приёмки

Работа считается завершённой только когда выполнены все применимые пункты.

### Корректность Paper Trading

- [ ] Stale candle сохраняется в history, но не меняет Paper Portfolio.
- [ ] Stale candle не запускает стратегию и не создаёт order/fill.
- [ ] Fresh candle запускает штатный Paper flow.
- [ ] Startup replay корректно обрабатывает stale и fresh pending events.
- [ ] Checkpoint recovery не вызывает двойные fills.
- [ ] Paper Account не привязан к Bybit в общем application flow.
- [ ] Bybit Spot и OKX Spot проходят полный Paper pipeline.
- [ ] Биржи и quote assets имеют независимые cash/equity/positions/risk state.
- [ ] Futures и Contract volume остаются запрещены в Paper Spot.

### OKX и Bybit

- [ ] `InstrumentTypes` нормализуется/валидируется консистентно.
- [ ] OKX public REST и WebSocket сохраняют текущие passing contract tests.
- [ ] Bybit regression tests проходят.
- [ ] Unsupported private API не выдаёт фиктивный успешный пустой ответ.
- [ ] `SubmitAsync` обоих адаптеров остаётся безопасным и не делает network call.
- [ ] Order book ограничения явно отражены в API/docs.

### Database

- [ ] Все миграции additive и применяются на пустой БД.
- [ ] Upgrade с предыдущей схемы проходит.
- [ ] Данные разных бирж не конфликтуют по unique keys.
- [ ] Paper state и checkpoints изолированы и восстанавливаются.
- [ ] Integration tests на PostgreSQL проходят.

### Repository и CI

- [ ] `.vs/` больше не tracked.
- [ ] Нет secrets и локальных файлов в Git.
- [ ] Release build проходит.
- [ ] Unit/contract/architecture tests проходят.
- [ ] Integration tests проходят.
- [ ] `dotnet format ... --verify-no-changes` проходит с exit code 0.
- [ ] Format job — blocking.
- [ ] GitHub Actions для итогового commit полностью зелёный.
- [ ] Документация соответствует фактическому коду.

### Release safety

- [ ] Live trading запрещён.
- [ ] Futures live запрещён.
- [ ] Cross margin запрещён.
- [ ] Нет реальных API keys.
- [ ] Никакие реальные ордера не отправлялись.
- [ ] Ветка готова к Pull Request, но **не слита** в `main`.

---

## 13. Что должно быть в итоговом отчёте

Создай и обнови документы:

```text
docs/agents/preflight.md
docs/agents/development-status.md
docs/agents/implementation-plan.md
docs/agents/review-reports/architect.md
docs/agents/review-reports/host.md
docs/agents/review-reports/quant.md
docs/agents/review-reports/database.md
docs/agents/review-reports/qa.md
docs/agents/review-reports/devops.md
docs/agents/review-reports/okx-api.md
docs/agents/final-review.md
```

Не перезаписывай исторические отчёты так, будто они были созданы после текущих изменений. Добавляй дату, SHA и чётко указывай, какие файлы и тесты проверены.

В финальном ответе пользователю обязательно дай:

1. **Summary:** что изменено и почему.
2. **Findings:** какие замечания исправлены, какие остались, с severity и файлами.
3. **Architecture:** как устроена изоляция Bybit/OKX Paper Accounts и quote assets.
4. **Tests:** точные команды, количество passed/failed/skipped, реальные результаты CI.
5. **Database:** список миграций и результат проверки upgrade.
6. **CI:** ссылки на Actions run и результат каждого job.
7. **Security:** подтверждение, что реальные ключи не добавлялись и реальные ордера не отправлялись.
8. **Merge Readiness:** один из вариантов `Ready`, `Ready with non-blocking follow-ups`, `Not Ready` — с объяснением.
9. **Paper Trading Readiness:** отдельно для Bybit Spot и OKX Spot.
10. **Demo Trading Readiness:** явно указать `Not Implemented`, если не реализовано.
11. **Remaining Backlog:** Demo API, Futures accounting, Backtesting improvements, incremental order book.
12. **Git status:** итоговая ветка, HEAD SHA, commit list, PR URL (если создан). Не заявляй PR созданным, если его нет.

Не называй приложение прибыльным и не обещай доходность. Успешная сборка, Paper Trading и backtest подтверждают только техническое поведение в проверенных сценариях, но не будущую прибыльность стратегии.

---

## 14. Финальное распоряжение

Начинай с этапа 0 и выполняй этапы последовательно. Сначала устранить stale-data correctness defect и обеспечить multi-exchange isolation; затем закрыть остальные замечания; после этого выполнить полный тестовый цикл и подготовить Pull Request.

**Не сливай ветку в `main`.** Заверши работу на подготовленном, проверенном commit и предоставь пользователю итоговый отчёт с рекомендацией по merge.

**Не переходи к реальной торговле.** В рамках этого задания можно тестировать public market data и локальный Paper Trading без реальных денег. OKX Demo Trading и любые приватные торговые операции остаются отдельным будущим этапом.
