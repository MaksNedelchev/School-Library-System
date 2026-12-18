# Система за управление на училищна библиотека

Учебен проект за автоматизиране на каталога, читателите и заеманията в училищна библиотека.
Приложението е изградено с **ASP.NET Core Razor Pages** и **EF Core + SQLite**, разделено на слоеве
с ясни отговорности и зависимости, насочени навътре към домейна.

> **Текущ статус:** Спринт 8 – интеграционно QA и release candidate `v0.8.0-rc.1` (завършен).
> Модулите „Книги“, „Читатели“ и „Заеми“ работят заедно в проверен end-to-end сценарий
> (книга → копие → читател → заемане → връщане). Откритите дефекти – уникалност с кирилица
> в различен регистър и необработени конфликти при запис – са поправени и ретествани.
> `dotnet test` минава **151/151** теста в Debug и Release, `dotnet build` е без warnings.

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

Пакетът съдържа **151 xUnit теста**: домейн и валидация (49), компонентни тестове на
услугата (78), интеграционни тестове с реален SQLite (22) и HTTP end-to-end тестове
през Razor Pages (2). Тестовият проект използва `Microsoft.AspNetCore.Mvc.Testing`
за стартиране на приложението в паметта с изолирана временна база.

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
│   └── LibraryManagement.Tests/           # xUnit: домейн, Application, SQLite интеграция и HTTP E2E
├── docs/
│   ├── 04_architecture.md                 # Архитектурна схема и решения
│   ├── 05_books_and_readers.md            # Спринт 5 – книги, копия и читатели
│   ├── 06_loans_and_returns.md            # Спринт 6 – заемане и връщане
│   ├── 07_search_overdue_persistence.md   # Спринт 7 – търсене, просрочия, съхранение
│   ├── 08_test_plan.md                    # Спринт 8 – план за тестване
│   ├── 08_test_execution_results.md       # Спринт 8 – резултати и ретрест
│   ├── 08_defect_register.md              # Спринт 8 – регистър на дефектите
│   ├── 08_release_candidate.md            # Спринт 8 – release candidate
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
| [docs/08_test_plan.md](docs/08_test_plan.md) | План за интеграционно тестване – компонентни, интеграционни, E2E и регресионни тестове (Спринт 8) |
| [docs/08_test_execution_results.md](docs/08_test_execution_results.md) | Резултати от тестовете, ретрест и release проверки (Спринт 8) |
| [docs/08_defect_register.md](docs/08_defect_register.md) | Регистър на дефектите – поправки, ретрест и остатъчни рискове (Спринт 8) |
| [docs/08_release_candidate.md](docs/08_release_candidate.md) | Release candidate `v0.8.0-rc.1` – обхват, release gate, демо и rollback (Спринт 8) |
| [docs/backlog.md](docs/backlog.md) | Продуктов backlog, Sprint 8 board и план за Спринт 9 |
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
| 8 | Интеграционно QA и release candidate | ✅ Завършен |
| 9 | История, справки, филтри и разширения | ⏳ Предстои |

---

## Екипна работа

- Основният клон е `main` и винаги трябва да се компилира и стартира.
- Работата се извършва в кратки feature клонове: например `feature/sprint-7-search-overdue`.
- Commit съобщенията следват [Conventional Commits](https://www.conventionalcommits.org/):
  `feat:`, `fix:`, `docs:`, `test:`, `refactor:`, `chore:`.
- Всяка промяна минава през pull request и поне едно ревю.
- Подробности и checklist: [CONTRIBUTING.md](CONTRIBUTING.md).

---

## Известни ограничения (Спринт 8)

- Няма екран с история на приключените заемания – планиран за Спринт 9.
- Няма изтриване на книги и читатели – изисква правила за активни заемания (BR-20).
- Няма справки/статистика, удължаване на срока, резервации или известия за просрочие.
- Статус „Заето“ не се задава ръчно; управлява се само от процеса по заемане.
- Търсенето, филтрирането и проверките за уникалност са в паметта, за да работят коректно
  с кирилица; за MVP обем това е достатъчно. При едновременни заявки с разнописни кирилски
  номера остава теоретичен race, документиран в `docs/08_release_candidate.md`.
- Няма автентикация и роли – те са в разширенията (EXT-01/EXT-02).
