# Запуск из консоли

Выполняйте команды из папки `RasterScreensaver`.

### Открыть окно настроек

```powershell
dotnet run --project AvaloniaApplication1
```

### Автопоказ по имени каждые 3 секунды с эффектом «Шторка»

```powershell
dotnet run --project AvaloniaApplication1 -- --folder DemoImages --interval 3 --order name --transition Wipe --start
```

### Автопоказ в порядке папки каждые 2,5 секунды с увеличением

```powershell
dotnet run --project AvaloniaApplication1 -- --folder DemoImages --interval 2.5 --order folder --transition Zoom --start
```

### Ручное переключение стрелками без перехода

```powershell
dotnet run --project AvaloniaApplication1 -- --folder DemoImages --order name --transition Instant --manual --start
```

### Запуск из готового JSON

```powershell
dotnet run --project AvaloniaApplication1 -- --settings demo-settings.json --start
```

### Запуск из JSON с другим интервалом и эффектом

```powershell
dotnet run --project AvaloniaApplication1 -- --settings demo-settings.json --interval 5 --transition Crossfade --start
```
