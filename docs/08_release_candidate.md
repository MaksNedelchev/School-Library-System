# Спринт 8 – Release Candidate

**Версия:** `v0.8.0-rc.1`  
**Дата:** 18.12.2026  
**База:** `main` @ `fc2a8eb` (Спринт 7)  
**Клон:** `feature/sprint-8-integration-qa`  
**Статус:** ✅ Готов за преглед и демонстрация

---

## 1. Цел на release candidate

Release candidate-ът доказва, че модулите **„Книги“**, **„Читатели“** и **„Заеми“**
работят заедно, основният сценарий е надежден от начало до край и няма известни
отворени критични дефекти. Той не добавя нови потребителски функции спрямо Спринт 7 –
фокусът е интеграционно QA, поправка на открити дефекти и автоматизирани доказателства.

---

## 2. Съдържание на RC

### Поправки

- **DEF-08-01 (Критичен):** Уникалността на инвентарните и училищните номера вече
  открива дубликати с кирилица в различен регистър. Проверките в
  `BookRepository` и `ReaderRepository` сравняват в .NET с `StringComparison.OrdinalIgnoreCase`.
- **DEF-08-02 (Висок):** Всички операции на `LibraryService`, които записват в базата,
  хващат `PersistenceConflictException` и връщат разбираемо съобщение към потребителя
  вместо необработено изключение.

### Тестова инфраструктура

- Добавен е пакет `Microsoft.AspNetCore.Mvc.Testing` 10.0.16.
- `Program.cs` е с `public partial class Program` за HTTP тестове с `WebApplicationFactory`.
- Нови тестови файлове:
  - `tests/LibraryManagement.Tests/Application/LibraryServiceConflictTests.cs` – 7 компонентни теста;
  - `tests/LibraryManagement.Tests/Infrastructure/Sprint8IntegrationTests.cs` – 5 интеграционни/регресионни теста;
  - `tests/LibraryManagement.Tests/EndToEnd/Sprint8EndToEndTests.cs` – 2 HTTP end-to-end теста.
- Общо тестове: **137 → 151**.

### Документация

- `docs/08_test_plan.md` – план за тестване.
- `docs/08_test_execution_results.md` – резултати и ретрест.
- `docs/08_defect_register.md` – регистър на дефектите.
- `docs/08_release_candidate.md` – този документ.
- Актуализирани: `README.md`, `docs/README.md`, `docs/backlog.md`.

---

## 3. Release gate – доказателства

| Критерий | Доказателство | Статус |
|---|---|---|
| Основен сценарий работи от начало до край | `FullScenario_CreateBookCopyReaderBorrowAndReturn_WorksThroughPages` | ✅ |
| Модулите са интегрирани и с реални repository-та | `EndToEndScenario_BookCopyReaderLoanAndReturn_IntegratesAllModules` | ✅ |
| Няма отворени критични дефекти | `docs/08_defect_register.md` – 0 отворени | ✅ |
| Поправените дефекти са ретествани | 14/14 нови теста; 151/151 общо | ✅ |
| `dotnet build` без warnings | 0 warnings, 0 errors | ✅ |
| `dotnet test` Debug | 151/151 passed | ✅ |
| `dotnet test -c Release` | 151/151 passed | ✅ |
| Release publish | 233 файла, успешно | ✅ |
| Публикуваното приложение стартира | Smoke: 7 основни страници → HTTP 200 | ✅ |
| Документацията е готова | Всички Спринт 8 документи + README/backlog | ✅ |

Версията е маркирана с annotated git tag `v0.8.0-rc.1`.

---

## 4. Как да стартирате RC

```powershell
dotnet tool restore
dotnet restore
dotnet build -c Release
dotnet test -c Release
dotnet run --project src/LibraryManagement.Web -c Release
```

Приложението се отваря на адреса от конзолата (по подразбиране `http://localhost:5163`).
Базата `src/LibraryManagement.Web/library.db` се създава автоматично чрез миграциите.

### Ръчна демонстрация (5 минути)

1. `/Books/Create` – създайте книга (напр. „Под игото“, ISBN `9780306406157`).
2. В детайлите на книгата добавете копия `ИНВ-001` и `ИНВ-002`.
3. `/Readers/Create` – създайте активен читател (напр. училищен № `12345`).
4. `/Loans/Create` – изберете читателя и копие `ИНВ-001`, натиснете „Регистрирай заемане“.
5. `/Loans` – уверете се, че заемането е активно и в срок; натиснете „Върни“.
6. Проверете `/Books` – налични са 2 от 2 копия; `/Readers/Details/{id}` – няма активен заем.

---

## 5. Схема и съвместимост

- Няма нови EF Core миграции спрямо Спринт 7; схемата на базата е непроменена.
- Съществуващите данни в `library.db` остават съвместими.
- Новите зависимости са само в тестовия проект (`Microsoft.AspNetCore.Mvc.Testing`);
  runtime зависимостите на приложението не се променят.
- Публичният `partial class Program` е единствената промяна в `Program.cs` и не влияе
  на поведението на приложението.

---

## 6. Известни ограничения и остатъчни рискове

- Няма екран с история на приключените заемания, справки/статистика, автентикация и
  известия – планирани за следващи спринтове.
- Няма изтриване на книга/читател – изисква правила за активни заемания.
- При едновременни заявки с разнописни кирилски номера (напр. `инв-001` и `ИНВ-001`)
  остава теоретичен race в приложната проверка, тъй като уникалният индекс в SQLite е
  двоичен. За училищна библиотека рискът е нисък; бъдещо по-строго решение е нормализиран
  ключ в базата.
- E2E тестовете проверяват функционалността, не натоварването.

---

## 7. Rollback

- Няма промени в схемата или данните, така че връщане към `fc2a8eb` (Спринт 7) е
  безопасно чрез `git revert` на Sprint 8 commit-ите или checkout на предишния tag/commit.
- При проблем в RC се препоръчва поправка в нов commit върху клона и повторно
  изпълнение на `dotnet test -c Release` преди нова версия `v0.8.0-rc.2`.
