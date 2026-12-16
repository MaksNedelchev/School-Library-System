# Система за управление на училищна библиотека

Учебен проект за автоматизиране на каталога, читателите и заеманията в училищна библиотека.
Приложението е изградено с **ASP.NET Core Razor Pages** и **EF Core + SQLite**, разделено на слоеве
с ясни отговорности и зависимости, насочени навътре към домейна.

> **Текущ статус:** Спринт 7 – търсене, просрочия и съхранение (завършен).
> Каталогът търси по думи в заглавие, автор и категория и показва наличността с
> филтър „само налични“. Просрочията се изчисляват спрямо текущата дата, а читател
> с просрочена книга не може да заеме нова, докато не я върне. Данните се пазят в
> SQLite файл и остават след рестартиране на приложението.

---

## Бърз старт

### Изисквания

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (10.0.100 или по-нов)
- Git

### Стартиране

```powershell
git clone <url-на-хранилището>
cd SchoolProject

dotnet tool restore
dotnet build
dotnet run --project src/LibraryManagement.Web
```

Приложението се отваря на **http://localhost:5163** (или на адреса, който конзолата покаже).

При първо стартиране EF Core прилага миграциите и създава `src/LibraryManagement.Web/library.db`.
Пътят се закача за папката на уеб проекта (`ContentRootPath`), така че базата е на едно и също
място независимо от директорията, от която е стартирано приложението. Файлът с базата не се
commit-ва – виж [.gitignore](.gitignore).

### Тестове

```powershell
dotnet test
```

### Полезни команди

| Команда | Действие |
|---|---|
| `dotnet build` | Компилира цялото решение |
| `dotnet test` | Изпълнява xUnit тестовете |
| `dotnet run --project src/LibraryManagement.Web` | Стартира уеб приложението |
| `dotnet ef migrations add <Име> --project src/LibraryManagement.Infrastructure --startup-project src/LibraryManagement.Web --output-dir Persistence/Migrations` | Добавя нова миграция |
| `dotnet ef database update --project src/LibraryManagement.Infrastructure --startup-project src/LibraryManagement.Web` | Прилага миграциите ръчно |

---

## Структура на решението

```text
SchoolProject/
├── src/
│   ├── LibraryManagement.Domain/          # Модел и бизнес правила, без външни зависимости
│   │   ├── Entities/                      # Book, BookCopy, Reader, Loan
│   │   ├── Enums/                         # BookCopyStatus, LoanStatus, ReaderType
│   │   └── Policies/                      # LoanPolicy (14 дни, максимум 3 заемания)
│   ├── LibraryManagement.Application/     # Бизнес логика и абстракции
│   │   ├── Abstractions/                  # ILibraryService, repository интерфейси, IUnitOfWork
│   │   ├── Models/                        # DTO за UI слоя, входни модели и резултати
│   │   ├── Services/                      # LibraryService
│   │   └── Validation/                    # Валидатори за входните данни
│   ├── LibraryManagement.Infrastructure/  # Данни
│   │   ├── Persistence/                   # DbContext, конфигурации, repository-та
│   │   └── Persistence/Migrations/        # EF Core миграции
│   └── LibraryManagement.Web/             # Razor Pages UI
│       ├── Infrastructure/                # Помощни разширения за ModelState
│       ├── Models/                        # Form модели за страниците
│       ├── Pages/                         # Табло, каталог, читатели, заемания
│       └── wwwroot/                       # CSS, JS, Bootstrap
├── tests/
│   └── LibraryManagement.Tests/           # xUnit: домейн, Application и SQLite интеграция
├── docs/
│   ├── 04_architecture.md                 # Архитектурна схема и решения
│   ├── 05_books_and_readers.md            # Спринт 5 – книги, копия и читатели
│   ├── 06_loans_and_returns.md            # Спринт 6 – заемане и връщане
│   ├── 07_search_overdue_persistence.md   # Спринт 7 – търсене, просрочия, съхранение
│   ├── backlog.md                         # Продуктов и спринт backlog
│   ├── sprints/                           # Документи от Спринт 1–3
│   └── prototype/                         # HTML прототип от Спринт 3
├── CONTRIBUTING.md                        # Правила за екипна работа
├── LibraryManagement.sln
├── global.json
└── dotnet-tools.json
```

---

## Архитектура накратко

| Слой | Проект | Отговорност |
|---|---|---|
| **Domain** | `LibraryManagement.Domain` | Същности, връзки, инварианти и правила за срокове/просрочия (`Loan.IsOverdue`, `Reader.HasOverdueLoans`). Не зависи от нищо. |
| **Application** | `LibraryManagement.Application` | `LibraryService` координира търсенето, заемането и връщането; интерфейсите пазят бизнес логиката независима от EF Core. |
| **Infrastructure** | `LibraryManagement.Infrastructure` | EF Core `DbContext`, конфигурации на таблиците, repository реализации, миграции, SQLite файл. |
| **Web** | `LibraryManagement.Web` | Razor Pages и PageModels. Извиква само `ILibraryService`; не познава базата. |
| **Tests** | `LibraryManagement.Tests` | xUnit тестове за домейна, валидацията, услугата и интеграция с SQLite (вкл. файлова база след рестарт). |

Правило за зависимости:

```text
Web ──▶ Application ──▶ Domain
 │            ▲
 └──▶ Infrastructure ──┘
```

- `Domain` не зависи от никого.
- `Application` зависи само от `Domain`.
- `Infrastructure` реализира интерфейсите на `Application`.
- `Web` е composition root – свързва Application и Infrastructure в `Program.cs`.

Пълна диаграма, таблица с отговорности, схема на базата и обосновка на решенията:
**[docs/04_architecture.md](docs/04_architecture.md)**.

---

## Документация

| Документ | Съдържание |
|---|---|
| [docs/01_problem_and_goal.md](docs/sprints/01_problem_and_goal.md) | Проблем, потребители, цел и критерии за успех (Спринт 1) |
| [docs/02_requirements_and_backlog.md](docs/sprints/02_requirements_and_backlog.md) | MVP обхват, функционални/нефункционални изисквания, бизнес правила (Спринт 2) |
| [docs/03_user_scenarios_prototype.md](docs/sprints/03_user_scenarios_prototype.md) | User stories, use cases и прототип (Спринт 3) |
| [docs/04_architecture.md](docs/04_architecture.md) | Архитектура, класове, връзки, база данни, решения (Спринт 4) |
| [docs/05_books_and_readers.md](docs/05_books_and_readers.md) | Книги, копия и читатели – операции, валидация и тестове (Спринт 5) |
| [docs/06_loans_and_returns.md](docs/06_loans_and_returns.md) | Заемане и връщане – правила, защита от двойно заемане и тестове (Спринт 6) |
| [docs/07_search_overdue_persistence.md](docs/07_search_overdue_persistence.md) | Търсене, просрочия, блокиране на заемане, съхранение и грешки (Спринт 7) |
| [docs/backlog.md](docs/backlog.md) | Продуктов backlog, Спринт 7 board и план за Спринт 8 |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Git workflow, конвенции за commits, code review и Definition of Done |

---

## Технологии

- **.NET 10** / ASP.NET Core Razor Pages
- **Entity Framework Core 10** + SQLite
- **Bootstrap 5** + собствен CSS
- **xUnit** за тестове
- **Git** с Conventional Commits

---

## Пътна карта

| Спринт | Тема | Статус |
|---|---|---|
| 1 | Проблем и цел | ✅ Завършен |
| 2 | Обхват, изисквания и backlog | ✅ Завършен |
| 3 | Потребителски сценарии и прототип | ✅ Завършен |
| 4 | Архитектура и организация на проекта | ✅ Завършен |
| 5 | Книги, екземпляри и читатели | ✅ Завършен |
| 6 | Заемане и връщане на книги | ✅ Завършен |
| 7 | Търсене, просрочия и съхранение | ✅ Завършен |
| 8 | История, справки и филтри | ⏳ Предстои |

---

## Екипна работа

- Основният клон е `main` и винаги трябва да се компилира и стартира.
- Работата се извършва в кратки feature клонове: например `feature/sprint-7-search-overdue`.
- Commit съобщенията следват [Conventional Commits](https://www.conventionalcommits.org/):
  `feat:`, `fix:`, `docs:`, `test:`, `refactor:`, `chore:`.
- Всяка промяна минава през pull request и поне едно ревю.
- Подробности и checklist: [CONTRIBUTING.md](CONTRIBUTING.md).

---

## Известни ограничения (Спринт 7)

- Няма екран с история на приключените заемания – предстои в Спринт 8.
- Няма изтриване на книги и читатели – изисква правила за активни заемания (BR-20).
- Няма справки/статистика, удължаване на срока, резервации или известия за просрочие.
- Статус „Заето“ не се задава ръчно; управлява се само от процеса по заемане.
- Търсенето и филтрирането са в паметта, за да работят коректно с кирилица; за MVP обем това е достатъчно.
- Няма автентикация и роли – те са в разширенията (EXT-01/EXT-02).
