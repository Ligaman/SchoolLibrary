# Училищна библиотека

[![Build and test](https://github.com/Ligaman/SchoolLibrary/actions/workflows/build.yml/badge.svg)](https://github.com/Ligaman/SchoolLibrary/actions/workflows/build.yml)

Настолно приложение (C# / WPF) за управление на училищната библиотека: каталог, читатели, заемане, връщане и проследяване на просрочени книги.

> **Цел:** всяка книга и всяко заемане се отчитат на едно място, така че библиотекарят обслужва по-бързо, наличността се проверява веднага, а просрочените книги се откриват автоматично.
> Подробно: [docs/01_problem_and_goal.md](docs/01_problem_and_goal.md)

**Статус:** спринт 6 – работят **„Книги“** (книги и екземпляри), **„Читатели“** и **„Заемане и връщане“**, с валидация, трайно съхранение и 244 автоматични теста.

---

## Изисквания

- Windows 10 или 11
- Visual Studio 2022 с работно натоварване **.NET desktop development** (включва .NET 8 SDK)
- Git

## Стартиране

1. `git clone <адрес-на-хранилището>`
2. Отворете `LibrarySystem.sln` във Visual Studio.
3. Десен бутон върху проекта **Library.Wpf** → *Set as Startup Project*.
4. **F5** за стартиране.
5. *Test → Run All Tests* за тестовете.

От команден ред:

```bash
dotnet build
dotnet run --project src/Library.Wpf
dotnet test
```

Данните се пазят в `%LOCALAPPDATA%\SchoolLibrary\library.json`.

При всяко качване в `main` GitHub Actions компилира проекта и пуска всички тестове на Windows ([`.github/workflows/build.yml`](.github/workflows/build.yml)).

## Какво може в момента

| Модул | Операции |
|---|---|
| Книги | добавяне, преглед, търсене по заглавие/автор/ISBN, редактиране |
| Екземпляри | добавяне с уникален инвентарен номер (`INV-0001`), преглед, редактиране, отписване, брой налични |
| Читатели | регистриране с автоматичен читателски номер (`R-0001`), преглед, търсене, редактиране, деактивиране |
| Заемане | избор на читател и екземпляр, проверка на правата и наличността, автоматичен срок (14/30 дни), екземплярът става „зает“ |
| Връщане | по инвентарен номер; заемането се приключва и екземплярът отново е наличен; списък със заетите книги |

Невалидните и дублираните данни и забранените заемания се отказват със съобщение на български. Подробно: [docs/05_books_and_readers.md](docs/05_books_and_readers.md), [docs/06_loans_and_returns.md](docs/06_loans_and_returns.md)

## Структура

```
library-system/
├── LibrarySystem.sln       – решението за Visual Studio
├── README.md               – този файл
├── CONTRIBUTING.md         – как работи екипът
├── BACKLOG.md              – приоритизиран backlog и статус на задачите
├── docs/                   – документация по спринтове и диаграми
├── src/
│   ├── Library.Core/       – логиката: модел, валидация, хранилища, LibraryService
│   └── Library.Wpf/        – прозорци и диалози
└── tests/
    └── Library.Tests/      – автоматични тестове (NUnit)
```

## Архитектура

Приложението е разделено на слоеве: **WPF → LibraryService → хранилища → модел**. Прозорците извикват само услугата, а всички правила се проверяват в `LibraryService`.

![Слоеве](docs/architecture_layers.png)

Подробно: [docs/04_architecture.md](docs/04_architecture.md)

## Документация

| Спринт | Документ |
|---|---|
| 1 | [Проблем, потребители, цел, критерии за успех](docs/01_problem_and_goal.md) |
| 2 | [Изисквания, бизнес правила, backlog](docs/02_requirements_and_backlog.md) |
| 3 | [User stories, use cases, прототип, тест за използваемост](docs/03_user_stories_use_cases_usability.md) |
| 4 | [Архитектура и технически скелет](docs/04_architecture.md) |
| 5 | [Книги и читатели: операции, валидация, тестове](docs/05_books_and_readers.md) |
| 6 | [Заемане и връщане: правила, екран, тестове](docs/06_loans_and_returns.md) |

## Екип

| Име | Роля |
|---|---|
| _______ | _______ |
| _______ | _______ |

Правила за работа в екип: [CONTRIBUTING.md](CONTRIBUTING.md)
