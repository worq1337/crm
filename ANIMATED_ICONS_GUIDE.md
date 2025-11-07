# Руководство по добавлению анимированных иконок

## Вариант 1: Lottie (Рекомендуется) ⭐

### Установка

Добавьте NuGet пакет в `CRM.App.Wpf`:

```bash
dotnet add src/CRM.App.Wpf package LottieSharp
```

Или в `.csproj`:

```xml
<PackageReference Include="LottieSharp" Version="1.0.0" />
```

### Где взять анимации:

1. **LottieFiles** - https://lottiefiles.com/
   - Тысячи бесплатных анимаций
   - Можно скачать JSON
   - Пример: поиск "loading", "success", "error"

2. **Создать свои в After Effects:**
   - Установить плагин Bodymovin
   - Экспортировать в JSON
   - Поместить в `Resources/Animations/`

### Использование в XAML:

```xml
xmlns:lottie="clr-namespace:LottieSharp;assembly=LottieSharp"

<!-- Анимированная иконка загрузки -->
<lottie:LottieAnimationView 
    Source="pack://application:,,,/Resources/Animations/loading.json"
    Width="100" Height="100"
    AutoPlay="True"
    RepeatCount="-1"/>
```

### Пример интеграции в проект:

```xml
<!-- Анимированная кнопка "Поиск" -->
<Button Style="{StaticResource ButtonPrimary}">
    <StackPanel Orientation="Horizontal">
        <lottie:LottieAnimationView 
            Source="/Resources/Animations/search.json"
            Width="24" Height="24"
            AutoPlay="True"/>
        <TextBlock Text="Поиск" Margin="8,0,0,0"/>
    </StackPanel>
</Button>
```

### Структура папок:

```
src/CRM.App.Wpf/
└── Resources/
    └── Animations/
        ├── loading.json
        ├── success.json
        ├── error.json
        ├── search.json
        └── warehouse.json
```

### Пример кода (C#):

```csharp
// Программное управление анимацией
var animation = new LottieAnimationView
{
    Source = new Uri("pack://application:,,,/Resources/Animations/loading.json"),
    Width = 100,
    Height = 100,
    AutoPlay = true,
    RepeatCount = -1 // бесконечный цикл
};

// Запуск/остановка
animation.Play();
animation.Pause();
animation.Stop();
```

---

## Вариант 2: XAML Storyboard (Нативный WPF)

Создание анимации через чистый XAML, без внешних библиотек.

### Пример - пульсирующая иконка:

```xml
<Path x:Name="IconPath" 
      Data="{StaticResource IconSearch}"
      Fill="{DynamicResource AccentBrush}"
      Width="24" Height="24">
    <Path.Triggers>
        <EventTrigger RoutedEvent="Loaded">
            <BeginStoryboard>
                <Storyboard RepeatBehavior="Forever" AutoReverse="True">
                    <DoubleAnimation 
                        Storyboard.TargetProperty="Opacity"
                        From="1.0" To="0.5"
                        Duration="0:0:1"
                        EasingFunction="{StaticResource EaseInOut}"/>
                </Storyboard>
            </BeginStoryboard>
        </EventTrigger>
    </Path.Triggers>
</Path>
```

### Пример - вращающаяся иконка (загрузка):

```xml
<Path Data="{StaticResource IconSettings}"
      Fill="{DynamicResource TextPrimaryBrush}"
      Width="24" Height="24"
      RenderTransformOrigin="0.5,0.5">
    <Path.RenderTransform>
        <RotateTransform x:Name="RotateTransform"/>
    </Path.RenderTransform>
    <Path.Triggers>
        <EventTrigger RoutedEvent="Loaded">
            <BeginStoryboard>
                <Storyboard>
                    <DoubleAnimation 
                        Storyboard.TargetName="RotateTransform"
                        Storyboard.TargetProperty="Angle"
                        From="0" To="360"
                        Duration="0:0:2"
                        RepeatBehavior="Forever"/>
                </Storyboard>
            </BeginStoryboard>
        </EventTrigger>
    </Path.Triggers>
</Path>
```

### Создать в ResourceDictionary:

```xml
<!-- Resources/Animations/LoadingAnimation.xaml -->
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    
    <Storyboard x:Key="SpinAnimation" RepeatBehavior="Forever">
        <DoubleAnimation 
            Storyboard.TargetProperty="(UIElement.RenderTransform).(RotateTransform.Angle)"
            From="0" To="360"
            Duration="0:0:1.5"/>
    </Storyboard>
    
    <Storyboard x:Key="PulseAnimation" RepeatBehavior="Forever" AutoReverse="True">
        <DoubleAnimation 
            Storyboard.TargetProperty="(UIElement.RenderTransform).(ScaleTransform.ScaleX)"
            From="1.0" To="1.2"
            Duration="0:0:0.8"/>
        <DoubleAnimation 
            Storyboard.TargetProperty="(UIElement.RenderTransform).(ScaleTransform.ScaleY)"
            From="1.0" To="1.2"
            Duration="0:0:0.8"/>
    </Storyboard>
    
</ResourceDictionary>
```

---

## Вариант 3: AnimatedGIF (Простой, но ограниченный)

### Установка:

```bash
dotnet add src/CRM.App.Wpf package WpfAnimatedGif
```

### Использование:

```xml
xmlns:gif="http://wpfanimatedgif.codeplex.com"

<Image gif:ImageBehavior.AnimatedSource="Resources/loading.gif"
       Width="50" Height="50"/>
```

**Минусы:**
- Растровая графика (пиксели при масштабировании)
- Больший размер файлов
- Нет контроля над анимацией

---

## Сравнение форматов:

| Формат | Размер | Качество | Контроль | Сложность |
|--------|--------|----------|----------|-----------|
| **Lottie (JSON)** | ⭐⭐⭐⭐⭐ Очень маленький | ⭐⭐⭐⭐⭐ Векторный | ⭐⭐⭐⭐⭐ Полный | ⭐⭐⭐ Средняя |
| **XAML Storyboard** | ⭐⭐⭐⭐⭐ Нет файлов | ⭐⭐⭐⭐⭐ Векторный | ⭐⭐⭐⭐ Хороший | ⭐⭐⭐⭐ Высокая |
| **GIF** | ⭐⭐ Большой | ⭐⭐ Растровый | ⭐ Минимальный | ⭐⭐⭐⭐⭐ Простая |

---

## Рекомендации для вашего проекта:

### 1. Для индикаторов загрузки:
**Используйте Lottie** - готовые анимации с LottieFiles.com

### 2. Для простых эффектов (hover, click):
**Используйте XAML Storyboard** - нативный WPF, не требует библиотек

### 3. Для статус-индикаторов:
**Используйте XAML** - простые анимации (пульсация, вращение)

---

## Готовые примеры для вашего CRM:

### 1. Анимированная иконка "Загрузка данных":

```xml
<!-- Spinner для загрузки -->
<Border Width="40" Height="40" 
        HorizontalAlignment="Center" 
        VerticalAlignment="Center">
    <Path Data="M 20,4 A 16,16 0 0,1 36,20"
          Stroke="{DynamicResource AccentBrush}"
          StrokeThickness="3"
          RenderTransformOrigin="0.5,0.5">
        <Path.RenderTransform>
            <RotateTransform/>
        </Path.RenderTransform>
        <Path.Triggers>
            <EventTrigger RoutedEvent="Loaded">
                <BeginStoryboard>
                    <Storyboard RepeatBehavior="Forever">
                        <DoubleAnimation 
                            Storyboard.TargetProperty="(UIElement.RenderTransform).(RotateTransform.Angle)"
                            From="0" To="360"
                            Duration="0:0:1"/>
                    </Storyboard>
                </BeginStoryboard>
            </EventTrigger>
        </Path.Triggers>
    </Path>
</Border>
```

### 2. Пульсирующий индикатор для критичного остатка:

```xml
<Ellipse Width="12" Height="12" 
         Fill="{StaticResource StatusCriticalBrush}"
         RenderTransformOrigin="0.5,0.5">
    <Ellipse.RenderTransform>
        <ScaleTransform/>
    </Ellipse.RenderTransform>
    <Ellipse.Triggers>
        <EventTrigger RoutedEvent="Loaded">
            <BeginStoryboard>
                <Storyboard RepeatBehavior="Forever" AutoReverse="True">
                    <DoubleAnimation 
                        Storyboard.TargetProperty="(UIElement.RenderTransform).(ScaleTransform.ScaleX)"
                        From="1.0" To="1.3"
                        Duration="0:0:0.6"/>
                    <DoubleAnimation 
                        Storyboard.TargetProperty="(UIElement.RenderTransform).(ScaleTransform.ScaleY)"
                        From="1.0" To="1.3"
                        Duration="0:0:0.6"/>
                </Storyboard>
            </BeginStoryboard>
        </EventTrigger>
    </Ellipse.Triggers>
</Ellipse>
```

### 3. Плавное появление элемента:

```xml
<Border Opacity="0">
    <Border.Triggers>
        <EventTrigger RoutedEvent="Loaded">
            <BeginStoryboard>
                <Storyboard>
                    <DoubleAnimation 
                        Storyboard.TargetProperty="Opacity"
                        From="0" To="1"
                        Duration="0:0:0.3"/>
                </Storyboard>
            </BeginStoryboard>
        </EventTrigger>
    </Border.Triggers>
    <!-- Ваш контент -->
</Border>
```

---

## Полезные ресурсы:

1. **LottieFiles** - https://lottiefiles.com/
   - Категория "Business" для профессиональных иконок
   - Категория "Loader" для индикаторов загрузки

2. **Fluent UI Lottie** - анимированные версии Fluent иконок
   - https://github.com/microsoft/fluentui-system-icons

3. **XAML анимации** - документация Microsoft
   - https://learn.microsoft.com/en-us/dotnet/desktop/wpf/graphics-multimedia/animation-overview

---

## Интеграция в ваш проект (пошагово):

### Шаг 1: Выбрать подход

Для CRM Склад рекомендую **комбинацию**:
- Lottie для сложных анимаций (если нужно)
- XAML Storyboard для простых эффектов (hover, loading)

### Шаг 2: Добавить папку анимаций

```
src/CRM.App.Wpf/Resources/Animations/
```

### Шаг 3: Создать ResourceDictionary

```xml
<!-- Resources/Animations/AnimationResources.xaml -->
<ResourceDictionary>
    <!-- Все ваши анимации здесь -->
</ResourceDictionary>
```

### Шаг 4: Подключить в App.xaml

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <!-- Существующие -->
            <ResourceDictionary Source="Resources/Animations/AnimationResources.xaml"/>
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

---

## Мой совет для вашего проекта:

Начните с **XAML Storyboard** для:
- Спиннер загрузки данных
- Пульсация для критичных остатков
- Плавное появление окон

Это не требует дополнительных библиотек и уже встроено в WPF!

Если позже понадобятся сложные анимации - добавьте Lottie.

