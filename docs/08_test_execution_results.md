# Спринт 8 – Резултати от изпълнението на тестовете

**Дата на изпълнение:** 18.12.2026  
**Среда:** Windows, .NET SDK 10.0.401, SQLite, xUnit 2.9.3  
**Клон:** `feature/sprint-8-integration-qa`

---

## 1. Обобщение

| Проверка | Резултат |
|---|---|
| Базово ниво преди промени (`main`) | `dotnet test` – **137/137** passed |
| Първо изпълнение на новите тестове (преди поправките) | **10 failed, 1 passed** от 11 стартирани нови теста |
| Целенасочен ретрест след поправките | **14/14** passed (всички нови тестове) |
| Пълен тестов пакет в Debug | **151/151** passed, 0 failed, 0 skipped |
| Пълен тестов пакет в Release | **151/151** passed, 0 failed, 0 skipped |
| `dotnet build` (Debug) | **0 warnings, 0 errors** |
| `dotnet build` / `dotnet publish` (Release) | Успешно; публикувани 233 файла |
| Smoke на публикувания RC | `/`, `/Books`, `/Readers`, `/Loans`, `/Loans/Create`, `/Books/Create`, `/Readers/Create` → HTTP **200** |

Изпълнени команди:

```powershell
dotnet test --nologo --verbosity minimal
dotnet test -c Release --nologo --verbosity minimal
dotnet build --nologo
dotnet test --no-build --nologo --filter "FullyQualifiedName~Sprint8|FullyQualifiedName~LibraryServiceConflictTests" --verbosity minimal
dotnet publish src/LibraryManagement.Web -c Release --nologo -o "$env:TEMP\library-management-sprint8-rc"
```

---

## 2. Разпределение по нива и модули

| Ниво / област | Брой | Резултат | Забележка |
|---|---|---|---|
| Domain (регресия) | 49 | ✅ 49/49 | Правила за `Loan`, `BookCopy`, `Reader`, `LoanPolicy`, ISBN |
| Application (компонентни + регресия) | 78 | ✅ 78/78 | Вкл. **7 нови** теста в `LibraryServiceConflictTests` |
| Infrastructure (интеграционни + регресия) | 22 | ✅ 22/22 | Вкл. **5 нови** теста в `Sprint8IntegrationTests` |
| EndToEnd (HTTP, нови) | 2 | ✅ 2/2 | `Sprint8EndToEndTests` |
| **Общо** | **151** | ✅ **151/151** | 137 стари + 14 нови |

---

## 3. Първо (червено) изпълнение – възпроизвеждане на дефектите

Преди поправките бяха стартирани само новите тестове:

```powershell
dotnet test --filter "FullyQualifiedName~Sprint8|FullyQualifiedName~LibraryServiceConflictTests" --verbosity minimal
```

**Резултат:** Failed: **10**, Passed: **1**, Total: **11**.

| Паднал тест | Наблюдаван резултат | Дефект |
|---|---|---|
| `CreateBook_WhenSaveConflicts_ReturnsFriendlyIsbnError` | `PersistenceConflictException` излиза необработено | DEF-08-02 |
| `UpdateBook_WhenSaveConflicts_ReturnsFriendlyIsbnError` | `PersistenceConflictException` излиза необработено | DEF-08-02 |
| `AddCopy_WhenSaveConflicts_ReturnsFriendlyInventoryNumberError` | `PersistenceConflictException` излиза необработено | DEF-08-02 |
| `UpdateCopy_WhenSaveConflicts_ReturnsFriendlyInventoryNumberError` | `PersistenceConflictException` излиза необработено | DEF-08-02 |
| `CreateReader_WhenSaveConflicts_ReturnsFriendlySchoolNumberError` | `PersistenceConflictException` излиза необработено | DEF-08-02 |
| `UpdateReader_WhenSaveConflicts_ReturnsFriendlySchoolNumberError` | `PersistenceConflictException` излиза необработено | DEF-08-02 |
| `Regression_AddCopy_DuplicateInventoryIgnoringCase_WhenExistingStoredLowercaseCyrillic_IsRejected` | `Assert.False` – вторият дубликат е приет | DEF-08-01 |
| `Regression_UpdateCopy_DuplicateInventoryIgnoringCase_WhenExistingStoredLowercaseCyrillic_IsRejected` | `Assert.False` – дубликатът е приет при редакция | DEF-08-01 |
| `Regression_CreateReader_DuplicateSchoolNumberIgnoringCase_WhenExistingStoredLowercaseCyrillic_IsRejected` | `Assert.False` – вторият читател е създаден | DEF-08-01 |
| `Regression_UpdateReader_DuplicateSchoolNumberIgnoringCase_WhenExistingStoredLowercaseCyrillic_IsRejected` | `Assert.False` – дубликатът е приет при редакция | DEF-08-01 |
| `EndToEndScenario_BookCopyReaderLoanAndReturn_IntegratesAllModules` | ✅ Passed (потвърждава, че основният сценарий работи) | – |

След поправките бяха добавени още 3 нови теста (`Return_WhenSaveConflicts_ReturnsFriendlyError`
и двата HTTP теста в `Sprint8EndToEndTests`).

---

## 4. Повторно изпълнение след поправките (ретрест)

| Стъпка | Резултат |
|---|---|
| Целенасочен ретрест на новите тестове (14 теста) | ✅ **14/14 passed** |
| Пълен пакет Debug | ✅ **151/151 passed** |
| Пълен пакет Release | ✅ **151/151 passed** |
| Release publish | ✅ Успешно (233 файла) |
| Smoke на публикувания RC | ✅ Всички 7 проверени страници връщат 200 |

### 4.1. Проверен основен сценарий

`FullScenario_CreateBookCopyReaderBorrowAndReturn_WorksThroughPages` минава през реалното
приложение и потвърждава:

1. Таблото и началните страници се зареждат.
2. Книга „Под игото“ се създава през `/Books/Create` и се пренасочва към детайлите.
3. Към книгата се добавят копия `ИНВ-001` и `ИНВ-002`; и двете са „Налично“.
4. Читател „Иван Петров“ с училищен № `12345` се регистрира през `/Readers/Create`.
5. `/Loans/Create` предлага читателя и свободните копия; заемане на `ИНВ-001` пренасочва
   към `/Loans`, където има „В срок“ и успешно съобщение.
6. Каталогът показва „1 от 2 налични“, книгата – „Заето“, читателят – активния заем.
7. Бутонът „Върни“ приключва заемането; `/Loans` показва „Няма активни заемания“,
   каталогът – „2 от 2 налични“, книгата вече няма „Заето“, а читателят – заем.

`DuplicateInventoryNumber_ThroughPage_ShowsValidationErrorAndKeepsSingleCopy` потвърждава,
че дублиращ инвентарен номер с кирилица в различен регистър се отказва през реалната
форма с разбираема грешка и не се записва второ копие.

---

## 5. Заключение

- Основният end-to-end сценарий работи от начало до край през реалните Razor Pages.
- Всички 151 автоматични теста минават в Debug и Release.
- Откритите два дефекта (DEF-08-01 и DEF-08-02) са поправени и ретествани.
- Няма отворени критични дефекти.
- Release candidate е готов за преглед и демонстрация – виж `docs/08_release_candidate.md`.
