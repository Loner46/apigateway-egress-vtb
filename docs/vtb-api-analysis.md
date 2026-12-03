# VTB Out API — анализ (по фактическим ответам testapigw.VTB.tj)

Дата: 2026-07-10. Источник: swagger `https://testapigw.VTB.tj/docs/doc.json` + фактические
ответы, снятые Postman-коллекцией (`postman/PsVTBOutService.postman_collection.json`).

## 1. Общее

- Base URL: `https://testapigw.VTB.tj` (без префикса; `/api`, `/v1` → 404).
- Эндпоинты (все `POST`, `application/json`):
  - `/get-info` — информация о получателе;
  - `/payment` — создание платежа;
  - `/state` — состояние платежа.
- Аутентификация (заголовки на каждый запрос):
  - `partner-id` — идентификатор партнёра;
  - `x-signature` — `MD5(тело_запроса + secret_key)`.

## 2. Главное: семантика `is_fatal` (по фактам, НЕ по документации)

В документации `is_fatal` описан как «критическая ошибка». Фактически он означает
**терминальность (финальность) состояния**, а не «ошибку»:

| Ответ | `is_fatal` | Смысл |
|---|---|---|
| Success | `true` | финальное состояние — успех |
| Error | `true` | финальное состояние — неуспех |
| Created / In process | `false` | не финальное — обработка продолжается |
| Not found | `false` | не финальное — транзакция не найдена (ещё?) |

➡️ Правило поллинга `/state`: **опрашивать, пока `is_fatal == false`; при `is_fatal == true` —
остановиться**, а исход (успех/ошибка) определять по `code`/`message`.

✅ Подтверждено по тестам (документация в этой части неточна).

## 3. Матрица кодов (поле `code` в теле) — по фактам

| `code` | `message` (пример) | `is_fatal` | HTTP | Где встречается |
|---|---|---|---|---|
| 200 | Success | true | 200 | `/get-info` успех; `/state` финальный успех |
| 201 | Created | false | 200 | `/payment` — новый платёж создан |
| 201 | In process | false | 200 | `/payment` повтор; `/state` в обработке |
| 300 | Error | true | 200 | `/state` финальная ошибка |
| 300 | ERROR: Клиент … не найден или неактивен | true | 422 | `/payment` — получатель не найден |
| 400 | Validation failed … / Missing parameters / Invalid JSON | true | 400 | ошибки валидации |
| 400 | partner-id is required | — | 400 | нет заголовка `partner-id` |
| 401 | Invalid signature `<hash>` | — | 401 | неверная `x-signature` |
| 404 | Not found | false | 200 | `/state`/`/get-info` — не найдено |
| 415 | Must be application/json | — | 415 | неверный `Content-Type` |

➡️ **HTTP-статус НЕ совпадает с `code`** (200/201, 422/300, 200/404, 200/200-vs-201).
Логику строить по **`code` из тела**, HTTP-статус — только для сетевых/транспортных ошибок.

## 4. `/get-info`

Запрос: `{ billing_service_id, receiver }` (оба обязательны).

Успех (`code 200`):
```json
{ "code": 200, "message": "Success",
  "info": { "customer_info": "Искандар С. М. ", "identy": false },
  "uuid": "…" }
```
- `info.customer_info` — ФИО/наименование получателя (для подтверждения перед оплатой).
- `info.identy` — boolean; предположительно «требуется идентификация». Уточнить у партнёров.
- Получатель не найден → `code 404`, `message "Not found"`.

## 5. `/payment`

Запрос: `{ amount (number), billing_service_id, payment_id, receiver, extra_params? }` —
`amount, billing_service_id, payment_id, receiver` обязательны.

Успех (новый платёж) — `code 201 "Created"`, `is_fatal false`:
```json
{ "code": 201, "message": "Created", "transaction_id": 100001453,
  "transaction_date": "09.07.2026 16:44:23", "amount": 10, "fee": 0,
  "is_fatal": false, "uuid": "…" }
```

### 5.1 Идемпотентность / дубликат — по `payment_id` (подтверждено)
Повторный `/payment` с тем же `payment_id` возвращает **существующий** `transaction_id`
со статусом `"In process"` вместо создания нового платежа. То есть `payment_id` — ключ
идемпотентности: повторная отправка безопасна (двойного списания не будет).

Последствия для реализации:
- `payment_id` генерируем уникально на КАЖДЫЙ платёж и храним у себя; повтор с тем же
  `payment_id` — штатный ретрай.
- Ответ `/payment` сопоставлять по `transaction_id`; `"In process"` = «принято/уже в работе,
  опрашивай `/state`», а НЕ «создан новый».

### 5.2 Валидация (фактические сообщения)
| Кейс | Результат |
|---|---|
| `amount` отсутствует / `amount: 0` | `400 "Validation failed … 'Amount' … 'required'"` (0 = zero-value в Go → required) |
| `amount: -10` | `400 "Missing parameters"` |
| `amount: "abc"` (строка) | `400 "Invalid JSON"` (тип — number) |
| получатель не найден | HTTP 422, `code 300`, `is_fatal true`, `"ERROR: Клиент … не найден или неактивен."` |
| нет `partner-id` | `400 "partner-id is required"` |
| неверная подпись | `401 "Invalid signature <hash>"` |
| не `application/json` | `415 "Must be application/json"` |

## 6. `/state`

Запрос: `{ payment_id }` (обязательно). Ответ: `{ code, message, is_fatal, uuid }`.

Наблюдаемые состояния:
| `code` | `message` | `is_fatal` | Трактовка |
|---|---|---|---|
| 201 | In process | false | промежуточное — продолжать поллинг |
| 200 | Success | true | **финал: успех** |
| 300 | Error | true | **финал: ошибка** |
| 404 | Not found | false | транзакция не найдена (возможно, ещё не зарегистрирована) |

- Переход `In process → Success/Error` в тесте занимал от секунд до нескольких минут.
  Точный SLA и рекомендованный интервал поллинга — уточнить (§8).
- `/state` принимает `payment_id`, но `/payment` дедупит по получателю — важно хранить
  связку `payment_id ↔ transaction_id ↔ receiver`.

## 7. Итоговые правила для реализации out-service

1. **Доверять `code` из тела, а не HTTP-статусу.**
2. **`is_fatal` = «финально»**, а не «ошибка». Опрашивать `/state`, пока `is_fatal == false`.
3. Классификация исхода платежа:
   - `code 200/"Success"` + `is_fatal true` → **успех**;
   - `code 300/"Error"` + `is_fatal true` → **ошибка (окончательная)**;
   - `code 201/"In process"` → **в обработке**, поллить `/state`;
   - `code 404/"Not found"` → не найдено; ограниченный ретрай, затем эскалация.
4. `/payment` может вернуть уже существующую операцию (`In process`) — **не считать это новым
   платежом**; сверять по `transaction_id`.
5. Хранить у себя: `payment_id` (наш ключ), `transaction_id`, `receiver`, `amount`, статус,
   `uuid` каждого ответа (для трассировки), таймстемпы.
6. Подпись `x-signature = MD5(rawBody + secret_key)` считать по ТОМУ ЖЕ телу, что уходит в сеть.
7. Логировать `uuid` каждого запроса/ответа — сквозная трассировка.

## 8. Статус вопросов к партнёрам

Уточнено по итогам тестов:
- **Дубликат/идемпотентность** — по `payment_id` (повтор → `"In process"`, новый платёж не создаётся). ✅
- **`is_fatal`** — `true` = финальное состояние (и Success, и Error), `false` = ещё в обработке. ✅
- **SLA финализации** — некритично для реализации (поллинг с фиксированным интервалом). ✅
- **Колбэк/вебхук** — отсутствует; статус получаем только поллингом `/state`. ✅

Открыто (спросить у партнёров):
1. **`/state`**: полный список статусов — матрица `code` + `message` + `is_fatal` и какие из них финальные.

Второстепенное (по мере надобности):
- `amount`: мин/макс, точность, правила для 0/отрицательных.
- `info.identy` в `/get-info` и `extra_params` в `/payment`: назначение и для каких услуг.

## Приложение. Файлы
- Postman-коллекция: `postman/PsVTBOutService.postman_collection.json` (25 сценариев,
  автоподпись `x-signature`, накопление ответов в переменную коллекции `run_report`).
