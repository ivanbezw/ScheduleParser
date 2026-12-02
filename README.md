# ScheduleParser

[English](#english) | [Русский](#русский)

---

## English

Console application for .NET 11 designed to synchronize educational schedules from WebDAV cloud storage to a GitHub Gist in JSON format.

### Features
- WebDAV integration: Automatically discovers and downloads .xlsx files from OpenCloud.
- Excel parsing: Processes complex layouts and merged cells using ExcelDataReader.
- Data management: Merges new entries with existing schedule.json, sorts by date, and removes expired records.
- Configuration: Stores tokens and URLs in a local config.json (excluded from version control).
- GitHub API: Updates a target Gist using the PATCH method.

### Phone Widget Integration
After the program successfully runs and updates the Gist, you can fetch the schedule directly into a phone widget (such as KWGT, Custom Widgets, or scriptable widget apps on Android/iOS) that supports JavaScript scripts and HTTP requests. 

Use the Raw URL of your Gist file (the direct link to the JSON content provided by GitHub) to display real-time schedule updates on your home screen.

### GitHub Setup

#### Creating a Gist
1. Go to https://gist.github.com
2. Enter a filename (e.g., Shedule.json)
3. Add any placeholder content (e.g., {})
4. Click Create secret gist or Create public gist
5. The Gist ID is the long alphanumeric string at the end of the URL in your browser's address bar (https://gist.github.com/[username]/[ID]).

#### Getting a Personal Access Token
1. Go to https://github.com/settings/tokens
2. Click Generate new token (classic)
3. Give it a descriptive name
4. Select the gist scope
5. Click Generate token and copy it immediately (it will not be shown again)

### Installation

#### Prerequisites
- .NET 11 SDK

#### Setup
1. Clone the repository:
   git clone https://github.com/yourusername/ScheduleParser.git
   cd ScheduleParser

2. Build the project:
   dotnet build -c Release

#### Configuration
The application will prompt for the following settings on its first run:
- OpenCloud WebDAV URL
- Target Group Number
- GitHub Personal Access Token (with gist scope)
- Gist ID

Settings are saved to config.json.

### Tech Stack
- C# / .NET 11
- ExcelDataReader
- System.Text.Json
- HttpClient

---

## Русский

Консольное приложение для .NET 11, предназначенное для синхронизации учебного расписания из облачного хранилища WebDAV в GitHub Gist в формате JSON.

### Функциональность
- Интеграция с WebDAV: Автоматический поиск и загрузка .xlsx файлов.
- Парсинг Excel: Обработка сложных таблиц и объединенных ячеек через ExcelDataReader.
- Управление данными: Слияние новых данных с существующим schedule.json, сортировка по дате и удаление прошедших записей.
- Конфигурация: Хранение токенов и URL в локальном файле config.json (исключен из репозитория).
- GitHub API: Обновление Gist с использованием метода PATCH.

### Использование в виджетах телефона
После успешной работы программы и обновления гиста вы можете получать актуальное расписание прямо на экран телефона с помощью мобильных виджетов (например, KWGT, Custom Widgets или других приложений для виджетов на Android/iOS), поддерживающих JavaScript-скрипты и сетевые запросы.

Для этого используйте прямую Raw-ссылку на ваш JSON-файл в Gist, чтобы выводить расписание в реальном времени.

### Настройка GitHub

#### Создание Gist
1. Перейдите на https://gist.github.com
2. Введите имя файла (например, Shedule.json)
3. Добавьте любой текст-заглушку {}
4. Нажмите Create secret gist или Create public gist
5. ID Gist — это длинная буквенно-цифровая строка в конце URL в адресной строке браузера (https://gist.github.com/[username]/[ID]).

#### Получение токена доступа
1. Перейдите в https://github.com/settings/tokens
2. Нажмите Generate new token (classic)
3. Укажите название токена
4. Выберите область доступа (scope) gist
5. Нажмите Generate token и сразу скопируйте его (он будет показан только один раз)

### Установка

#### Требования
- .NET 11 SDK

#### Развертывание
1. Клонирование репозитория:
   git clone https://github.com/yourusername/ScheduleParser.git
   cd ScheduleParser

2. Сборка:
   dotnet build -c Release

#### Настройка
При первом запуске приложение запросит следующие параметры:
- URL WebDAV хранилища
- Номер целевой группы
- GitHub Personal Access Token (с правами на gist)
- ID Gist

Параметры сохраняются в config.json.

### Технологический стек
- C# / .NET 11
- ExcelDataReader
- System.Text.Json
- HttpClient
