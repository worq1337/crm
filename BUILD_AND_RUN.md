# Инструкции по сборке и запуску

## Быстрый старт (для разработчика)

### 1. Требования
- Windows 10/11 (или виртуальная машина)
- .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0
- Visual Studio 2022 или JetBrains Rider (опционально)

### 2. Клонирование и сборка

```cmd
cd C:\путь\к\проекту\тбсцрм

# Восстановить пакеты
dotnet restore

# Собрать проект
dotnet build
```

### 3. Запуск (Debug)

```cmd
dotnet run --project src\CRM.App.Wpf
```

### 4. Запуск (Release)

```cmd
dotnet build -c Release
dotnet run --project src\CRM.App.Wpf -c Release
```

## Сборка для распространения

### Вариант 1: Self-Contained (рекомендуется для виртуалки)

Создаёт один EXE со всеми зависимостями (не требует установки .NET):

```cmd
dotnet publish src/CRM.App.Wpf -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Результат:
```
src\CRM.App.Wpf\bin\Release\net8.0-windows\win-x64\publish\CRM.Warehouse.exe
```

Размер: ~80-100 MB (включает .NET Runtime)

### Вариант 2: Framework-Dependent (меньше размер)

Требует установки .NET 8 Desktop Runtime на целевой машине:

```cmd
dotnet publish src/CRM.App.Wpf -c Release -r win-x64 --no-self-contained
```

Результат:
```
src\CRM.App.Wpf\bin\Release\net8.0-windows\win-x64\publish\CRM.Warehouse.exe
```

Размер: ~5-10 MB

**На целевой машине нужно установить:**
https://dotnet.microsoft.com/download/dotnet/8.0/runtime
(выбрать "Desktop Runtime")

## Запуск на виртуальной машине Windows

### Подготовка виртуалки:

1. **Установите .NET 8 Desktop Runtime** (если используете Framework-Dependent)
   - Скачать: https://dotnet.microsoft.com/download/dotnet/8.0/runtime
   - Выбрать: "Run desktop apps" → "Download x64"

2. **Скопируйте файлы:**
   - Вариант 1: Только `CRM.Warehouse.exe` (если self-contained)
   - Вариант 2: Всю папку `publish\` (если framework-dependent)

3. **Запустите:**
   - Двойной клик на `CRM.Warehouse.exe`
   - Или через cmd: `CRM.Warehouse.exe`

### Первый запуск:

При первом запуске приложение:
1. Создаст папку `%AppData%\CRM\`
2. Создаст базу данных `warehouse.db`
3. Заполнит тестовыми данными (UV-5R + комплектующие)
4. Откроет главное окно

### Если приложение не запускается:

См. **TROUBLESHOOTING.md**

## Структура данных после запуска

```
%AppData%\CRM\
├── warehouse.db           # База данных SQLite
├── warehouse.db-wal       # WAL файл (для транзакций)
├── warehouse.db-shm       # Shared memory файл
├── settings.json          # Настройки приложения
├── logs\
│   └── app-YYYYMMDD.log  # Логи (новый файл каждый день)
└── backups\              # Резервные копии
    └── YYYYMMDD_HHMM\
        └── warehouse.db
```

## Горячие клавиши

### Главное окно:
- `Enter` - открыть модуль "Склад"
- `Ctrl+U` - проверка обновлений (заглушка)

### Модуль "Склад":
- `Ctrl+B` - открыть/закрыть меню
- `Esc` - закрыть меню

## Тестовые данные

После первого запуска в БД будут созданы:

**Товары:**
1. **Baofeng UV-5R** (Рация)
   - Остаток: 10 шт (8 доступно, 2 в резерве)
   - Синонимы: UV5R, рацияу5е, рация1в
   - Комплектующие: Аккумулятор x1, Антенна x1

2. **Аккумулятор 1800 mAh** (Комплектующее)
   - Остаток: 25 шт
   - Синонимы: BL-5, аккумулятор уф5р

3. **Антенна SMA-F** (Комплектующее)
   - Остаток: 30 шт (25 доступно, 5 в резерве)
   - Синонимы: SMAF антенна UV5R, антенна уф5р

**История операций:**
- Приход товаров
- Отгрузки
- Резервирования

## Переключение темы

Приложение поддерживает светлую и тёмную темы:
- Кнопка в правом верхнем углу (иконка солнца)
- Тема сохраняется в `settings.json`

## Отладка

### Visual Studio / Rider:

1. Откройте `CRM.sln`
2. Установите breakpoint в `App.xaml.cs` → `OnStartup`
3. F5 (Start Debugging)

### Просмотр логов в реальном времени:

```cmd
# Windows PowerShell
Get-Content $env:AppData\CRM\logs\app-*.log -Wait -Tail 50
```

### Очистка данных для чистого теста:

```cmd
del /F /Q %AppData%\CRM\warehouse.db*
del /F /Q %AppData%\CRM\settings.json
```

## Производительность

- База данных: SQLite с WAL режимом
- Таблицы: виртуализация (1000+ записей без лагов)
- FTS5: полнотекстовый поиск (быстро даже на 10000+ синонимов)
- Темы: переключение без перезапуска

## Резервные копии

Автоматически создаются:
- При закрытии приложения
- Сохраняется до 10 последних копий
- Путь: `%AppData%\CRM\backups\`

Восстановление (вручную):
1. Закрыть приложение
2. Скопировать файл из backup папки
3. Заменить `warehouse.db`
4. Запустить приложение

