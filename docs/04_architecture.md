# 04. Архитектура и технически скелет

**Проект:** Система за управление на училищна библиотека
**Спринт:** 4 – Технически скелет и екипна работа
**Версия:** 1.1 (обновена в спринт 5)
**Свързани документи:** `02_requirements_and_backlog.md` (FR, NFR, BR), `03_user_stories_use_cases_usability.md` (UC-01, UC-02)

---

## 1. Технологично решение

| Решение | Избор | Защо |
|---|---|---|
| Език | **Python 3.11+** | Четим код, бърз старт, вградени `dataclasses`, `unittest`, `sqlite3`. |
| Архитектура | **Слоеве** (UI → услуга → хранилище → модел) | Всяко правило живее на едно място; UI може да се смени без промяна на логиката. |
| Хранилище (MVP) | В паметта → после **SQLite** | Скелетът работи без база; SQLite не изисква сървър (NFR-09 архив = копие на файла). |
| Потребителски интерфейс | Уеб (Flask) – следващ спринт | Изискване за браузър и телефон (NFR-05). |
| Тестове | `unittest` | Вграден, без инсталиране. |
| Контрол на версиите | Git + GitHub | Проследимост на всяка промяна до задача от backlog-а. |

---

## 2. Слоеве на приложението

![Слоеве](architecture_layers.png)

```mermaid
flowchart TB
    U["Потребител<br/>(библиотекар, ученик, учител)"]
    subgraph UI["ui – потребителски интерфейс"]
        W["Конзола (ui/console.py)<br/>Уеб екрани E1–E8 (предстои)"]
    end
    subgraph S["services – бизнес логика"]
        LS["LibraryService"]
        P["LoanPolicy<br/>(лимити и срокове)"]
        ER["LoanRefusedError"]
    end
    subgraph R["repositories – достъп до данни"]
        RI["Интерфейси:<br/>BookRepository, CopyRepository,<br/>ReaderRepository, LoanRepository"]
        MEM["InMemory… (скелет, тестове)"]
        SQL["Sqlite… (файл library.db)"]
    end
    subgraph D["domain – модел"]
        M["Book · BookCopy · Reader · Loan"]
    end
    U --> W
    W -->|"извиква само"| LS
    LS --> P
    LS -.->|"хвърля"| ER
    LS -->|"чрез интерфейси"| RI
    RI --- MEM
    RI --- SQL
    LS --> M
    RI --> M
```

**Правило за зависимостите:** всеки слой познава само слоя под себе си.
- UI **никога** не пише в хранилището и не проверява правила – само извиква `LibraryService`.
- `LibraryService` зависи от **интерфейсите** на хранилищата, не от конкретната база. Затова в тестовете се подава хранилище в паметта, а в реалната система – SQLite.
- Моделът (`domain`) не зависи от нищо.

---

## 3. Класова диаграма

![Класова диаграма](architecture_classes.png)

```mermaid
classDiagram
    direction LR
    class Book {
        +int id
        +str title
        +str author
        +str isbn
        +int year
        +str genre
    }
    class BookCopy {
        +str inventory_number
        +int book_id
        +CopyStatus status
        +str shelf
        +bool reference_only
        +is_available() bool
    }
    class Reader {
        +int id
        +str card_number
        +str full_name
        +ReaderRole role
        +str class_name
        +str email
        +bool active
    }
    class Loan {
        +int id
        +str inventory_number
        +int reader_id
        +date loaned_on
        +date due_on
        +date returned_on
        +bool extended
        +is_active() bool
        +is_overdue(today) bool
        +days_overdue(today) int
    }
    class CopyStatus {
        <<enumeration>>
        AVAILABLE
        LOANED
        LOST
        WRITTEN_OFF
    }
    class ReaderRole {
        <<enumeration>>
        STUDENT
        TEACHER
        LIBRARIAN
    }
    class LoanPolicy {
        +max_loans(role) int
        +loan_days(role) int
        +extension_days int
    }
    class LibraryService {
        +lend_copy(reader_id, inventory_number, today) Loan
        +return_copy(inventory_number, today) Loan
        +extend_loan(loan_id, today) Loan
        +overdue_loans(today, class_name) list
        +loans_of_reader(reader_id) list
        +add_book(...) Book
        +update_book(id, changes) Book
        +search_books(query) list
        +add_copy(...) BookCopy
        +update_copy(inv, changes) BookCopy
        +write_off_copy(inv) BookCopy
        +available_copies(book_id) int
        +register_reader(...) Reader
        +update_reader(id, changes) Reader
        +search_readers(query) list
        +set_reader_active(id, active) Reader
    }
    class LoanRefusedError {
        +str code
        +str message
    }
    class BookRepository {
        <<interface>>
    }
    class CopyRepository {
        <<interface>>
    }
    class ReaderRepository {
        <<interface>>
    }
    class LoanRepository {
        <<interface>>
    }
    class WebUI {
        екрани E1–E8
    }

    Book "1" --> "1..*" BookCopy : има копия
    Reader "1" --> "0..*" Loan : заема
    BookCopy "1" --> "0..*" Loan : история
    BookCopy --> CopyStatus
    Reader --> ReaderRole
    LibraryService --> LoanPolicy
    LibraryService ..> LoanRefusedError : хвърля
    LibraryService --> BookRepository
    LibraryService --> CopyRepository
    LibraryService --> ReaderRepository
    LibraryService --> LoanRepository
    WebUI --> LibraryService : използва
```

### Връзки

| Връзка | Кратност | Значение |
|---|---|---|
| Book → BookCopy | 1 към 1..* | Едно заглавие има един или повече физически екземпляра, всеки с уникален инвентарен номер (FR-06, FR-07). |
| Reader → Loan | 1 към 0..* | Читателят има история от заемания; активните са най-много 3 за ученик (BR-01). |
| BookCopy → Loan | 1 към 0..* | Копието има история, но **най-много едно активно** заемане (NFR-10). |
| LibraryService → хранилища | зависимост | Услугата чете и записва само чрез интерфейсите. |
| WebUI → LibraryService | зависимост | Единственият вход към логиката. |

---

## 4. Компоненти и отговорности

| Компонент | Файл | Отговорност | Не отговаря за |
|---|---|---|---|
| **Book** | `domain/book.py` | Описание на заглавие: заглавие, автор, ISBN, година, жанр. | Наличност – тя е по копия. |
| **BookCopy** | `domain/book_copy.py` | Един физически екземпляр: инвентарен номер, статус, рафт, „само в библиотеката“. | Кой го е заел – това е в `Loan`. |
| **Reader** | `domain/reader.py` | Читател: читателски номер, име, роля, клас, имейл, активен ли е. | Лимити – те са в `LoanPolicy`. |
| **Loan** | `domain/loan.py` | Едно заемане: кой, кое копие, кога, срок, кога върнато, удължено ли е. Знае дали е просрочено. | Дали заемането е позволено. |
| **CopyStatus, ReaderRole** | `domain/enums.py` | Допустимите стойности за статус и роля (FR-08, FR-02). | – |
| **LoanPolicy** | `services/policy.py` | Числата от бизнес правилата: лимит, срок, удължаване (BR-01, BR-02, BR-07). Сменят се на едно място. | Проверката на правилата. |
| **LibraryService** | `services/library_service.py` | **Цялата бизнес логика**: заемане, връщане, удължаване, търсене, просрочени. Проверява BR-01…BR-13 и хвърля `LoanRefusedError` с ясна причина. | Как се пазят данните; как се показват. |
| **LoanRefusedError** | `services/errors.py` | Отказ с код (напр. `OVERDUE`, `LIMIT_REACHED`) и текст за екрана. | – |
| **…Repository (интерфейси)** | `repositories/base.py` | Договор: `get`, `add`, `update`, `find_…`. | Бизнес правила. |
| **InMemory…Repository** | `repositories/memory.py` | Реализация в паметта за тестове и демо. | Трайно съхранение. |
| **Sqlite…Repository** | `repositories/sqlite.py` | Трайно съхранение във файл; пази уникалността и в базата. | Бизнес правила. |
| **validation, errors** | `domain/validation.py`, `domain/errors.py` | Правилата за всяко поле и грешките със съобщения за потребителя. | Уникалност – тя е в услугата. |
| **ConsoleApp** | `ui/console.py` | Менюта за книги и читатели (спринт 5). | Правила и данни. |
| **WebUI** | `ui/web.py` | Екраните от прототипа (E1–E8): показва данни и предава действията на услугата. | Правила и данни. |

---

## 5. Как минава „Заемане“ през слоевете (UC-01)

```mermaid
sequenceDiagram
    actor L as Библиотекар
    participant UI as WebUI (E3)
    participant S as LibraryService
    participant RR as ReaderRepository
    participant CR as CopyRepository
    participant LR as LoanRepository
    L->>UI: избира читател, въвежда INV-0457, „Заеми“
    UI->>S: lend_copy(reader_id, "INV-0457", today)
    S->>RR: get(reader_id)
    S->>LR: find_active_by_reader(reader_id)
    alt има просрочена книга (BR-03) или лимит (BR-01)
        S-->>UI: LoanRefusedError(OVERDUE / LIMIT_REACHED)
        UI-->>L: червено съобщение + следваща стъпка
    else всичко е наред
        S->>CR: get("INV-0457") – проверка BR-04, BR-06
        S->>LR: add(Loan с due_on = today + 14)
        S->>CR: update(статус = LOANED)
        S-->>UI: Loan
        UI-->>L: „Заето до 26.11.2026“
    end
```

---

## 6. Папкова структура

```
library-system/
├── README.md               – описание, стартиране, структура
├── CONTRIBUTING.md         – как работи екипът (клонове, commit-и, преглед)
├── BACKLOG.md              – приоритизиран backlog със статус
├── .gitignore
├── docs/                   – документите от спринтове 1–4 и диаграмите
├── main.py                 – стартиране: python main.py
├── src/library/
│   ├── app.py              – сглобява услугата с избраното хранилище
│   ├── domain/             – Book, BookCopy, Reader, Loan, валидация, грешки
│   ├── repositories/       – интерфейси + реализации в паметта и в SQLite
│   ├── services/           – LibraryService, LoanPolicy, грешки при заемане
│   └── ui/                 – конзолен интерфейс и демо; уеб предстои
└── tests/                  – автоматични тестове
```

---

## 7. Технически решения – статус

| Въпрос | Варианти | Кога |
|---|---|---|
| Трайна база | SQLite чрез `sqlite3` | **Решено в спринт 5** (виж `05_books_and_readers.md`) |
| Интерфейс за спринт 5 | Конзолни менюта | **Решено в спринт 5** |
| Уеб рамка | Flask (предпочитан) / Django | С входа и ролите (#2, #3) |
| Хеширане на пароли | `bcrypt` или `hashlib.scrypt` | С #2 (NFR-06) |
| Учебни дни за BR-02 | Списък с неучебни дни в настройките | Със заемането (#7) |
