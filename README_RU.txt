GTA VI Status Manager — версия без Python

Параметры уже внесены:
- Discord Application ID: 1575935178990158026
- Название активности: Grand Theft Auto VI
- Asset key большой картинки: grandtheftautovi
- Нижняя строка по умолчанию: На PlayStation 5

Это проект C# / .NET 8 WinForms. Python не нужен. Самостоятельный EXE собирается через GitHub Actions на Windows runner.

Как получить готовый EXE:
1. Создай новый пустой репозиторий на GitHub.
2. Загрузи в него все файлы и папку .github из этого архива (не загружай сам zip).
3. Открой вкладку Actions. Если GitHub попросит разрешить Actions — подтверди.
4. Дождись зелёной галочки у workflow "Build Windows EXE".
5. Открой завершившийся запуск, внизу раздел Artifacts и скачай GTA-VI-Status-Manager-Windows-x64.
6. Распакуй архив и запусти GTA VI Status Manager.exe.

Требования:
- Windows 10/11 x64.
- Обычный Discord для Windows должен быть запущен.
- Rich Presence должен быть доступен для приложения в Discord Developer Portal.
- Ключ картинки должен точно совпадать с Asset Key в Art Assets.

Примечание:
Имя активности, которое отправляет программа, — Grand Theft Auto VI через details/state. Discord может также показывать имя приложения из Developer Portal. Для точного отображения названия самого приложения переименуй приложение в Developer Portal в Grand Theft Auto VI.
