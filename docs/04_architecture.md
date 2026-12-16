# Спринт 4 – Архитектура и организация на проекта

**Проект:** Система за управление на училищна библиотека  
**Технологии:** C#, ASP.NET Core Razor Pages, EF Core 10, SQLite, xUnit  
**Sprint Goal:** Да се създаде техническият скелет на приложението и да се установи начин за екипна работа.

---

## 1. Цел на документа

Документът описва:

- основните компоненти и техните отговорности;
- връзките между `Book`, `BookCopy`, `Reader`, `Loan`, `LibraryService`, хранилището и UI;
- правилата за зависимости между слоевете;
- схемата на базата данни и начина на нейното създаване;
- архитектурните решения и техните компромиси;
- как всеки член на екипа може да обясни своята част.

---

## 2. Архитектурен стил

Използвана е **слоева (layered) архитектура** с правила, близки до Clean Architecture:

1. **Domain** – моделът и бизнес правилата са в центъра и не зависят от нищо.
2. **Application** – оркестрира операциите и дефинира интерфейсите към външния свят.
3. **Infrastructure** – реализира достъпа до данни (EF Core + SQLite).
4. **Web** – Razor Pages, които само викат Application услугите.
5. **Tests** – проверяват домейна независимо от базата и UI.

### Правило за зависимости

```mermaid
flowchart TD
    WEB["Web<br/>Razor Pages + PageModels"]
    APP["Application<br/>LibraryService · DTO · интерфейси"]
    DOM["Domain<br/>Book · BookCopy · Reader · Loan · LoanPolicy"]
    INF["Infrastructure<br/>LibraryDbContext · repositories · миграции"]
    DB[("SQLite<br/>library.db")]

    WEB --> APP
    WEB -.->|"composition root"| INF
    INF -->|"реализира интерфейсите"| APP
    APP --> DOM
    INF --> DB
```

**Ключово правило:** зависимостите сочат навътре. Domain не знае за EF Core, Application не знае за
Razor Pages, а UI не знае за `LibraryDbContext`. Това позволява домейнът да се тества без база
и базата да се смени, без да се пипа бизнес логиката.

---

## 3. Компоненти и отговорности

| Компонент | Проект / папка | Отговорност | Какво не прави |
|---|---|---|---|
| **Domain entities** | `Domain/Entities` | Представят данните и инвариантите: копие, читател, заемане, книга. | Не знаят за база, HTTP или UI. |
| **LoanPolicy** | `Domain/Policies` | Пази константите за срок (14 дни) и лимит (3 активни заемания). | Не изчислява наличност и не пише в база. |
| **ILibraryService** | `Application/Abstractions` | Дефинира операциите, които UI може да извика. | Не съдържа реализация. |
| **LibraryService** | `Application/Services` | Координира repository-тата, прилага правила и връща DTO. | Не работи директно с `DbContext` или SQL. |
| **Repository интерфейси** | `Application/Abstractions/Persistence` | Абстрахират четенето/записването на данни. | Не съдържат EF Core типове. |
| **DTO модели** | `Application/Models` | Пренасят само нужните данни към UI (`BookListItem`, `LoanListItem` и др.). | Не съдържат поведение на домейна. |
| **LibraryDbContext** | `Infrastructure/Persistence` | EF Core контекст; mapping към таблиците. | Не съдържа бизнес правила. |
| **Repository реализации** | `Infrastructure/Persistence/Repositories` | Изпълняват LINQ заявки и връщат домейн обекти. | Не решават бизнес правила. |
| **Миграции** | `Infrastructure/Persistence/Migrations` | Версионират схемата на базата. | Не се редактират ръчно след прилагане. |
| **Razor Pages / PageModels** | `Web/Pages` | Показват данни, четат query параметри, обработват потребителски вход. | Не викат `DbContext` и не съдържат бизнес логика. |
| **Program.cs** | `Web` | Composition root: регистрира зависимости и прилага миграции. | Не съдържа логика за книги/заемания. |
| **xUnit тестове** | `tests/LibraryManagement.Tests` | Проверяват правилата за срокове, просрочия и невалидни операции. | Не тестват UI. |

---

## 4. Класова структура

```mermaid
classDiagram
    direction LR

    class Book {
        +int Id
        +string Title
        +string Author
        +string? Category
        +string? Isbn
        +int? PublishedYear
        +string? Description
        +DateTime CreatedAtUtc
        +ICollection~BookCopy~ Copies
        +int TotalCopies
        +int AvailableCopies
    }

    class BookCopy {
        +int Id
        +int BookId
        +string InventoryNumber
        +BookCopyStatus Status
        +DateTime AddedAtUtc
        +ICollection~Loan~ Loans
        +bool IsAvailable
        +MarkAsLoaned()
        +MarkAsReturned()
    }

    class Reader {
        +int Id
        +string SchoolNumber
        +string FirstName
        +string LastName
        +string? ClassName
        +ReaderType Type
        +string? Email
        +bool IsActive
        +DateTime RegisteredAtUtc
        +ICollection~Loan~ Loans
        +string FullName
        +int ActiveLoanCount
        +CanBorrowMore() bool
    }

    class Loan {
        +int Id
        +int BookCopyId
        +int ReaderId
        +DateTime LoanDateUtc
        +DateTime DueDateUtc
        +DateTime? ReturnedAtUtc
        +LoanStatus Status
        +bool IsActive
        +IsOverdue(DateTime) bool
        +DaysOverdue(DateTime) int
        +MarkReturned(DateTime)
    }

    class LoanPolicy {
        +int LoanPeriodDays
        +int MaxActiveLoansPerReader
        +CalculateDueDate(DateTime) DateTime
    }

    Book "1" --> "1..*" BookCopy : има копия
    Reader "1" --> "0..*" Loan : заема
    BookCopy "1" --> "0..*" Loan : история
    LoanPolicy ..> Loan : задава срока
    LoanPolicy ..> Reader : ограничава броя
```

### Връзки и кардиналност

| Връзка | Кардиналност | Обяснение |
|---|---|---|
| `Book` → `BookCopy` | 1 : 1..* | Едно заглавие има поне едно физическо копие. Всяко копие има уникален инвентарен номер. |
| `Reader` → `Loan` | 1 : 0..* | Читателят има история от заемания; активните са максимум 3. |
| `BookCopy` → `Loan` | 1 : 0..* | Всяко копие пази собствена история – така се знае точно кое копие е било заето. |
| `Loan` → `BookCopy` | * : 1 | Заемането е за конкретно копие, не само за заглавие. |
| `Loan` → `Reader` | * : 1 | Заемането е свързано с точно един читател. |
| `Book` → `Loan` | индиректна | Чрез `BookCopy`; няма директен FK, за да няма дублиране на данни. |

**Защо `BookCopy`, а не само `Book.CopiesCount`?**  
Ако наличността е само число, системата не знае кое копие е заето и не може да пази история.
С отделен `BookCopy` всяко заемане сочи към конкретна физическа бройка, което прави проследяването
и връщането еднозначни.

---

## 5. Статична структура на Application слоя

```mermaid
classDiagram
    direction TB

    class ILibraryService {
        <<interface>>
        +GetDashboardStatsAsync()
        +SearchBooksAsync(string?)
        +GetReadersAsync()
        +GetActiveLoansAsync()
    }

    class LibraryService {
        -IBookRepository _books
        -IReaderRepository _readers
        -ILoanRepository _loans
    }

    class IBookRepository {
        <<interface>>
        +GetCatalogAsync()
        +CountTitlesAsync()
        +CountCopiesAsync()
        +CountAvailableCopiesAsync()
    }

    class IReaderRepository {
        <<interface>>
        +GetAllWithActiveLoansAsync()
        +CountAsync()
    }

    class ILoanRepository {
        <<interface>>
        +GetActiveAsync()
        +CountActiveAsync()
        +CountOverdueAsync(DateTime)
    }

    class BookRepository
    class ReaderRepository
    class LoanRepository
    class LibraryDbContext

    LibraryService ..|> ILibraryService
    LibraryService --> IBookRepository
    LibraryService --> IReaderRepository
    LibraryService --> ILoanRepository

    BookRepository ..|> IBookRepository
    ReaderRepository ..|> IReaderRepository
    LoanRepository ..|> ILoanRepository

    BookRepository --> LibraryDbContext
    ReaderRepository --> LibraryDbContext
    LoanRepository --> LibraryDbContext
```

Интерфейсите живеят в **Application**, а реализациите – в **Infrastructure**. Така `LibraryService`
може да се тества с fake repository-та, без SQLite.

---

## 6. Потоци на работа

### 6.1. Четене на каталога (реализирано в Спринт 4)

```mermaid
sequenceDiagram
    actor L as Библиотекар
    participant P as Razor Page<br/>Books/Index
    participant S as LibraryService
    participant R as IBookRepository
    participant D as LibraryDbContext
    participant DB as SQLite

    L->>P: GET /Books?search=...&onlyAvailable=...
    P->>S: SearchBooksAsync(term, onlyAvailable)
    S->>R: GetCatalogAsync()
    R->>D: Books.Include(Copies)
    D->>DB: SELECT ...
    DB-->>D: редове
    D-->>R: Book entities
    R-->>S: IReadOnlyList<Book>
    S->>S: всяка дума в заглавие/автор/категория; филтър по наличност
    S-->>P: IReadOnlyList<BookListItem>
    P-->>L: HTML таблица с наличност
```

### 6.2. Заемане и връщане (реализирано в Спринт 6)

1. PageModel извиква `ILibraryService.BorrowAsync(readerId, bookCopyId)`.
2. `LibraryService` зарежда читателя с активните му заемания и избраното копие.
3. Проверява: читателят е активен, няма просрочени заемания (BR-23), има по-малко от 3 активни заемания, копието е налично.
4. `Loan.Create` изчислява `DueDateUtc` чрез `LoanPolicy.CalculateDueDate`.
5. `BookCopy.MarkAsLoaned()` маркира копието като заето; заемането се записва през repository и `IUnitOfWork`.
6. При връщане: `Loan.MarkReturned(now)` + `BookCopy.MarkAsReturned()` в една операция.
7. Филтриран уникален индекс върху `Loans.BookCopyId` (само за активни заемания) пази от двойно заемане и на ниво база.
   При `DbUpdateException` `UnitOfWork` хвърля `PersistenceConflictException`, а услугата връща разбираема грешка.

Това е причината правилата да са в домейна – услугата само координира, а инвариантите се пазят
от самите обекти.

### 6.3. Търсене, просрочия и съхранение (реализирано в Спринт 7)

- **Търсене:** `SearchBooksAsync(search, onlyAvailable)` разделя заявката на думи и изисква
  всяка дума да се среща в заглавие, автор или категория (`OrdinalIgnoreCase`). При
  `onlyAvailable = true` остават само книги с `AvailableCopies > 0`.
- **Заемания:** `GetActiveLoansAsync(search, onlyOverdue)` филтрира по книга, инвентарен номер,
  име или училищен номер на читател и по просрочие спрямо `DateTime.UtcNow`.
- **Просрочие:** `Loan.IsOverdue(now)` е `now.Date > DueDateUtc.Date` (в деня на срока още не е
  просрочено); `Reader.HasOverdueLoans(now)` проверява активните заемания и се използва в
  `BorrowAsync` за блокиране на ново заемане (BR-23).
- **Съхранение:** SQLite файл `library.db`; относителният connection string се закача към
  `ContentRootPath` в `AddLibraryInfrastructure`, за да е стабилно местоположението на базата.
  Миграциите се прилагат при стартиране.
- **Грешки:** `PersistenceConflictException` (Application) се хвърля от `UnitOfWork` при
  `DbUpdateException`; `/Error` остава общата страница за неочаквани изключения.

---

## 7. Къде живеят бизнес правилата

| Правило | Реализация | Статус |
|---|---|---|
| BR-01 – заемане само при налично копие | `BookCopy.IsAvailable`, `MarkAsLoaned()` | ✅ готово в домейна |
| BR-02 – записват се читател, копие, дата, срок | `Loan` полета | ✅ готово |
| BR-03 – максимум 3 активни заемания | `LoanPolicy.MaxActiveLoansPerReader`, `Reader.CanBorrowMore()` | ✅ готово |
| BR-04 – срок 14 дни | `LoanPolicy.CalculateDueDate()` | ✅ готово |
| BR-05 / BR-11 – наличността намалява/увеличава | `BookCopy.MarkAsLoaned()` / `MarkAsReturned()` | ✅ готово |
| BR-06 – не може заемане без налични копия | `BookCopy.Status` | ✅ готово |
| BR-07 – заемане на несъществуващ читател | FK `Loan.ReaderId` | ✅ схема |
| BR-08 – връщане само на активно заемане | `Loan.MarkReturned()` | ✅ готово |
| BR-09 / BR-10 – дата на връщане и статус | `Loan.ReturnedAtUtc`, `Status` | ✅ готово |
| BR-12 – забрана за повторно приключване | `Loan.MarkReturned()` хвърля изключение | ✅ готово |
| BR-13 – просрочие след срока | `Loan.IsOverdue()`, `DaysOverdue()` | ✅ готово |
| BR-14 – връщане на/преди срока не е просрочие | `IsOverdue` използва `>` | ✅ готово |
| BR-15 – визуално обозначаване | `Loans/Index`, `Readers/Index`, `Readers/Details` | ✅ готово |
| BR-16 – върнатото не е активно просрочие | `Status = Returned` | ✅ готово |
| BR-18 – задължителни заглавие и автор | EF конфигурация + `BookInputValidator` | ✅ готово |
| BR-19 – неотрицателен брой копия | Моделът брои реални `BookCopy` записи | ✅ по дизайн |
| BR-20 – забрана за изтриване при активни заемания | `DeleteBehavior.Restrict` + бъдеща услуга | ✅ защита / ⏳ UI |
| BR-21 – нов брой копия ≥ заети | бъдеща `LibraryService` проверка | ⏳ Спринт 5 |
| BR-22 – уникален училищен номер | unique index върху `Readers.SchoolNumber` | ✅ готово |
| BR-23 – забрана за заемане при просрочие (Спринт 7) | `Reader.HasOverdueLoans(now)` в `BorrowAsync` | ✅ готово |

---

## 8. База данни

### 8.1. Схема

```mermaid
erDiagram
    BOOKS ||--o{ BOOK_COPIES : "има"
    READERS ||--o{ LOANS : "заема"
    BOOK_COPIES ||--o{ LOANS : "участва в"

    BOOKS {
        int Id PK
        string Title
        string Author
        string Category
        string Isbn
        int PublishedYear
        string Description
        datetime CreatedAtUtc
    }

    BOOK_COPIES {
        int Id PK
        int BookId FK
        string InventoryNumber UK
        string Status
        datetime AddedAtUtc
    }

    READERS {
        int Id PK
        string SchoolNumber UK
        string FirstName
        string LastName
        string ClassName
        string Type
        string Email
        bool IsActive
        datetime RegisteredAtUtc
    }

    LOANS {
        int Id PK
        int BookCopyId FK
        int ReaderId FK
        datetime LoanDateUtc
        datetime DueDateUtc
        datetime ReturnedAtUtc
        string Status
    }
```

### 8.2. Ограничения и индекси

| Таблица | Ключове / индекси | Защо |
|---|---|---|
| `Books` | PK `Id`; index `Title`; index `Author` | Бързо търсене и сортиране. |
| `BookCopies` | PK `Id`; FK `BookId`; **unique** `InventoryNumber`; index `Status` | Едно копие = един инвентарен номер; бърза проверка за наличност. |
| `Readers` | PK `Id`; **unique** `SchoolNumber`; index `LastName` | Уникален идентификатор (BR-22); подредба по име. |
| `Loans` | PK `Id`; FK `BookCopyId`; FK `ReaderId`; index `(Status, DueDateUtc)` | Бързо намиране на активни и просрочени заемания. |

### 8.3. Поведение при изтриване

| Връзка | OnDelete | Причина |
|---|---|---|
| `Book` → `BookCopy` | `Cascade` | Копията нямат смисъл без заглавието. |
| `Loan` → `BookCopy` | `Restrict` | Историята не трябва да се губи. |
| `Loan` → `Reader` | `Restrict` | Историята не трябва да се губи. |

`Restrict` означава, че изтриване на книга/читател със заемания ще бъде отказано от базата. Това е
допълнителна защита към бъдещата проверка в `LibraryService` (BR-20).

### 8.4. Миграции

- Начална миграция: `Persistence/Migrations/*_InitialCreate.cs`.
- При стартиране `Program.cs` извиква `db.Database.Migrate()` – удобно за учебен проект.
- В production това се прави в CI/CD, а не при всяко стартиране.

---

## 9. Потребителски интерфейс

| Страница | Route | Отговорност | Данни |
|---|---|---|---|
| Начално табло | `/` | Обобщени показатели и бързи действия. | `DashboardStats` |
| Каталог | `/Books` | Списък, търсене по заглавие/автор/категория, наличност и филтър „само налични“. | `BookListItem` |
| Читатели | `/Readers` | Списък на ученици и учители с активни заемания и просрочия. | `ReaderListItem` |
| Заемания | `/Loans` | Активни заемания, срокове, просрочия, търсене и филтър „само просрочени“. | `LoanListItem` |
| За проекта | `/About` | Кратко обяснение на архитектурата за демонстрация. | – |
| Грешка | `/Error` | Приятелско съобщение при изключение. | – |

Всички PageModels зависят само от `ILibraryService`. Нито един Razor Page не реферира
`LibraryDbContext` или EF Core.

---

## 10. Composition root и Dependency Injection

`src/LibraryManagement.Web/Program.cs`:

```csharp
builder.Services.AddRazorPages();
builder.Services.AddLibraryInfrastructure(
    builder.Configuration,
    builder.Environment.ContentRootPath);
builder.Services.AddScoped<ILibraryService, LibraryService>();
```

`AddLibraryInfrastructure` регистрира:

- `LibraryDbContext` с SQLite connection string (относителният път се закача към `ContentRootPath`);
- `IBookRepository` → `BookRepository`;
- `IReaderRepository` → `ReaderRepository`;
- `ILoanRepository` → `LoanRepository`;
- `IUnitOfWork` → `UnitOfWork`.

Животът на всички scoped услуги е обвързан с HTTP заявката. Това е стандартният модел за EF Core.

---

## 11. Папкова структура

```text
src/
├── LibraryManagement.Domain/
│   ├── Entities/          Book.cs, BookCopy.cs, Reader.cs, Loan.cs
│   ├── Enums/             BookCopyStatus.cs, LoanStatus.cs, ReaderType.cs
│   └── Policies/          LoanPolicy.cs
├── LibraryManagement.Application/
│   ├── Abstractions/      ILibraryService.cs
│   │   └── Persistence/   IBookRepository.cs, IReaderRepository.cs, ILoanRepository.cs
│   ├── Models/            DashboardStats.cs, BookListItem.cs, ReaderListItem.cs, LoanListItem.cs
│   └── Services/          LibraryService.cs
├── LibraryManagement.Infrastructure/
│   ├── Persistence/
│   │   ├── Configurations/ BookConfiguration.cs, BookCopyConfiguration.cs, ...
│   │   ├── Migrations/
│   │   ├── Repositories/   BookRepository.cs, ReaderRepository.cs, LoanRepository.cs
│   │   └── LibraryDbContext.cs
│   └── DependencyInjection.cs
└── LibraryManagement.Web/
    ├── Pages/
    │   ├── Books/Index.cshtml(.cs)
    │   ├── Readers/Index.cshtml(.cs)
    │   ├── Loans/Index.cshtml(.cs)
    │   ├── Shared/_Layout.cshtml
    │   ├── About.cshtml(.cs)
    │   ├── Error.cshtml(.cs)
    │   └── Index.cshtml(.cs)
    ├── wwwroot/css/site.css
    ├── appsettings.json
    └── Program.cs
```

---

## 12. Архитектурни решения (ADR)

### ADR-01 – Razor Pages вместо MVC или Blazor

**Решение:** използваме ASP.NET Core Razor Pages.  
**Причина:** page-oriented моделът е най-прост за CRUD екрани, намалява boilerplate и отговаря на
изискването за C# Razor Pages.  
**Последица:** по-малко контролери; логиката е в PageModels и `LibraryService`.

### ADR-02 – Отделни проекти за слоевете

**Решение:** Domain, Application, Infrastructure, Web, Tests.  
**Причина:** компилаторът налага правилата за зависимости; домейнът се тества самостоятелно.  
**Последица:** повече проекти и файлове, но ясни граници и по-лесна поддръжка (NFR-08).

### ADR-03 – EF Core + SQLite

**Решение:** SQLite файл `library.db`, достъпен през EF Core.  
**Причина:** нулева конфигурация, лесен демо старт, данните се запазват между рестарти (NFR-05).  
**Последица:** смяна към SQL Server е възможна чрез смяна на provider и connection string.

### ADR-04 – `BookCopy` като отделна същност

**Решение:** всяка физическа бройка е отделен запис с инвентарен номер.  
**Причина:** точна наличност и история на конкретното копие; поддържа BR-01, BR-05, BR-11.  
**Последица:** повече записи, но еднозначно проследяване.

### ADR-05 – Repository интерфейси в Application

**Решение:** `IBookRepository` и др. са в Application, реализациите – в Infrastructure.  
**Причина:** бизнес логиката не зависи от EF Core; лесни fake обекти в тестове.  
**Последица:** за прости заявки има допълнителен слой, който се изплаща при тестове и смяна на база.

### ADR-06 – Дати в UTC

**Решение:** всички дати се пазят като `DateTime` в UTC; сравненията са по `.Date`.  
**Причина:** еднакво изчисляване на просрочия независимо от часовата зона.  
**Последица:** при показване се форматира само датата; при нужда от локално време се конвертира в UI.

### ADR-07 – Само четене в Спринт 4

**Решение:** страниците само показват данни; няма форми за запис.  
**Причина:** целта на спринта е архитектурен скелет, а не функционалност.  
**Последица:** CRUD, заемане и връщане са ясно отделени в Спринт 5.

### ADR-08 – Търсене в паметта за кирилица

**Решение:** `LibraryService` зарежда каталога и филтрира с `StringComparison.OrdinalIgnoreCase`
по всяка дума от заявката (в заглавие, автор и категория).  
**Причина:** SQLite `LIKE`/`lower()` не обработва коректно кирилица по подразбиране.  
**Последица:** при 100+ книги е незабележимо; при голям обем ще се добавят нормализирани колони
(`TitleSearch`) или full-text index.

### ADR-09 – Автоматични миграции при стартиране

**Решение:** `Database.Migrate()` в `Program.cs`.  
**Причина:** всеки от екипа стартира с актуална схема без ръчни команди.  
**Последица:** в production миграциите се местят в контролиран deployment процес.

### ADR-10 – Относителният път на SQLite се закача към `ContentRootPath`

**Решение:** `AddLibraryInfrastructure` получава `ContentRootPath` и преобразува относителния
`Data Source` в абсолютен път към папката на уеб проекта.  
**Причина:** `library.db` да е на едно и също място независимо от работната директория на процеса.  
**Последица:** абсолютни пътища и `:memory:` не се променят; тестовите бази могат да задават свой път.

### ADR-11 – `PersistenceConflictException` в Application слоя

**Решение:** `UnitOfWork` хваща `DbUpdateException` и хвърля `PersistenceConflictException`
(дефинирано в Application), което `BorrowAsync` превръща в `ValidationError`.  
**Причина:** Application и Web да не зависят от EF Core, а потребителят да получава разбираемо
съобщение при конфликт на уникален индекс.  
**Последица:** при други инфраструктурни грешки `/Error` остава последна защита.

---

## 13. Ограничения и план за Спринт 5

| Ограничение | План |
|---|---|
| Няма CRUD форми за книги | `Create/Edit/Delete` Razor Pages + валидация |
| Няма CRUD за читатели | Форми и проверка за уникален училищен номер |
| Няма заемане/връщане | `BorrowAsync` / `ReturnAsync` в `LibraryService` + транзакции |
| Няма проверки за лимит и наличност в услугата | Използване на `Reader.CanBorrowMore()` и `BookCopy.IsAvailable` |
| Няма тестове на услугата | Fake repository-та и тестове за всички BR сценарии |
| Няма автентикация | Остава за разширенията EXT-01/EXT-02 |

---

## 14. Как екипът обяснява компонентите

| Въпрос | Кратък отговор |
|---|---|
| Защо Domain е отделен? | Защото правилата трябва да са независими от база и UI и да се тестват самостоятелно. |
| Какво прави `LibraryService`? | Координира repository-тата, прилага бизнес правилата и връща DTO към UI. |
| Защо има интерфейси за repository? | За да не зависи Application от EF Core и да може да се тества с fake обекти. |
| Кой знае за базата? | Само Infrastructure – `LibraryDbContext` и repository реализациите. |
| Защо `BookCopy`? | За да знаем кое точно копие е заето и да пазим история. |
| Къде е правилото за 14 дни? | В `LoanPolicy`, използвано от `LibraryService` и домейна. |
| Как се изчислява просрочие? | `Loan.IsOverdue(now)` сравнява датата с `DueDateUtc`; равенството не е просрочие. |
| Как се блокира заемане при просрочие? | `Reader.HasOverdueLoans(now)` се проверява в `BorrowAsync` и връща грешка до полето „Читател“. |
| Как UI получава данни? | PageModel → `ILibraryService` → repository → `DbContext` → SQLite. |
| Какво става при рестарт? | SQLite файлът пази данните; миграцията се прилага автоматично. |
| Как се добавя нова функционалност? | Нов метод в Application, реализация в Infrastructure, PageModel и Razor Page. |

### Демонстрация за 3 минути

1. Отворете `/` – покажете таблото и обяснете, че данните идват през `ILibraryService`.
2. Отворете `/Books` – демонстрирайте търсене и обяснете пътя на заявката.
3. Отворете `/About` – покажете слоевете и връзките.
4. Отворете `docs/04_architecture.md` – покажете Mermaid диаграмите.
5. Изпълнете `dotnet test` – 137 теста за домейна, Application и SQLite интеграция.
6. Покажете `git log --oneline` – смислени commit-и и история.

---

## 15. Проверка на критериите за Спринт 4

- [x] Проектът се отваря и стартира без грешка – `dotnet build` и `dotnet run` минават.
- [x] Основните компоненти и отговорности са описани – раздели 3 и 4.
- [x] Връзките между `Book`, `BookCopy`, `Reader`, `Loan`, `LibraryService`, хранилище и UI са моделирани – раздели 4–6.
- [x] Създадена е папкова структура – раздел 11.
- [x] Има Git хранилище, `.gitignore` и `README.md`.
- [x] Има backlog – `docs/backlog.md`.
- [x] Направен е първи смислен commit – виж `git log`.
- [x] Екипът може да обясни всеки компонент – раздел 14.
