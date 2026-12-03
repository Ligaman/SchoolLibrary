# 04. Архитектура и технически скелет

**Проект:** Система за управление на училищна библиотека
**Спринт:** 4 – Технически скелет и екипна работа
**Версия:** 2.1 (C# / WPF; обновена в спринт 6)
**Свързани документи:** `02_requirements_and_backlog.md` (FR, NFR, BR), `03_user_stories_use_cases_usability.md` (UC-01, UC-02)

---

## 1. Технологично решение

| Решение | Избор | Защо |
|---|---|---|
| Език и платформа | **C# 12, .NET 8** | Изискване на проекта; силна типизация и удобна работа във Visual Studio. |
| Потребителски интерфейс | **WPF** (настолно приложение за Windows) | Изискване на проекта. Библиотекарят работи на един компютър на гишето. |
| Архитектура | **Слоеве** в отделни проекти: UI → услуга → хранилище → модел | Всяко правило живее на едно място; логиката се тества без прозорци. |
| Хранилище | **JSON файл** (`System.Text.Json`) | Вградено в .NET, без сървър и без допълнителни пакети; архивът е копие на един файл (NFR-09). |
| Тестове | **NUnit 3** | Интегриран в Test Explorer на Visual Studio. |
| Контрол на версиите | Git + GitHub | Проследимост на всяка промяна до задача от backlog-а. |

> **Промяна спрямо документи 01–03:** там системата е описана като уеб приложение. Реализацията е настолно WPF приложение. Проблемът, потребителите, изискванията, бизнес правилата и екраните от прототипа остават същите; отпадат само изискванията за браузър и телефон (NFR-05). Достъпът на ученици и учители до каталога (П4) става през компютъра в библиотеката.

---

## 2. Проекти в решението

| Проект | Вид | Съдържание | Зависи от |
|---|---|---|---|
| `Library.Core` | Class Library (`net8.0`) | Модел, валидация, хранилища, `LibraryService` | нищо |
| `Library.Wpf` | WPF Application (`net8.0-windows`) | Прозорци и диалози | `Library.Core` |
| `Library.Tests` | NUnit Test Project (`net8.0`) | Автоматични тестове на `Library.Core` | `Library.Core` |

Логиката е в отделен проект без WPF, затова тестовете не отварят прозорци и се изпълняват за секунди.

---

## 3. Слоеве на приложението

![Слоеве](architecture_layers.png)

```mermaid
flowchart TB
    U["Потребител<br/>(библиотекар)"]
    subgraph UI["Library.Wpf – потребителски интерфейс"]
        W["MainWindow<br/>BookDialog · CopyDialog · ReaderDialog"]
    end
    subgraph S["Library.Core / Services – бизнес логика"]
        LS["LibraryService"]
        P["LoanPolicy<br/>(лимити и срокове)"]
    end
    subgraph R["Library.Core / Repositories – достъп до данни"]
        RI["Интерфейси:<br/>IBookRepository, ICopyRepository,<br/>IReaderRepository, ILoanRepository"]
        MEM["InMemory…Repository"]
        JS["JsonLibraryStore<br/>(файл library.json)"]
    end
    subgraph D["Library.Core / Domain – модел"]
        M["Book · BookCopy · Reader · Loan"]
        V["Validate · грешки"]
    end
    U --> W
    W -->|"извиква само"| LS
    LS --> P
    LS -->|"чрез интерфейси"| RI
    RI --- MEM
    MEM --- JS
    LS --> M
    RI --> M
    M --> V
```

**Правило за зависимостите:** всеки слой познава само слоя под себе си.
- Прозорците **никога** не пишат във файла и не проверяват правила – само извикват `LibraryService` и показват съобщението на `LibraryException`.
- `LibraryService` зависи от **интерфейсите** на хранилищата, не от конкретното съхранение. В тестовете се подава хранилище в паметта, а в приложението – това от `JsonLibraryStore`.
- Моделът (`Domain`) не зависи от нищо.

---

## 4. Класова диаграма

![Класова диаграма](architecture_classes.png)

```mermaid
classDiagram
    direction LR
    class Book {
        +int Id
        +string Title
        +string Author
        +string Isbn
        +int? Year
        +string Genre
    }
    class BookCopy {
        +string InventoryNumber
        +int BookId
        +CopyStatus Status
        +string Shelf
        +bool ReferenceOnly
        +bool IsAvailable
    }
    class Reader {
        +int Id
        +string CardNumber
        +string FullName
        +ReaderRole Role
        +string ClassName
        +string Email
        +bool Active
    }
    class Loan {
        +int Id
        +string InventoryNumber
        +int ReaderId
        +DateOnly LoanedOn
        +DateOnly DueOn
        +DateOnly? ReturnedOn
        +bool Extended
        +bool IsActive
        +IsOverdue(today) bool
        +DaysOverdue(today) int
    }
    class CopyStatus {
        <<enumeration>>
        Available
        Loaned
        Lost
        WrittenOff
    }
    class ReaderRole {
        <<enumeration>>
        Student
        Teacher
        Librarian
    }
    class LoanPolicy {
        +MaxLoans(role) int
        +LoanDays(role) int
        +int ExtensionDays
    }
    class LibraryService {
        +AddBook(...) Book
        +UpdateBook(id, ...) Book
        +SearchBooks(query) list
        +AddCopy(...) BookCopy
        +UpdateCopy(inv, ...) BookCopy
        +WriteOffCopy(inv) BookCopy
        +AvailableCopies(bookId) int
        +RegisterReader(...) Reader
        +UpdateReader(id, ...) Reader
        +SearchReaders(query) list
        +SetReaderActive(id, active) Reader
        +GetReaderStatus(readerId, today) ReaderLoanStatus
        +CheckLoan(readerId, inv, today) LoanPreview
        +LendCopy(readerId, inv, today) Loan
        +FindActiveLoan(inv) LoanDetails
        +ReturnCopy(inv, today) Loan
        +ActiveLoans(query) list
    }
    class LibraryException {
        +string Message
    }
    class IBookRepository {
        <<interface>>
    }
    class ICopyRepository {
        <<interface>>
    }
    class IReaderRepository {
        <<interface>>
    }
    class ILoanRepository {
        <<interface>>
    }
    class JsonLibraryStore {
        library.json
    }
    class MainWindow {
        Заемане и връщане, Книги, Читатели
    }

    Book "1" --> "1..*" BookCopy : има екземпляри
    Reader "1" --> "0..*" Loan : заема
    BookCopy "1" --> "0..*" Loan : история
    BookCopy --> CopyStatus
    Reader --> ReaderRole
    LibraryService --> LoanPolicy
    LibraryService ..> LibraryException : хвърля
    LibraryService --> IBookRepository
    LibraryService --> ICopyRepository
    LibraryService --> IReaderRepository
    LibraryService --> ILoanRepository
    JsonLibraryStore ..|> IBookRepository : осигурява
    MainWindow --> LibraryService : използва
```

### Връзки

| Връзка | Кратност | Значение |
|---|---|---|
| Book → BookCopy | 1 към 1..* | Едно заглавие има един или повече физически екземпляра, всеки с уникален инвентарен номер (FR-06, FR-07). |
| Reader → Loan | 1 към 0..* | Читателят има история от заемания; активните са най-много 3 за ученик (BR-01). |
| BookCopy → Loan | 1 към 0..* | Екземплярът има история, но **най-много едно активно** заемане (NFR-10). |
| LibraryService → хранилища | зависимост | Услугата чете и записва само чрез интерфейсите. |
| MainWindow → LibraryService | зависимост | Единственият вход към логиката. |

---

## 5. Компоненти и отговорности

| Компонент | Файл | Отговорност | Не отговаря за |
|---|---|---|---|
| **Book** | `Domain/Book.cs` | Описание на заглавие: заглавие, автор, ISBN, година, жанр. | Наличност – тя е по екземпляри. |
| **BookCopy** | `Domain/BookCopy.cs` | Един физически екземпляр: инвентарен номер, статус, рафт, „само в библиотеката“. | Кой го е заел – това е в `Loan`. |
| **Reader** | `Domain/Reader.cs` | Читател: читателски номер, име, роля, клас, имейл, активен ли е. | Лимити – те са в `LoanPolicy`. |
| **Loan** | `Domain/Loan.cs` | Едно заемане: кой, кой екземпляр, кога, срок, кога върнато. Знае дали е просрочено. | Дали заемането е позволено. |
| **CopyStatus, ReaderRole** | `Domain/Enums.cs` | Допустимите стойности за статус и роля и надписите им на български. | – |
| **Validate** | `Domain/Validate.cs` | Правилото за всяко поле: почиства и проверява. | Уникалност – тя е в услугата. |
| **LibraryException** и наследници | `Domain/Errors.cs` | `ValidationException`, `DuplicateException`, `NotFoundException` със съобщение за потребителя. | – |
| **LoanPolicy** | `Services/LoanPolicy.cs` | Числата от бизнес правилата: лимит, срок, удължаване (BR-01, BR-02, BR-07). | Проверката на правилата. |
| **LibraryService** | `Services/LibraryService.cs` | **Цялата бизнес логика**: книги, екземпляри, читатели, заемане, връщане, просрочени. | Как се пазят данните; как се показват. |
| **LoanRefusedException** | `Services/LoanRefusedException.cs` | Отказ при заемане с код (напр. `HasOverdue`, `LimitReached`). | – |
| **LoanDetails, LoanPreview, ReaderLoanStatus** | `Services/LoanViews.cs` | Готови данни за екрана: заемането с книгата и читателя; срок преди заемане; може ли читателят да заема. | Бизнес правила. |
| **I…Repository** | `Repositories/Interfaces.cs` | Договор: `Add`, `Get`, `Update`, `Find…`, `Search`. | Бизнес правила. |
| **InMemory…Repository** | `Repositories/InMemoryRepositories.cs` | Работно копие на данните в паметта; ползва се и в тестовете. | Трайно съхранение. |
| **JsonLibraryStore** | `Repositories/JsonLibraryStore.cs` | Зарежда данните от файл и ги записва след всяка промяна. | Бизнес правила. |
| **LibraryFactory** | `LibraryFactory.cs` | Сглобява услугата с избраното хранилище. | – |
| **MainWindow** | `Library.Wpf/MainWindow.xaml` | Раздели „Заемане и връщане“, „Книги“ и „Читатели“: таблици, търсене, бутони. | Правила и данни. |
| **BookDialog, CopyDialog, ReaderDialog** | `Library.Wpf/*.xaml` | Форми за добавяне и редактиране; показват грешката до формата. | Правила и данни. |

---

## 6. Как минава „Заемане“ през слоевете (UC-01)

```mermaid
sequenceDiagram
    actor L as Библиотекар
    participant UI as Прозорец „Заемане“
    participant S as LibraryService
    participant RR as IReaderRepository
    participant CR as ICopyRepository
    participant LR as ILoanRepository
    L->>UI: избира читател, въвежда INV-0457, „Заеми“
    UI->>S: LendCopy(readerId, "INV-0457", today)
    S->>RR: Get(readerId)
    S->>LR: FindActiveByReader(readerId)
    alt има просрочена книга (BR-03) или лимит (BR-01)
        S-->>UI: LoanRefusedException(HasOverdue / LimitReached)
        UI-->>L: червено съобщение + следваща стъпка
    else всичко е наред
        S->>CR: Get("INV-0457") – проверка BR-04, BR-06
        S->>LR: Add(Loan с DueOn = today + 14)
        S->>CR: Update(статус = Loaned)
        S-->>UI: Loan
        UI-->>L: „Заето до 26.11.2026“
    end
```

---

## 7. Папкова структура

```
library-system/
├── LibrarySystem.sln           – решението за Visual Studio
├── README.md                   – описание, стартиране, структура
├── CONTRIBUTING.md             – как работи екипът (клонове, commit-и, преглед)
├── BACKLOG.md                  – приоритизиран backlog със статус
├── .gitignore
├── docs/                       – документите от спринтовете и диаграмите
├── src/
│   ├── Library.Core/           – логиката (без интерфейс)
│   │   ├── Domain/             – Book, BookCopy, Reader, Loan, Validate, грешки
│   │   ├── Repositories/       – интерфейси, хранилища в паметта, JSON файл
│   │   ├── Services/           – LibraryService, LoanPolicy
│   │   └── LibraryFactory.cs
│   └── Library.Wpf/            – прозорци и диалози
└── tests/
    └── Library.Tests/          – автоматични тестове (NUnit)
```

---

## 8. Технически решения – статус

| Въпрос | Решение | Кога |
|---|---|---|
| Платформа | C# / .NET 8 / WPF | Спринт 4 |
| Трайно съхранение | JSON файл в `%LOCALAPPDATA%\SchoolLibrary\library.json` | Спринт 5 |
| Модел | Неизменяеми класове, които се проверяват в конструктора | Спринт 5 |
| Вход и роли (#2, #3) | Прозорец за вход; хеширане на паролите (NFR-06) | Предстои |
| Срок при уикенд (BR-02) | Събота и неделя → понеделник | Спринт 6 |
| Официални празници (BR-02) | Списък с неучебни дни в настройките | С #19 |
| По-голяма база | При нужда – SQLite; сменя се само хранилището | При нужда |
