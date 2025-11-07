````markdown
# CRM (локальная) — Модуль «Склад». ТЗ v0.1

**Цель:** с нуля разработать локальное десктоп‑приложение под Windows 10/11 с главным экраном и первым модулем «Склад». Архитектура и UX должны позволять дальнейшее расширение (много кнопок/модулей в будущем). Авторизация не нужна. Данные — локально. Автообновления — через Git Releases (опционально).

---

## 1) Коротко об идее домена

**Один товар — много наименований.**  
В реальности один и тот же товар (например, модель рации) фигурирует под разными именами: «рация1в», «рацияу5е» и т.п.  
**Решение:** вводим сущность **`ProductGroup`** — «Единое наименование» (мастер‑товар). Ко всем его альтернативным названиям/вариантам/кодам создаём **словарь синонимов** через сущность **`ProductAlias`**. Любой ввод пользователя (поиск/скан штрих‑кода/ручной ввод) нормализуется и сопоставляется группе.

---

## 2) Платформа и стек

**Десктоп под Windows 10/11.**  
Рекомендуемый стек (оптимально под Win, быстрый старт, высокая надёжность):

- **UI:** WPF (.NET 8), паттерн MVVM.  
- **Данные:** **SQLite** (включить WAL‑режим; см. `PRAGMA journal_mode=WAL`), ORM — **EF Core (SQLite provider)**. Это лёгкоразворачиваемый, быстрый, устойчивый файл БД, не требует серверов. :contentReference[oaicite:0]{index=0}  
- **Пакетирование:** MSIX (установка/удаление без следов, единый инсталлер). :contentReference[oaicite:1]{index=1}  
- **Автообновления (по желанию):** проверка **GitHub Releases API** + загрузка установщика; либо Squirrel.Windows как готовый механизм автоапдейта «из GitHub Releases». :contentReference[oaicite:2]{index=2}

> Дополнительно: применить **SQLite FTS5** для быстрого поиска по синонимам, и индексацию для ключевых полей.

---

## 3) Главный экран приложения

- **Хедер:** логотип/название системы, версия (клик — окно «О программе»).
- **Зона «Плитки» (будущие модули):** много кнопок (пока активна одна — **«Склад»**). Остальные — серые/disabled (для масштабирования в будущем).
- **Горячие клавиши:** `Enter` — открыть активную плитку; `Ctrl+U` — проверка обновлений (если включено).

**Визуальные принципы:** строгий бизнес‑стиль, без эмодзи; светлая тема по умолчанию, поддержка тёмной; 8‑пиксельная сетка; шрифт Segoe UI; контраст не ниже WCAG AA.

---

## 4) Модуль «Склад»: навигация и каркас

**Навигация внутри модуля — выдвижное бургер‑меню (слева, не статичное):**

1. **Дэшборд** (вкладка по умолчанию)  
2. **Управление товарами**

**Поведение бургера:** открытие по клику на иконку или `Ctrl+B`, закрытие по `Esc`, клику вне области или повторном `Ctrl+B`. Ширина 280–320 px, body затемняется на 20–30%.

---

## 5) Дэшборд «Склад» — информационная таблица

**Цель:** быстрый обзор всех товарных групп, статусов остатков и сигналов.

**Компоненты:**
- **Строка поиска** (по единым именам, синонимам, SKU/штрих‑коду, бренду/модели). Поиск работает по FTS5 + точные индексы.
- **Фильтры:** Категория (Рации/Комплектующие), Статус запаса (OK/Низкий/Критично/Нет), Архив (вкл/выкл).
- **Таблица:**
  - Единое наименование (ProductGroup)
  - Категория (Рация / Комплектующее)
  - Бренд / Модель
  - SKU (если есть)
  - На складе (OnHand)
  - Резерв (Reserved)
  - Доступно (Available = OnHand − Reserved)
  - Мин. остаток (MinStock)
  - **Статус** (индикатор цвета + текст)
  - Вариантов/синонимов (число) + всплывающий список по наведению
  - Действия: «Приход», «Списание/Отгрузка», «Корректировка», «История»

**Индикаторы:**
- **OK** — Available ≥ MinStock  
- **Низкий остаток** — 0 < Available < MinStock  
- **Критично** — Available = 0  
- **Отрицательный** (ошибка учёта) — Available < 0 (подсветка красным, требуются корректировки)

**Шапка‑сигналы:** бейджи с числом позиций в каждом статусе; кликабельны — фильтруют таблицу.

**Панель «Детали»:** справа (док‑панель), по клику по строке: фото/иконка, ключевые атрибуты, список синонимов, привязанные комплектующие (если это Рация), быстрые операции.

---

## 6) Управление товарами (две вкладки)

### 6.1) Вкладка **«Рации»**
- Список всех `ProductGroup` с типом **Radio**.
- **Карточка/Редактор**:
  - Единое наименование (обязательное, уникальное)
  - Бренд, Модель, Описание (необяз.)
  - SKU/артикул (необяз.)
  - Единица измерения (шт по умолчанию)
  - Мин. остаток (для индикаторов)
  - **Синонимы/Альтернативные имена** (список `ProductAlias`)
  - Привязанные комплектующие (см. BOM ниже)
  - Флаг «в архиве» (скрывает с дэшборда, но сохраняет историю)

### 6.2) Вкладка **«Комплектующие»**
- Список всех `ProductGroup` с типом **Accessory**.
- **Карточка/Редактор** — аналогично Рациям (без BOM как «родитель»).

### 6.3) Привязка комплектующих к рации (BOM)
- Таблица «Набор/Комплект» для выбранной Рации:
  - Комплектующее (поиск+выбор из Accessory)
  - Количество на 1 единицу Рации (`QuantityPerKit`)
  - Обязательное? (`Required`)
- Валидация: уникальность связки (Рация × Комплектующее), количество ≥ 1.
- Действия: добавить/удалить, «копировать набор» из другой модели.

---

## 7) Словарь синонимов и логика нормализации

**Зачем:** связывать «рация1в», «рацияу5е», «UV‑5R», штрих‑код, внутренний код и т.п. с одним **ProductGroup**.

**Модель:**
- `ProductGroup` — единое наименование (мастер‑товар).
- `ProductAlias` — синоним/вариант/код, указывает на `ProductGroup`. Поле `IsPrimary` опционально.

**Нормализация запроса пользователя (псевдоалгоритм):**
1. Привести к нижнему регистру.
2. Заменить `ё`→`е`, удалить пробелы/дефисы/подчёркивания/точки.
3. Удалить все неалфанумерические символы (кроме «+» если используется в модели).
4. Транслитерация базовая (опц.) для смешанных раскладок.
5. Искать точное совпадение по `NormalizedAlias`; если нет — FTS‑поиск по `Alias`.

**Пример:**  
Ввод «рацияу5е» → нормализация → «рацияу5е» → alias найден → открываем карточку `ProductGroup: Baofeng UV‑5R` (пример).

---

## 8) Операции склада

- **Приход (IN):** +Qty к OnHand, создаётся `StockTransaction(kind=IN, qty>0)`.  
- **Отгрузка/Списание (OUT):** −Qty от OnHand (`kind=OUT, qty<0`).  
- **Корректировка (ADJUST):** доведение OnHand до целевого значения (создаётся транзакция на разницу).  
- **Резерв/Снятие резерва (RESERVE/RELEASE):** изменение `Reserved` (опционально, выключается в настройках, по умолчанию доступно — полезно под заказы).

Каждая операция добавляет запись в историю, влияет на индикаторы и доступность.

---

## 9) Данные: схема БД (SQLite)

**Режимы и pragma (на первой сессии):**
```sql
PRAGMA journal_mode = WAL;     -- устойчивость к сбоям, высокая конкуррентность IO
PRAGMA foreign_keys = ON;
PRAGMA synchronous = NORMAL;
````

(WAL подробно описан в официальной документации SQLite.) ([SQLite][1])

**DDL (минимальный базовый набор):**

```sql
-- Таблица мастер-товаров
CREATE TABLE product_groups (
  id               INTEGER PRIMARY KEY,
  type             TEXT NOT NULL CHECK (type IN ('radio','accessory')),
  unified_name     TEXT NOT NULL UNIQUE,
  brand            TEXT,
  model            TEXT,
  sku              TEXT UNIQUE,
  unit             TEXT NOT NULL DEFAULT 'шт',
  min_stock        INTEGER NOT NULL DEFAULT 0,
  is_archived      INTEGER NOT NULL DEFAULT 0,
  notes            TEXT,
  created_at       TEXT NOT NULL DEFAULT (datetime('now')),
  updated_at       TEXT
);

CREATE INDEX idx_product_groups_type ON product_groups(type);
CREATE INDEX idx_product_groups_arch ON product_groups(is_archived);

-- Синонимы/варианты/коды
CREATE TABLE product_aliases (
  id               INTEGER PRIMARY KEY,
  group_id         INTEGER NOT NULL REFERENCES product_groups(id) ON DELETE CASCADE,
  alias            TEXT NOT NULL,
  normalized_alias TEXT NOT NULL,
  is_primary       INTEGER NOT NULL DEFAULT 0,
  created_at       TEXT NOT NULL DEFAULT (datetime('now')),
  UNIQUE(normalized_alias)
);
CREATE INDEX idx_aliases_group ON product_aliases(group_id);

-- Остатки (агрегаты)
CREATE TABLE inventory (
  group_id   INTEGER PRIMARY KEY REFERENCES product_groups(id) ON DELETE CASCADE,
  on_hand    INTEGER NOT NULL DEFAULT 0,
  reserved   INTEGER NOT NULL DEFAULT 0,
  CHECK (on_hand >= 0),
  CHECK (reserved >= 0)
);

-- История движения
CREATE TABLE stock_transactions (
  id         INTEGER PRIMARY KEY,
  group_id   INTEGER NOT NULL REFERENCES product_groups(id),
  kind       TEXT NOT NULL CHECK (kind IN ('IN','OUT','ADJUST','RESERVE','RELEASE')),
  qty_change INTEGER NOT NULL, -- знак обязателен, например OUT = -5
  reference  TEXT,             -- произвольный номер накладной/заказа
  comment    TEXT,
  created_at TEXT NOT NULL DEFAULT (datetime('now'))
);
CREATE INDEX idx_stock_tx_group ON stock_transactions(group_id);
CREATE INDEX idx_stock_tx_kind_time ON stock_transactions(kind, created_at);

-- Привязка комплектующих к рации (BOM)
CREATE TABLE bom_links (
  id               INTEGER PRIMARY KEY,
  radio_group_id   INTEGER NOT NULL REFERENCES product_groups(id),
  accessory_group_id INTEGER NOT NULL REFERENCES product_groups(id),
  quantity_per_kit INTEGER NOT NULL DEFAULT 1,
  required         INTEGER NOT NULL DEFAULT 1,
  UNIQUE (radio_group_id, accessory_group_id),
  CHECK (quantity_per_kit >= 1)
);

-- Полнотекстовый поиск по alias (FTS5)
CREATE VIRTUAL TABLE fts_aliases USING fts5(alias, content='product_aliases', content_rowid='id');
-- Триггеры синхронизации FTS (INSERT/UPDATE/DELETE) — создать по стандартному шаблону.
```

**Правила консистентности:**

* Любая операция движения создаёт запись в `stock_transactions` и синхронно модифицирует `inventory`.
* `Available = on_hand - reserved` считается на лету (в запросе/вью).

**EF Core провайдер SQLite:** использовать `Microsoft.EntityFrameworkCore.Sqlite`, учесть его ограничения (например, специфичные типы и операторы запросов). ([Microsoft Learn][2])

---

## 10) Бизнес‑правила индикаторов

* `Status = OK` если `Available >= MinStock`
* `Status = LOW` если `0 < Available < MinStock`
* `Status = CRITICAL` если `Available = 0`
* `Status = NEGATIVE` если `Available < 0` (ошибка учёта) — подсветить строку и предложить «Корректировку».

Порог `MinStock` берётся из карточки товара; глобальный дефолт — из настроек.

---

## 11) UX‑детали таблиц и форм

* Виртуализация строк (1000+ позиций без лагов).
* Инлайн‑редактирование мин. остатка из таблицы (ручное подтверждение).
* Модальные окна не блокируют навигацию по бургер‑меню.
* Undo для одной последней операции (короткий буфер в памяти + запись в лог).

**Иконки:** строго SVG, одиночный контур/наполнение, единый набор. Рекомендуемые наборы (MIT/открытые лицензии):

* **Fluent UI System Icons (Microsoft)** — для нативного вида в Windows. ([GitHub][3])
* **Tabler Icons** — строгие пиксель‑перфект, 24×24, легко кастомизируются. ([Tabler][4])
* **Bootstrap Icons** — большой охват базовых пиктограмм. ([icons.getbootstrap.com][5])

> Разработчику: подключить SVG как ресурсы, иконографику выровнять по 24×24. Примеры:
>
> * «Склад» — `building-warehouse`/`box` (Tabler) или `box_24_regular` (Fluent)
> * «Дэшборд» — `layout-dashboard` / `data-histogram`
> * «Товары» — `package` / `cart`
> * «Поиск» — `search`
> * «Индикаторы» — `warning-circle`, `error`, `checkmark` и т.п.

---

## 12) Поиск: стратегии

1. **Точное соответствие** по `normalized_alias` (быстро, индекс).
2. **FTS5** по `alias` (нечёткий поиск/подстроки).
3. **По полям группы** — `unified_name`, `brand`, `model`, `sku`.

> Важно: при создании/редактировании синонима сразу заполнять `normalized_alias` (одна функция нормализации для всей системы).

---

## 13) Обновления через Git Releases (опционально)

**Сценарий:**

* При запуске (или по кнопке в «О программе») запросить `releases/latest` выбранного репозитория, сравнить версию с текущей; при наличии новой — предложить скачать и запустить установщик/апдейтер. ([GitHub Docs][6])
* Вариант «в одно касание»: интегрировать **Squirrel.Windows** — он умеет собирать установщик и обновлять из GitHub Releases автоматически. ([GitHub][7])

**Замечания по упаковке:**

* Для классического WPF подходит MSIX‑пакет, подпись сертификатом; распространение — файл .msix/.msixbundle. ([Microsoft Learn][8])

---

## 14) Локальная устойчивость, резервирование и логирование

* **Бэкапы:** раз в N дней/при закрытии — копия `*.db` в `%AppData%\<App>\backups\YYYYMMDD_HHMM\`.
* **Журнал операций:** `stock_transactions` — источник аудита; дополнительно — `app.log` (rolling, 5×5МБ).
* **Восстановление после сбоя:** WAL‑режим SQLite обеспечивает целостность; при старте проверять и автоматически выполнять `PRAGMA integrity_check;`. ([SQLite][1])

---

## 15) Цвета/стили (строго, без лишнего декора)

* **Палитра:**

  * Текст/иконки: #111/#6A6A6A
  * Основной фон: #FAFAFA (светлая), #1E1E1E (тёмная)
  * Акцент: #2563EB (или системный AccentColor)
  * Статусы:

    * OK — нейтральный серо‑зелёный бордер
    * LOW — янтарный бордер
    * CRITICAL — красный бордер
* **Таблицы:** чёткие разделители строк, зебра‑фон 2–4%.

---

## 16) Набор пользовательских сценариев (MVP)

1. Открыть приложение → главная → клик «Склад» → дэшборд.
2. Ввести «рацияу5е» в поиск → попасть на группу «Baofeng UV‑5R», увидеть остатки и индикатор.
3. Создать новую рацию: единое имя, бренд/модель, мин. остаток, добавить синонимы «рация1в», «UV‑5R», сохранить.
4. Привязать комплектующие: «аккумулятор 1800 mAh — 1 шт (обяз.)», «антенна — 1 шт (обяз.)», «клипса — 1 шт (необяз.)».
5. Приход +20 → индикатор меняется на OK.
6. Отгрузка −5 → остаток/история обновились.
7. Корректировка до 12 шт → запись ADJUST, индикатор пересчитан.

---

## 17) План разработки (итерация 1)

* [ ] Базовый каркас WPF + MVVM, главное окно, плитка «Склад».
* [ ] Бургер‑меню (выдвижное), две вкладки.
* [ ] Модель БД + миграции (EF Core), включить WAL.
* [ ] Репозитории/сервисы: `ProductService`, `AliasService`, `InventoryService`, `TransactionService`, `BomService`, `SearchService`.
* [ ] Нормализация строк и FTS5.
* [ ] Дэшборд: таблица, фильтры, индикаторы, панель деталей.
* [ ] Управление товарами: формы, список синонимов, BOM‑редактор.
* [ ] Операции склада: IN/OUT/ADJUST (+ история).
* [ ] Импорт/экспорт CSV (минимум для групп и синонимов).
* [ ] Пакетирование MSIX, версия в «О программе».
* [ ] (Опц.) Проверка обновлений через Git Releases.

---

## 18) Acceptance‑критерии (MVP)

* Поиск по любому синониму находит правильную группу за < 100 мс на базе 5–10 тыс. alias.
* Индикаторы статусов пересчитываются мгновенно после операций.
* Привязка комплектующих: уникальные пары, сохранение количества, флажок «обяз.».
* Корректировка не допускает отрицательных on_hand (если пытаются — подсказка).
* Пакет MSIX устанавливается на чистую Windows 10/11 без доп. зависимостей.

---

## 19) Структура решения (рекомендация)

```
/src
  /CRM.App.Wpf            # WPF-приложение (Views/ViewModels/Resources)
  /CRM.Domain             # Доменные модели, DTO, валидаторы
  /CRM.Data               # EF Core DbContext, миграции, конфиг SQLite, FTS
  /CRM.Services           # Бизнес-логика (Inventory, Product, Alias, BOM, Search)
  /CRM.Infrastructure     # Логирование, Settings, UpdateChecker (Git Releases)
  /CRM.Tests              # Unit-тесты
/build
/tools
```

---

## 20) Псевдокод: нормализация alias

```csharp
string Normalize(string input)
{
    if (string.IsNullOrWhiteSpace(input)) return string.Empty;
    var s = input.Trim().ToLowerInvariant();
    s = s.Replace('ё', 'е');

    // Удаляем разделители и пробелы
    var sb = new StringBuilder(s.Length);
    foreach (var ch in s)
    {
        if (char.IsLetterOrDigit(ch)) sb.Append(ch);
        // Допускаем плюс, если важно для модели: if (ch == '+') sb.Append(ch);
    }
    // Простейшая раскладка/транслит опц. при необходимости
    return sb.ToString();
}
```

---

## 21) Будущее расширение (не в этой итерации)

* Несколько складов/ячейки; серийники; штрих‑коды/QR‑печать; документы; ролевая модель; аналитика продаж; интеграции и т.д.

---

## 22) Источники (иконки и доки)

* **Fluent UI System Icons (MIT), SVG‑набор от Microsoft.** Рекомендуется для Windows‑стиля. ([GitHub][3])

* **Tabler Icons (MIT), 24×24, строгие и читаемые.** ([Tabler][4])

* **Bootstrap Icons (MIT), широкий охват базовых пиктограмм.** ([icons.getbootstrap.com][5])

* **GitHub Releases API** — получение последнего релиза и ассетов (для автообновлений). ([GitHub Docs][6])

* **Squirrel.Windows** — средство установки/обновлений приложений из GitHub Releases (вариант реализации автоапдейта). ([GitHub][7])

* **SQLite — WAL (Write‑Ahead Logging)**: зачем и как включать. ([SQLite][1])

* **EF Core (SQLite provider)** — официальная документация и ограничения. ([Microsoft Learn][2])

* **MSIX упаковка для десктопа** (Visual Studio/CLI). ([Microsoft Learn][8])

---

## 23) Замечания по качеству и стабильности

* Включить `PRAGMA foreign_keys=ON`, покрыть FK индексами.
* Все публичные операции через `Service`‑слой + транзакции.
* Юнит‑тесты: нормализация, поиск, индикаторы, движения остатков.
* UI: обработка ошибок — ненавязчивые toast/панель статуса, понятные тексты.

---

## 24) Минимальные мок‑данные (для старта)

* `ProductGroup`:

  * **Baofeng UV‑5R** (type=radio, min_stock=5)
  * **Аккумулятор 1800 mAh UV‑5R** (type=accessory)
  * **Антенна SMA‑F UV‑5R** (type=accessory)

* `ProductAlias`:

  * UV5R, «рацияу5е», «рация1в» → группа UV‑5R
  * «BL‑5» → Аккумулятор
  * «SMAF антенна UV5R» → Антенна

* `BOM`: UV‑5R → (Аккумулятор×1, обяз.) + (Антенна×1, обяз.)

---

### Готово к разработке

* Каркас экрана, навигация, таблицы, формы и вся бизнес‑логика описаны. Начинаем с БД и сервисов, затем UI. В конце — упаковка и (опционально) автообновления через Git Releases/Squirrel.

```

::contentReference[oaicite:20]{index=20}
```

[1]: https://sqlite.org/wal.html?utm_source=chatgpt.com "Write-Ahead Logging"
[2]: https://learn.microsoft.com/en-us/ef/core/providers/sqlite/?utm_source=chatgpt.com "SQLite EF Core Database Provider"
[3]: https://github.com/microsoft/fluentui-system-icons?utm_source=chatgpt.com "microsoft/fluentui-system-icons"
[4]: https://tabler.io/icons?utm_source=chatgpt.com "Tabler Icons: 4950+ free vector icons for web design"
[5]: https://icons.getbootstrap.com/?utm_source=chatgpt.com "Bootstrap Icons · Official open source SVG icon library for ..."
[6]: https://docs.github.com/rest/releases/releases?utm_source=chatgpt.com "REST API endpoints for releases"
[7]: https://github.com/Squirrel/Squirrel.Windows?utm_source=chatgpt.com "Squirrel/Squirrel.Windows: An installation and update ..."
[8]: https://learn.microsoft.com/en-us/windows/msix/desktop/desktop-to-uwp-packaging-dot-net?utm_source=chatgpt.com "Package a desktop app from source code using Visual Studio"
