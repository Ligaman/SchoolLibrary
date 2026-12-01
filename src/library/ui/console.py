"""Конзолен интерфейс за модулите „Книги“ и „Читатели“.

Само показва и пита. Всички проверки са в LibraryService – тук се хваща
LibraryError и се показва съобщението ѝ.
"""

from typing import Callable

from library.domain import Book, BookCopy, LibraryError, Reader, ReaderRole
from library.services import LibraryService

KEEP = "Enter = без промяна"


class ConsoleApp:
    def __init__(self, service: LibraryService,
                 input_fn: Callable[[str], str] = input,
                 print_fn: Callable[..., None] = print) -> None:
        self.service = service
        self._input = input_fn
        self._print = print_fn

    # --- Общи --------------------------------------------------------------

    def run(self) -> None:
        self._menu("УЧИЛИЩНА БИБЛИОТЕКА", [
            ("Книги и екземпляри", self._books_menu),
            ("Читатели", self._readers_menu),
        ], back_label="Изход")
        self._print("Довиждане!")

    def _menu(self, title: str, items: list, back_label: str = "Назад") -> None:
        while True:
            self._print(f"\n=== {title} ===")
            for number, (label, _) in enumerate(items, start=1):
                self._print(f"  {number}. {label}")
            self._print(f"  0. {back_label}")
            choice = self._ask("Избор")
            if choice == "0":
                return
            if choice.isdigit() and 1 <= int(choice) <= len(items):
                try:
                    items[int(choice) - 1][1]()
                except LibraryError as error:
                    self._print(f"\n  ✗ Грешка: {error.message}")
            else:
                self._print(f"  Въведете число от 0 до {len(items)}.")

    def _ask(self, label: str) -> str:
        try:
            return self._input(f"{label}: ").strip()
        except EOFError:
            return "0"

    def _ask_number(self, label: str) -> int:
        text = self._ask(label)
        if not text.isdigit():
            raise LibraryError(f"„{text}“ не е число.")
        return int(text)

    def _ask_change(self, label: str, current) -> dict:
        """Пита за нова стойност. Enter пази старата, „-“ изчиства полето."""
        shown = current if current not in ("", None) else "празно"
        text = self._ask(f"{label} [{shown}]")
        if text == "":
            return {}
        return {"value": "" if text == "-" else text}

    def _ask_yes_no(self, label: str, default: bool = False) -> bool:
        text = self._ask(f"{label} (д/н) [{'д' if default else 'н'}]").lower()
        if text == "":
            return default
        return text in ("д", "да", "y", "yes")

    # --- Книги -------------------------------------------------------------

    def _books_menu(self) -> None:
        self._menu("КНИГИ И ЕКЗЕМПЛЯРИ", [
            ("Добави книга", self._add_book),
            ("Търси / покажи всички книги", self._list_books),
            ("Преглед на книга с екземплярите ѝ", self._show_book),
            ("Редактирай книга", self._edit_book),
            ("Добави екземпляр", self._add_copy),
            ("Редактирай екземпляр", self._edit_copy),
            ("Отпиши екземпляр", self._write_off_copy),
        ])

    def _book_line(self, book: Book) -> str:
        year = f" ({book.year})" if book.year else ""
        free = self.service.available_copies(book.id)
        total = self.service.total_copies(book.id)
        return f"[{book.id}] {book.title} – {book.author}{year} · налични {free} от {total}"

    @staticmethod
    def _copy_line(copy: BookCopy) -> str:
        parts = [copy.inventory_number, copy.status.value]
        if copy.shelf:
            parts.append(f"рафт {copy.shelf}")
        if copy.reference_only:
            parts.append("само в библиотеката")
        return " · ".join(parts)

    def _add_book(self) -> None:
        self._print("\nНова книга (полетата със * са задължителни)")
        book = self.service.add_book(
            title=self._ask("Заглавие *"),
            author=self._ask("Автор *"),
            isbn=self._ask("ISBN"),
            year=self._ask("Година") or None,
            genre=self._ask("Жанр"),
        )
        self._print(f"  ✓ Книгата е добавена с номер {book.id}. Сега добавете екземпляр.")

    def _list_books(self) -> None:
        query = self._ask("Търси по заглавие, автор или ISBN (Enter = всички)")
        books = self.service.search_books(query)
        if not books:
            self._print("  Няма намерени книги. Проверете изписването.")
            return
        self._print(f"\nНамерени: {len(books)}")
        for book in books:
            self._print("  " + self._book_line(book))

    def _show_book(self) -> None:
        book = self.service.get_book(self._ask_number("Номер на книга"))
        self._print(f"\n{self._book_line(book)}")
        self._print(f"  ISBN: {book.isbn or '–'} · Жанр: {book.genre or '–'}")
        copies = self.service.copies_of_book(book.id)
        if not copies:
            self._print("  Няма екземпляри.")
        for copy in copies:
            self._print("  • " + self._copy_line(copy))

    def _edit_book(self) -> None:
        book = self.service.get_book(self._ask_number("Номер на книга"))
        self._print(f"\nРедакция на „{book.title}“ ({KEEP}, „-“ = изчисти)")
        changes = {}
        for field, label in [("title", "Заглавие"), ("author", "Автор"), ("isbn", "ISBN"),
                             ("year", "Година"), ("genre", "Жанр")]:
            answer = self._ask_change(label, getattr(book, field))
            if answer:
                changes[field] = answer["value"]
        if not changes:
            self._print("  Няма промени.")
            return
        self.service.update_book(book.id, **changes)
        self._print("  ✓ Книгата е обновена.")

    def _add_copy(self) -> None:
        book = self.service.get_book(self._ask_number("Номер на книга"))
        self._print(f"\nНов екземпляр на „{book.title}“")
        copy = self.service.add_copy(
            book.id,
            self._ask("Инвентарен номер * (напр. INV-0001)"),
            shelf=self._ask("Рафт"),
            reference_only=self._ask_yes_no("Само за четене в библиотеката"),
        )
        self._print(f"  ✓ Екземпляр {copy.inventory_number} е добавен.")

    def _edit_copy(self) -> None:
        copy = self.service.get_copy(self._ask("Инвентарен номер"))
        self._print(f"\nРедакция на {self._copy_line(copy)} ({KEEP})")
        changes = {}
        answer = self._ask_change("Рафт", copy.shelf)
        if answer:
            changes["shelf"] = answer["value"]
        reference = self._ask_yes_no("Само за четене в библиотеката", copy.reference_only)
        if reference != copy.reference_only:
            changes["reference_only"] = reference
        if not changes:
            self._print("  Няма промени.")
            return
        self.service.update_copy(copy.inventory_number, **changes)
        self._print("  ✓ Екземплярът е обновен.")

    def _write_off_copy(self) -> None:
        copy = self.service.get_copy(self._ask("Инвентарен номер"))
        if not self._ask_yes_no(f"Отписване на {copy.inventory_number}. Сигурни ли сте"):
            self._print("  Отказано.")
            return
        self.service.write_off_copy(copy.inventory_number)
        self._print("  ✓ Екземплярът е отписан.")

    # --- Читатели ----------------------------------------------------------

    def _readers_menu(self) -> None:
        self._menu("ЧИТАТЕЛИ", [
            ("Регистрирай читател", self._add_reader),
            ("Търси / покажи всички читатели", self._list_readers),
            ("Преглед на читател", self._show_reader),
            ("Редактирай читател", self._edit_reader),
            ("Деактивирай / активирай читател", self._toggle_reader),
        ])

    @staticmethod
    def _reader_line(reader: Reader) -> str:
        role = reader.role.value + (f" {reader.class_name}" if reader.class_name else "")
        state = "активен" if reader.active else "ДЕАКТИВИРАН"
        return f"{reader.card_number} · {reader.full_name} · {role} · {state}"

    def _ask_role(self, current: ReaderRole = None) -> ReaderRole:
        hint = f" [{current.value}]" if current else ""
        text = self._ask(f"Роля: 1 = ученик, 2 = учител{hint}")
        if text == "" and current:
            return current
        if text == "1":
            return ReaderRole.STUDENT
        if text == "2":
            return ReaderRole.TEACHER
        raise LibraryError("Изберете 1 (ученик) или 2 (учител).")

    def _add_reader(self) -> None:
        self._print("\nНов читател (полетата със * са задължителни)")
        name = self._ask("Име и фамилия *")
        role = self._ask_role()
        class_name = self._ask("Клас * (напр. 8А)") if role is ReaderRole.STUDENT else ""
        reader = self.service.register_reader(name, role, class_name, self._ask("Имейл"))
        self._print(f"  ✓ Читателят е регистриран с читателски номер {reader.card_number}.")

    def _list_readers(self) -> None:
        query = self._ask("Търси по име, клас или читателски номер (Enter = всички)")
        readers = self.service.search_readers(query)
        if not readers:
            self._print("  Няма намерени читатели.")
            return
        self._print(f"\nНамерени: {len(readers)}")
        for reader in readers:
            self._print("  " + self._reader_line(reader))

    def _show_reader(self) -> None:
        reader = self.service.get_reader_by_card(self._ask("Читателски номер (напр. R-0001)"))
        self._print(f"\n{self._reader_line(reader)}")
        self._print(f"  Имейл: {reader.email or '–'}")

    def _edit_reader(self) -> None:
        reader = self.service.get_reader_by_card(self._ask("Читателски номер"))
        self._print(f"\nРедакция на {reader.full_name} ({KEEP}, „-“ = изчисти)")
        changes = {}
        answer = self._ask_change("Име и фамилия", reader.full_name)
        if answer:
            changes["full_name"] = answer["value"]
        role = self._ask_role(reader.role)
        if role is not reader.role:
            changes["role"] = role
        if role is ReaderRole.STUDENT:
            answer = self._ask_change("Клас", reader.class_name)
            if answer:
                changes["class_name"] = answer["value"]
        answer = self._ask_change("Имейл", reader.email)
        if answer:
            changes["email"] = answer["value"]
        if not changes:
            self._print("  Няма промени.")
            return
        self.service.update_reader(reader.id, **changes)
        self._print("  ✓ Читателят е обновен.")

    def _toggle_reader(self) -> None:
        reader = self.service.get_reader_by_card(self._ask("Читателски номер"))
        updated = self.service.set_reader_active(reader.id, not reader.active)
        state = "активиран" if updated.active else "деактивиран"
        self._print(f"  ✓ {updated.full_name} е {state}.")
