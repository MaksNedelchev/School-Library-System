# Спринт 8 – Регистър на дефектите

**Дата:** 18.12.2026  
**Обхват:** интеграция на „Книги“, „Читатели“ и „Заеми“, Спринт 8  
**Среда на откриване:** xUnit + SQLite in-memory / `WebApplicationFactory`

## 1. Обобщение

| ID | Заглавие | Модул | Тежест | Приоритет | Статус |
|---|---|---|---|---|---|
| DEF-08-01 | Уникалността на инвентарните и училищните номера пропуска дубликати с кирилица в различен регистър | Книги / Читатели | Критичен | P1 | ✅ Поправен и ретестван (Closed) |
| DEF-08-02 | Необработен `PersistenceConflictException` при конкурентен запис извън заемането | Книги / Читатели / Заеми | Висок | P1 | ✅ Поправен и ретестван (Closed) |

**Отворени критични дефекти:** 0  
**Отворени дефекти общо:** 0

---

## 2. DEF-08-01 – Дубликати с кирилица в различен регистър

| Поле | Стойност |
|---|---|
| **ID** | DEF-08-01 |
| **Заглавие** | Уникалността на инвентарните и училищните номера не открива дубликати с кирилица в различен регистър |
| **Модул** | Книги (инвентарни номера), Читатели (училищни номера) |
| **Открит при** | Интеграционни регресионни тестове със SQLite (`Sprint8IntegrationTests`) |
| **Дата** | 18.12.2026 |
| **Тежест / приоритет** | Критичен / P1 |
| **Статус** | ✅ Поправен и ретестван (Closed) |
| **Засегнати изисквания** | Уникален инвентарен номер (Спринт 5), уникален училищен номер (Спринт 5), цялост на данните |

### Възпроизвеждане

1. Създайте книга и добавете копие с инвентарен номер `инв-001` (малки кирилски букви).
2. Опитайте да добавите второ копие с `ИНВ-001` (главни кирилски букви).
   - **Очаквано:** отказ с грешка „Инвентарният номер … вече се използва от друго копие.“
   - **Действително:** копието се създава; в базата има два записа.
3. Същото с редакция на копие (`UpdateCopyAsync`) към вече зает номер.
4. Създайте читател с училищен номер `аб12` и опитайте да създадете/редактирате друг
   читател с `АБ12`.

### Причина

`BookRepository` и `ReaderRepository` сравняваха в SQL чрез `ToUpper()` /
`ToUpperInvariant()`. SQLite функцията `upper()` (както и `NOCASE` колацията) обръща
само ASCII букви; кирилските букви остават непроменени, затова `upper('инв-001')`
не съвпада с `ИНВ-001`. Уникалният индекс в SQLite е и с двоично сравнение, т.е. не
блокира разнописни стойности.

### Поправка

- В `BookRepository.IsbnExistsAsync`, `BookRepository.InventoryNumberExistsAsync` и
  `ReaderRepository.SchoolNumberExistsAsync` стойностите се зареждат и сравняват в
  .NET с `StringComparison.OrdinalIgnoreCase`, което работи коректно за кирилица и
  всички Unicode букви.
- Запазени са приложните проверки в `LibraryService` и уникалните индекси в базата.
- Премахнато е неефективното за кирилица SQL `ToUpper()` сравнение.

### Ретрест

| Тест | Резултат |
|---|---|
| `Regression_AddCopy_DuplicateInventoryIgnoringCase_WhenExistingStoredLowercaseCyrillic_IsRejected` | ✅ Passed |
| `Regression_UpdateCopy_DuplicateInventoryIgnoringCase_WhenExistingStoredLowercaseCyrillic_IsRejected` | ✅ Passed |
| `Regression_CreateReader_DuplicateSchoolNumberIgnoringCase_WhenExistingStoredLowercaseCyrillic_IsRejected` | ✅ Passed |
| `Regression_UpdateReader_DuplicateSchoolNumberIgnoringCase_WhenExistingStoredLowercaseCyrillic_IsRejected` | ✅ Passed |
| `DuplicateInventoryNumber_ThroughPage_ShowsValidationErrorAndKeepsSingleCopy` (HTTP) | ✅ Passed |
| Пълен пакет | ✅ 151/151 |

**Заключение:** Дефектът е затворен. Няма останали известни критични дефекти по уникалността
при нормална работа.

---

## 3. DEF-08-02 – Необработен конфликт при запис извън заемането

| Поле | Стойност |
|---|---|
| **ID** | DEF-08-02 |
| **Заглавие** | Необработен `PersistenceConflictException` при конкурентен запис в операции извън заемането |
| **Модул** | Книги, Читатели, Заеми (връщане) |
| **Открит при** | Компонентни тестове с `FakeLibraryStore` (`LibraryServiceConflictTests`) |
| **Дата** | 18.12.2026 |
| **Тежест / приоритет** | Висок / P1 |
| **Статус** | ✅ Поправен и ретестван (Closed) |
| **Засегнати изисквания** | Обработка на грешки (Спринт 7), надеждност при паралелни заявки |

### Възпроизвеждане

1. Симулирайте `PersistenceConflictException` от `IUnitOfWork.SaveChangesAsync`
   (напр. едновременна заявка е записала същия ISBN, инвентарен номер или училищен номер
   между проверката и записа).
2. Извикайте `CreateBookAsync`, `UpdateBookAsync`, `AddCopyAsync`, `UpdateCopyAsync`,
   `CreateReaderAsync`, `UpdateReaderAsync` или `ReturnAsync`.
   - **Очаквано:** `OperationResult` с разбираема грешка към съответното поле.
   - **Действително:** изключението се пренася навън и в уеб приложението би довело до
     необработена грешка вместо валидационно съобщение.
3. Само `BorrowAsync` имаше `try/catch` за `PersistenceConflictException`.

### Причина

`UnitOfWork.SaveChangesAsync` обвива `DbUpdateException` в `PersistenceConflictException`,
но `LibraryService` хващаше това изключение само в `BorrowAsync`.

### Поправка

- Всички операции, които записват в базата, вече хващат `PersistenceConflictException`
  и връщат `OperationResult` с поле и разбираемо българско съобщение:
  - книга – `BookInput.Isbn` („Вече има книга с ISBN …“ / „Вече има друга книга с ISBN …“);
  - копие – `BookCopyInput.InventoryNumber` („Инвентарният номер … вече се използва…“);
  - читател – `ReaderInput.SchoolNumber` („Училищен номер … вече е регистриран…“);
  - връщане – обща грешка „Заемането вече е върнато или е променено от друг потребител.“.
- `BorrowAsync` запазва съществуващата си обработка за паралелно заемане на копие.

### Ретрест

| Тест | Резултат |
|---|---|
| `CreateBook_WhenSaveConflicts_ReturnsFriendlyIsbnError` | ✅ Passed |
| `UpdateBook_WhenSaveConflicts_ReturnsFriendlyIsbnError` | ✅ Passed |
| `AddCopy_WhenSaveConflicts_ReturnsFriendlyInventoryNumberError` | ✅ Passed |
| `UpdateCopy_WhenSaveConflicts_ReturnsFriendlyInventoryNumberError` | ✅ Passed |
| `CreateReader_WhenSaveConflicts_ReturnsFriendlySchoolNumberError` | ✅ Passed |
| `UpdateReader_WhenSaveConflicts_ReturnsFriendlySchoolNumberError` | ✅ Passed |
| `Return_WhenSaveConflicts_ReturnsFriendlyError` | ✅ Passed |
| Пълен пакет | ✅ 151/151 |

**Заключение:** Дефектът е затворен. Всички пътища за запис в `LibraryService` обработват
конфликт без необработено изключение.

---

## 4. Остатъчни рискове (не са отворени дефекти)

| Риск | Ниво | Коментар |
|---|---|---|
| Теоретичен race при едновременни заявки с разнописни кирилски номера | Нисък | Приложната проверка е в .NET, а уникалният индекс в SQLite е двоичен. При едновременен запис на `инв-001` и `ИНВ-001` и двете заявки биха минали проверката преди записа. За училищна библиотека (нисък паралелизъм) рискът е приемлив; бъдещо по-строго решение е нормализиран ключ/колона в БД. |
| Няма история на заеманията, справки, автентикация | Планирано | Отложено за следващ спринт, извън обхвата на Спринт 8. |
