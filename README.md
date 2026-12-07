# PPASK-Lab13 — сповіщення про аварії через Telegram (BuildingControl, варіант 2)

Лабораторна робота №13 з прикладного програмування автоматизованих систем керування. Основа — PPASK-Lab12.

Вебзастосунок `BuildingControl.Web` сам перевіряє пороги датчиків на сервері (`AlarmMonitor`) і при зміні стану «норма → аварія» та «аварія → норма» розсилає повідомлення в усі канали (`NotificationService`): Telegram (`TelegramChannel`) і журнал застосунку (`LogChannel`). Між двома аваріями одного датчика діє пауза Cooldown = 1 хв.

Токен бота не зберігається в репозиторії: використовуються User Secrets.

```powershell
cd BuildingControl.Web
dotnet user-secrets set "Telegram:BotToken" "<токен від @BotFather>"
dotnet user-secrets set "Telegram:ChatId" "<chat id>"
```

Для запуску створіть `BuildingControl.Web/appsettings.Development.json` за зразком `appsettings.Development.example.json`.
