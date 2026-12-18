# Спринт 8 – План за тестване и интеграционно QA

**Проект:** Система за управление на училищна библиотека  
**Спринт:** 8  
**Дата:** 18.12.2026  
**Версия на плана:** 1.0

**Sprint Goal:** Да се докаже, че модулите „Книги“, „Читатели“ и „Заеми“ работят заедно,
основните сценарии са надеждни и откритите критични дефекти са поправени и ретествани,
за да се достави release candidate.

**Обхват на доставката:** release candidate, този тестов план, резултати от изпълнението,
регистър на дефектите и release бележки.

---

## 1. Обхват на тестването

### 1.1. В обхвата

- Интеграция между модулите:
  - **Книги** – книга, физически копия, наличност, търсене;
  - **Читатели** – регистрация, активност, лимит и просрочия;
  - **Заеми** – заемане на свободно копие, активно заемане, връщане.
- Компонентно поведение на `LibraryService` и обработка на грешки при запис.
- Интеграция с реален EF Core `DbContext`, repository-та, `UnitOfWork` и SQLite.
- Регресия на всички функционалности от Спринт 1–7.
- End-to-end сценарии през HTTP и Razor Pages (реални форми, redirect-и, antiforgery token).
- Release verification: `dotnet build`, `dotnet test` в Debug и Release, `dotnet publish`
  и стартиране на публикуваното приложение.

### 1.2. Извън обхвата

- Нови функционалности (история на заеманията, справки, статистика, автентикация,
  известия, резервации) – отложени за следващи спринтове.
- Натоварващо/производително тестване – за MVP обем (100+ книги) се прави само
  функционална проверка.
- Тест за сигурност (проникване), външни интеграции и мобилни устройства.

---

## 2. Тестова стратегия и нива

| Ниво | Какво проверява | Инструменти и fixtures | Основни файлове |
|---|---|---|---|
| **Компонентни** | Бизнес логиката на `LibraryService`, валидаторите, правилата на домейна, обработката на `PersistenceConflictException` | xUnit, `FakeLibraryStore` (in-memory fake repository-та) | `tests/LibraryManagement.Tests/Domain/*`, `tests/LibraryManagement.Tests/Application/*`, вкл. `LibraryServiceConflictTests.cs` |
| **Интеграционни** | Реални repository-та + `UnitOfWork` + EF Core + SQLite; връзката между книги, копия, читатели и заемания | xUnit, SQLite `:memory:` с `EnsureCreated()`, нов `DbContext` за верификация | `tests/LibraryManagement.Tests/Infrastructure/LibraryServiceIntegrationTests.cs`, `Sprint8IntegrationTests.cs` |
| **End-to-end (HTTP)** | Реалното Razor Pages приложение: GET на страници, POST на форми с antiforgery token, redirect-и, съобщения и състояние след всяка стъпка | xUnit, `WebApplicationFactory<Program>`, изолиран временен SQLite файл за фабриката | `tests/LibraryManagement.Tests/EndToEnd/Sprint8EndToEndTests.cs` |
| **Регресионни** | Старото поведение от предишните спринтове + дефектите, открити в Спринт 8 | Всички xUnit тестове се изпълняват при всяка промяна | Целият `tests/LibraryManagement.Tests` |

### 2.1. Тестови данни и изолация

- Компонентните тестове не използват база – бързи и детерминирани.
- Интеграционните тестове използват отделна in-memory SQLite връзка за всеки тест.
- HTTP тестовете използват отделен временен `.db` файл за `Sprint8WebApplicationFactory`;
  файлът се изтрива при `Dispose`.
- Използват се валидни примерни стойности: ISBN `9780306406157`, училищен номер `12345`,
  инвентарни номера `ИНВ-001`, `ИНВ-002`.
- За тестове на уникалност се използват кирилски стойности в различен регистър
  (напр. `инв-001` / `ИНВ-001`, `аб12` / `АБ12`).

---

## 3. Тестова среда

| Елемент | Стойност |
|---|---|
| ОС | Windows (`win32`) |
| .NET SDK | 10.0.401 (`global.json` – 10.0.100, latestFeature) |
| Тестов framework | xUnit 2.9.3, `Microsoft.NET.Test.Sdk` 17.14.1 |
| HTTP тестове | `Microsoft.AspNetCore.Mvc.Testing` 10.0.16 |
| База данни | SQLite (EF Core 10.0.15 / `Microsoft.EntityFrameworkCore.Sqlite`) |
| Команди | `dotnet build`, `dotnet test`, `dotnet test -c Release`, `dotnet publish src/LibraryManagement.Web -c Release` |

За HTTP тестовете `Program.cs` е с `public partial class Program`, за да може
`WebApplicationFactory<Program>` да стартира реалното приложение в паметта.

---

## 4. Критерии за вход и изход

### 4.1. Критерии за вход

- [x] `main` е зелен: `dotnet build` без warnings/errors и `dotnet test` – **137/137**.
- [x] Избрана е feature клонка `feature/sprint-8-integration-qa`.
- [x] Прегледани са архитектурата, repository-тата, валидаторите и съществуващите тестове.

### 4.2. Критерии за изход (release gate)

- [x] Основният сценарий „книга → копие → читател → заемане → връщане“ минава от начало до край.
- [x] Всички автоматични тестове са зелени – **151/151** в Debug и Release.
- [x] `dotnet build` – **0 warnings, 0 errors**.
- [x] Няма отворени критични дефекти; откритите критични/високи дефекти са поправени и ретествани.
- [x] Резултатите от тестовете и регистърът на дефектите са документирани.
- [x] Release candidate се публикува и стартира успешно; ключовите страници връщат HTTP 200.
- [x] README, backlog и документацията са актуализирани.

---

## 5. Тестови сценарии и проследимост

| ID | Ниво | Сценарий | Очакван резултат | Тестове |
|---|---|---|---|---|
| TC-08-01 | Компонентен | Създаване/редакция на книга при конфликт при запис | Връща `OperationResult` с грешка към `Isbn`, без необработено изключение | `CreateBook_WhenSaveConflicts_ReturnsFriendlyIsbnError`, `UpdateBook_WhenSaveConflicts_ReturnsFriendlyIsbnError` |
| TC-08-02 | Компонентен | Добавяне/редакция на копие при конфликт при запис | Връща грешка към `InventoryNumber`, без изключение | `AddCopy_WhenSaveConflicts_ReturnsFriendlyInventoryNumberError`, `UpdateCopy_WhenSaveConflicts_ReturnsFriendlyInventoryNumberError` |
| TC-08-03 | Компонентен | Създаване/редакция на читател при конфликт при запис | Връща грешка към `SchoolNumber`, без изключение | `CreateReader_WhenSaveConflicts_ReturnsFriendlySchoolNumberError`, `UpdateReader_WhenSaveConflicts_ReturnsFriendlySchoolNumberError` |
| TC-08-04 | Компонентен | Връщане при конфликт при запис | Връща разбираема грешка, без изключение | `Return_WhenSaveConflicts_ReturnsFriendlyError` |
| TC-08-05 | Интеграционен | Пълен сценарий през услугата с реални repository-та и SQLite | След заемане наличността, таблото и активните заемания са в синхрон; след връщане всичко е освободено | `EndToEndScenario_BookCopyReaderLoanAndReturn_IntegratesAllModules` |
| TC-08-06 | Регресионен (интеграционен) | Дубликат на инвентарен номер с кирилица в различен регистър при добавяне/редакция | Вторият запис се отказва; в базата остава едно копие | `Regression_AddCopy_DuplicateInventoryIgnoringCase_WhenExistingStoredLowercaseCyrillic_IsRejected`, `Regression_UpdateCopy_...` |
| TC-08-07 | Регресионен (интеграционен) | Дубликат на училищен номер с кирилица в различен регистър при създаване/редакция | Вторият запис се отказва; в базата остава един читател | `Regression_CreateReader_DuplicateSchoolNumberIgnoringCase_WhenExistingStoredLowercaseCyrillic_IsRejected`, `Regression_UpdateReader_...` |
| TC-08-08 | End-to-end | Книга → две копия → читател → заемане → връщане през реалните страници | Всички POST-ове пренасочват коректно; `/Loans` показва заемането; след „Върни“ копието е налично и заемането изчезва | `FullScenario_CreateBookCopyReaderBorrowAndReturn_WorksThroughPages` |
| TC-08-09 | End-to-end | Опит за добавяне на дублиращ инвентарен номер през `/Books/Details/{id}` | Страницата връща 200 с грешка „вече се използва“; не се създава второ копие | `DuplicateInventoryNumber_ThroughPage_ShowsValidationErrorAndKeepsSingleCopy` |
| TC-08-10 | Регресионен | Всички тестове от Спринт 1–7 (домейн, валидация, услуга, SQLite устойчивост) | Без регресии | Всички останали 137 теста |
| TC-08-11 | Release | Build, test в Debug/Release, publish и стартиране на RC | 0 warnings/errors, 151/151, HTTP 200 на ключовите страници | Команди в раздел 3 и `docs/08_test_execution_results.md` |

### 5.1. Проследимост към Sprint Goal

| Критерий за успех | Покритие |
|---|---|
| Модулите „Книги“, „Читатели“ и „Заеми“ работят заедно | TC-08-05, TC-08-08 |
| Основните сценарии са надеждни | TC-08-01–TC-08-10 |
| Регистър на дефектите и поправка на критични дефекти | `docs/08_defect_register.md`, DEF-08-01 и DEF-08-02 |
| Release candidate с доказателства | `docs/08_release_candidate.md`, `docs/08_test_execution_results.md` |

---

## 6. Рискове и мерки

| Риск | Влияние | Мярка |
|---|---|---|
| SQLite не обработва кирилица с `upper()`/`NOCASE` | Пропуснати дубликати на инвентарни/училищни номера | Сравнение в .NET с `StringComparison.OrdinalIgnoreCase` + регресионни тестове |
| Конкурентен запис между проверката и `SaveChanges` | Необработено изключение / грешна страница | Всички операции хващат `PersistenceConflictException` и връщат разбираема грешка |
| Споделена тестова база замърсява HTTP тестовете | Нестабилни/зависими от реда тестове | Отделен временен SQLite файл за фабриката и изолирани in-memory бази |
| Изтриване на данни при тестове | Загуба на локална база | Никога не се пипа `library.db`; използват се временни файлове в `%TEMP%` |
| Остава теоретичен race при едновременни разнописни записи | Много нисък при училищна употреба | Документирано в RC бележките; бъдещо hardened решение с нормализиран ключ в БД |
