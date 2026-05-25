# SmartAgent

Умный десктопный AI-агент для Windows с маршрутизацией запросов между LLM-провайдерами.

## Возможности

- Поддержка **OpenAI** (GPT-4o), **Anthropic** (Claude) и локальных моделей через **Ollama**
- **Smart Router** — автоматически выбирает лучшую модель под задачу (чат, код, отладка, математика, перевод, творчество)
- Мониторинг ресурсов системы (GPU VRAM, RAM)
- Стриминг ответов в реальном времени
- MVVM архитектура (CommunityToolkit.Mvvm)

## Сборка

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project SmartAgent.UI
```

## Требования

- .NET 8 SDK
- Windows 10/11
- (Опционально) Ollama для локальных моделей: https://ollama.com
- (Опционально) API ключи OpenAI и/или Anthropic

## Структура

```
SmartAgent.Core/       # Логика: агент, роутер, память
SmartAgent.Providers/  # Провайдеры: Ollama, OpenAI, Anthropic
SmartAgent.UI/         # WPF интерфейс
SmartAgent.Tests/      # Модульные тесты (xUnit)
```

## Конфигурация

Настройки (API ключи) сохраняются в `%APPDATA%/SmartAgent/config.json`.
