# Решение проблем при запуске

## Проблема: Приложение запускается и сразу закрывается

### Обновлено: добавлена обработка ошибок

Я добавил детальную обработку ошибок с MessageBox и логированием. Теперь при запуске:

1. **Если есть ошибка** - вы увидите окно с описанием ошибки
2. **Логи сохраняются** в `%AppData%\CRM\logs\app-YYYYMMDD.log`

### Шаги для диагностики:

#### 1. Запуск из Visual Studio / Rider (рекомендуется)
```
1. Откройте CRM.sln в Visual Studio или JetBrains Rider
2. Установите CRM.App.Wpf как стартовый проект
3. Нажмите F5 (Debug) - вы увидите точное место ошибки
```

#### 2. Запуск из командной строки с логами
```cmd
cd C:\путь\к\проекту\тбсцрм
dotnet run --project src\CRM.App.Wpf
```

Если приложение падает, откройте лог:
```
%AppData%\CRM\logs\app-YYYYMMDD.log
```

#### 3. Проверка окружения

**Требования:**
- Windows 10/11
- .NET 8 Runtime (Desktop) установлен
- Права на запись в %AppData%

**Проверить установку .NET:**
```cmd
dotnet --list-runtimes
```

Должно быть: `Microsoft.WindowsDesktop.App 8.0.x`

Если нет - установить:
https://dotnet.microsoft.com/download/dotnet/8.0

#### 4. Ручная очистка данных

Если проблема с БД, удалите и дайте пересоздаться:
```
%AppData%\CRM\warehouse.db
%AppData%\CRM\warehouse.db-wal
%AppData%\CRM\warehouse.db-shm
```

### Типичные ошибки:

#### Ошибка 1: "Could not load file or assembly..."
**Решение:** Установите .NET 8 Desktop Runtime

#### Ошибка 2: "Access denied" при работе с файлами
**Решение:** Запустите от имени администратора или проверьте права на %AppData%

#### Ошибка 3: SQLite ошибки
**Решение:** 
- Удалите файлы БД из %AppData%\CRM\
- Перезапустите приложение

#### Ошибка 4: XAML ошибки (XamlParseException)
**Решение:** Пересоберите проект:
```cmd
dotnet clean
dotnet build -c Release
```

### Где найти логи:

Windows:
```
C:\Users\[ИмяПользователя]\AppData\Roaming\CRM\logs\
```

Или через командную строку:
```cmd
echo %AppData%\CRM\logs
explorer %AppData%\CRM\logs
```

### Сборка для распространения

Для создания самодостаточного приложения:

```cmd
dotnet publish src/CRM.App.Wpf -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

Exe файл будет в:
```
src\CRM.App.Wpf\bin\Release\net8.0-windows\win-x64\publish\CRM.Warehouse.exe
```

### Контакты для поддержки

Если проблема не решается:
1. Проверьте логи в %AppData%\CRM\logs\
2. Сделайте скриншот окна ошибки (если появляется)
3. Отправьте разработчику

## Известные ограничения

- Приложение работает только на Windows 10/11
- Требуется .NET 8 Desktop Runtime
- Не работает через Wine/macOS (только нативная Windows)

