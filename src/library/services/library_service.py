"""LibraryService – цялата бизнес логика на библиотеката.

Спринт 5: каталог (книги и екземпляри) и читатели са реализирани.
Заемане, връщане и просрочени са със сигнатури и чакат следващите задачи.
"""

from dataclasses import replace
from datetime import date
from typing import Optional

from library.domain import (
    Book, BookCopy, CopyStatus, DuplicateError, Loan, NotFoundError, Reader,
    ReaderRole, ValidationError,
)
from library.domain import validation as v
from library.repositories.base import (
    BookRepository,
    CopyRepository,
    LoanRepository,
    ReaderRepository,
)
from library.services.policy import LoanPolicy

_BOOK_FIELDS = {"title", "author", "isbn", "year", "genre"}
_COPY_FIELDS = {"shelf", "reference_only"}
_READER_FIELDS = {"full_name", "role", "class_name", "email"}


class LibraryService:
    """Единственият вход от интерфейса към логиката.

    Получава хранилищата отвън (dependency injection), за да може в тестовете
    да се ползват хранилища в паметта, а в системата – SQLite.
    При невалидни данни хвърля ValidationError, при дублиране – DuplicateError,
    при липсващ запис – NotFoundError. Всички носят съобщение за потребителя.
    """

    def __init__(
        self,
        books: BookRepository,
        copies: CopyRepository,
        readers: ReaderRepository,
        loans: LoanRepository,
        policy: Optional[LoanPolicy] = None,
    ) -> None:
        self.books = books
        self.copies = copies
        self.readers = readers
        self.loans = loans
        self.policy = policy or LoanPolicy()

    # --- Книги -------------------------------------------------------------

    def add_book(self, title: str, author: str, isbn: str = "",
                 year: Optional[int] = None, genre: str = "") -> Book:
        """Добавя заглавие (FR-05). ISBN, ако е въведен, трябва да е уникален."""
        book = Book(None, title, author, isbn, year, genre)
        self._ensure_isbn_free(book.isbn, except_id=None)
        return self.books.add(book)

    def get_book(self, book_id: int) -> Book:
        book = self.books.get(book_id)
        if book is None:
            raise NotFoundError(f"Няма книга с номер {book_id}.")
        return book

    def update_book(self, book_id: int, /, **changes) -> Book:
        """Редактира книга. Подават се само полетата, които се променят:
        title, author, isbn, year, genre."""
        book = self.get_book(book_id)
        self._ensure_known_fields(changes, _BOOK_FIELDS)
        updated = replace(book, **changes)  # валидира отново всички полета
        self._ensure_isbn_free(updated.isbn, except_id=book.id)
        self.books.update(updated)
        return updated

    def search_books(self, query: str = "") -> list[Book]:
        """Търсене по заглавие, автор или ISBN (FR-18, FR-19). Празно = всички."""
        return self.books.search(query or "")

    # --- Екземпляри --------------------------------------------------------

    def add_copy(self, book_id: int, inventory_number: str,
                 shelf: str = "", reference_only: bool = False) -> BookCopy:
        """Добавя екземпляр с уникален инвентарен номер (FR-06, FR-07)."""
        self.get_book(book_id)  # книгата трябва да съществува
        copy = BookCopy(inventory_number, book_id, CopyStatus.AVAILABLE, shelf, reference_only)
        existing = self.copies.get(copy.inventory_number)
        if existing is not None:
            owner = self.books.get(existing.book_id)
            title = f"„{owner.title}“" if owner else "друга книга"
            raise DuplicateError(
                "inventory_number",
                f"Инвентарен номер {copy.inventory_number} вече е даден на екземпляр от {title}.",
            )
        return self.copies.add(copy)

    def get_copy(self, inventory_number: str) -> BookCopy:
        number = v.clean_inventory_number(inventory_number)
        copy = self.copies.get(number)
        if copy is None:
            raise NotFoundError(f"Няма екземпляр с инвентарен номер {number}.")
        return copy

    def copies_of_book(self, book_id: int) -> list[BookCopy]:
        self.get_book(book_id)
        return self.copies.find_by_book(book_id)

    def update_copy(self, inventory_number: str, /, **changes) -> BookCopy:
        """Редактира рафта или признака „само в библиотеката“.
        Инвентарният номер не се променя."""
        copy = self.get_copy(inventory_number)
        self._ensure_known_fields(changes, _COPY_FIELDS)
        updated = replace(copy, **changes)
        self.copies.update(updated)
        return updated

    def write_off_copy(self, inventory_number: str) -> BookCopy:
        """Отписва екземпляр (FR-09). Историята му се пази; зает не се отписва."""
        copy = self.get_copy(inventory_number)
        if copy.status is CopyStatus.LOANED:
            raise ValidationError(
                "status", "Екземплярът е зает. Първо трябва да бъде върнат, после отписан."
            )
        updated = replace(copy, status=CopyStatus.WRITTEN_OFF)
        self.copies.update(updated)
        return updated

    def available_copies(self, book_id: int) -> int:
        """Брой екземпляри, които могат да се заемат в момента (FR-20)."""
        return sum(1 for c in self.copies_of_book(book_id) if c.is_available())

    def total_copies(self, book_id: int) -> int:
        """Брой екземпляри във фонда (без отписаните)."""
        return sum(1 for c in self.copies_of_book(book_id)
                   if c.status is not CopyStatus.WRITTEN_OFF)

    # --- Читатели ----------------------------------------------------------

    def register_reader(self, full_name: str, role: ReaderRole, class_name: str = "",
                        email: str = "", card_number: str = "") -> Reader:
        """Регистрира читател (FR-10).

        Читателският номер е уникален. Ако не е подаден, се издава следващият свободен.
        """
        reader = Reader(None, full_name, role, class_name, email, True, card_number)
        if reader.card_number:
            if self.readers.find_by_card_number(reader.card_number) is not None:
                raise DuplicateError(
                    "card_number", f"Читателски номер {reader.card_number} вече е издаден."
                )
        else:
            reader = replace(reader, card_number=self._next_card_number())
        self._ensure_email_free(reader.email, except_id=None)
        return self.readers.add(reader)

    def get_reader(self, reader_id: int) -> Reader:
        reader = self.readers.get(reader_id)
        if reader is None:
            raise NotFoundError(f"Няма читател с номер {reader_id}.")
        return reader

    def get_reader_by_card(self, card_number: str) -> Reader:
        number = v.clean_card_number(card_number)
        reader = self.readers.find_by_card_number(number) if number else None
        if reader is None:
            raise NotFoundError(f"Няма читател с читателски номер {number or '(празно)'}.")
        return reader

    def search_readers(self, query: str = "") -> list[Reader]:
        """Търсене по име, клас или читателски номер. Празно = всички."""
        return self.readers.search(query or "")

    def update_reader(self, reader_id: int, /, **changes) -> Reader:
        """Редактира читател: full_name, role, class_name, email.
        Читателският номер не се променя."""
        reader = self.get_reader(reader_id)
        self._ensure_known_fields(changes, _READER_FIELDS)
        updated = replace(reader, **changes)
        self._ensure_email_free(updated.email, except_id=reader.id)
        self.readers.update(updated)
        return updated

    def set_reader_active(self, reader_id: int, active: bool) -> Reader:
        """Деактивира или активира читател. Читатели не се изтриват (FR-11)."""
        updated = replace(self.get_reader(reader_id), active=active)
        self.readers.update(updated)
        return updated

    def loans_of_reader(self, reader_id: int) -> list[Loan]:
        """Активни заемания на читател – екран „Моите книги“ (FR-23). Задача #12."""
        raise NotImplementedError("Задача #12")

    # --- Заемане и връщане (следващ спринт) -------------------------------

    def lend_copy(self, reader_id: int, inventory_number: str, today: date) -> Loan:
        """Заема копие на читател (UC-01, FR-12, FR-13). Задачи #7 и #8.

        Проверява в този ред и при нарушение хвърля LoanRefusedError:
        BR-05 активен читател → BR-03 няма просрочени → BR-01 лимит →
        копието съществува → BR-06 не е само за четене → BR-04 налично.
        Срок: today + policy.loan_days(role) (BR-02).
        """
        raise NotImplementedError("Задачи #7, #8")

    def return_copy(self, inventory_number: str, today: date) -> Loan:
        """Приема върнато копие (UC-02, FR-15, BR-08). Задача #9."""
        raise NotImplementedError("Задача #9")

    def extend_loan(self, loan_id: int, today: date) -> Loan:
        """Удължава веднъж с policy.extension_days (BR-07). Задача #14."""
        raise NotImplementedError("Задача #14")

    def overdue_loans(self, today: date, class_name: Optional[str] = None) -> list[Loan]:
        """Просрочени заемания, най-старите първо (FR-21, FR-22). Задача #11."""
        raise NotImplementedError("Задача #11")

    # --- Помощни -----------------------------------------------------------

    @staticmethod
    def _ensure_known_fields(changes: dict, allowed: set) -> None:
        unknown = set(changes) - allowed
        if unknown:
            raise ValidationError(
                sorted(unknown)[0],
                "Тези полета не могат да се редактират: " + ", ".join(sorted(unknown)) + ".",
            )

    def _ensure_isbn_free(self, isbn: str, except_id: Optional[int]) -> None:
        other = self.books.find_by_isbn(isbn) if isbn else None
        if other is not None and other.id != except_id:
            raise DuplicateError(
                "isbn",
                f"Книга с ISBN {isbn} вече съществува: „{other.title}“. "
                "Ако имате още една бройка, добавете екземпляр към нея.",
            )

    def _ensure_email_free(self, email: str, except_id: Optional[int]) -> None:
        other = self.readers.find_by_email(email) if email else None
        if other is not None and other.id != except_id:
            raise DuplicateError(
                "email",
                f"Имейлът {email} вече се използва от {other.full_name} ({other.card_number}).",
            )

    def _next_card_number(self) -> str:
        number = len(self.readers.search("")) + 1
        while self.readers.find_by_card_number(f"R-{number:04d}") is not None:
            number += 1
        return f"R-{number:04d}"
