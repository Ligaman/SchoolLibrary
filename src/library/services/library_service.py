"""LibraryService – цялата бизнес логика на библиотеката.

Скелет: методите са с готови сигнатури и описание кое изискване изпълняват.
Всеки ще бъде реализиран в задачата от backlog-а, посочена в скоби.
"""

from datetime import date
from typing import Optional

from library.domain import Book, BookCopy, Loan, Reader, ReaderRole
from library.repositories.base import (
    BookRepository,
    CopyRepository,
    LoanRepository,
    ReaderRepository,
)
from library.services.policy import LoanPolicy


class LibraryService:
    """Единственият вход от интерфейса към логиката.

    Получава хранилищата отвън (dependency injection), за да може в тестовете
    да се ползват хранилища в паметта, а в системата – SQLite.
    Датата `today` се подава отвън, за да се тестват сроковете.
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

    # --- Каталог -----------------------------------------------------------

    def add_book(self, title: str, author: str, isbn: str = "",
                 year: Optional[int] = None, genre: str = "") -> Book:
        """Добавя заглавие (FR-05). Задача #4."""
        raise NotImplementedError("Задача #4")

    def add_copy(self, book_id: int, inventory_number: str,
                 shelf: str = "", reference_only: bool = False) -> BookCopy:
        """Добавя копие с уникален инвентарен номер (FR-06, FR-07). Задача #5."""
        raise NotImplementedError("Задача #5")

    def search_books(self, query: str) -> list[Book]:
        """Търсене по заглавие, автор, ISBN (FR-18, FR-19). Задача #10."""
        raise NotImplementedError("Задача #10")

    def available_copies(self, book_id: int) -> int:
        """Брой налични копия на заглавие (FR-20). Задача #10."""
        raise NotImplementedError("Задача #10")

    # --- Читатели ----------------------------------------------------------

    def register_reader(self, full_name: str, role: ReaderRole,
                        class_name: str = "", email: str = "") -> Reader:
        """Регистрира читател (FR-10). Задача #6."""
        raise NotImplementedError("Задача #6")

    def loans_of_reader(self, reader_id: int) -> list[Loan]:
        """Активни заемания на читател – екран „Моите книги“ (FR-23). Задача #12."""
        raise NotImplementedError("Задача #12")

    # --- Заемане и връщане ------------------------------------------------

    def lend_copy(self, reader_id: int, inventory_number: str, today: date) -> Loan:
        """Заема копие на читател (UC-01, FR-12, FR-13). Задачи #7 и #8.

        Проверява в този ред и при нарушение хвърля LoanRefusedError:
        BR-05 активен читател → BR-03 няма просрочени → BR-01 лимит →
        копието съществува → BR-06 не е само за четене → BR-04 налично.
        Срок: today + policy.loan_days(role) (BR-02).
        """
        raise NotImplementedError("Задачи #7, #8")

    def return_copy(self, inventory_number: str, today: date) -> Loan:
        """Приема върнато копие (UC-02, FR-15, BR-08). Задача #9.

        Записва returned_on = today и прави копието AVAILABLE.
        Ако копието не е заето – LoanRefusedError(NOT_LOANED).
        """
        raise NotImplementedError("Задача #9")

    def extend_loan(self, loan_id: int, today: date) -> Loan:
        """Удължава веднъж с policy.extension_days (BR-07). Задача #14."""
        raise NotImplementedError("Задача #14")

    # --- Просрочени --------------------------------------------------------

    def overdue_loans(self, today: date, class_name: Optional[str] = None) -> list[Loan]:
        """Просрочени заемания, най-старите първо, по желание за клас (FR-21, FR-22). Задача #11."""
        raise NotImplementedError("Задача #11")
