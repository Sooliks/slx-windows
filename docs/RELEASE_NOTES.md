# SLX VPN 0.1.0-alpha.38

- Карточка показывает время последней успешной проверки VPN. Если служба вернула старую отметку, например после сна, SLX ждёт нового подтверждения. Состояние защиты видно отдельно.
- Пока выполняется подключение, переподключение или отключение, промежуточный ответ о прошлом сеансе больше не возвращает зелёный статус.
- В диагностике уточнена разница между результатом последней попытки и общим числом инцидентов.
- Сохранены обновлённое меню, быстрые действия, скрытый ввод ссылки, автоматический поиск обновлённых приложений в известных папках, четыре темы и добровольные отчёты из раздела «Помощь».

Windows 10 (19041+) и 11, x64. Предварительная сборка без подписи SLX. Подпись поставщика Wintun сохранена. Не отключайте защиту Windows. Полная системная приёмка на чистых компьютерах продолжается.

## English

The connection card now uses the time of the successful VPN check when available. It waits for fresh network evidence if the service returns an outdated check after sleep. Intermediate replies from a previous session no longer flash a connected state during connect, reconnect or disconnect. Diagnostics distinguish the latest failed attempt from the incident total. This unsigned Windows x64 preview includes the revised navigation, masked input, supported application path updates, four themes and opt-in support reports.
