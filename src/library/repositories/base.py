"""Интерфейси (договори) на хранилищата.

Реализациите са в memory.py (за тестове) и по-късно в sqlite.py.
Тук няма бизнес правила – само четене и запис.
"""

from abc import ABC, abstractmethod
from typing import Optional

from library.domain import Book, BookCopy, Loan, Reader


class BookRepository(ABC):
    @abstractmethod
    def add(self, book: Book) -> Book: ...

    @abstractmethod
    def get(self, book_id: int) -> Optional[Book]: ...

    @abstractmethod
    def update(self, book: Book) -> None: ...

    @abstractmethod
    def search(self, query: str) -> list[Book]:
        """Търсене по заглавие, автор или ISBN, без значение от главни букви (FR-19)."""


class CopyRepository(ABC):
    @abstractmethod
    def add(self, copy: BookCopy) -> BookCopy:
        """Отказва дублиран инвентарен номер (FR-07)."""

    @abstractmethod
    def get(self, inventory_number: str) -> Optional[BookCopy]: ...

    @abstractmethod
    def update(self, copy: BookCopy) -> None: ...

    @abstractmethod
    def find_by_book(self, book_id: int) -> list[BookCopy]: ...


class ReaderRepository(ABC):
    @abstractmethod
    def add(self, reader: Reader) -> Reader: ...

    @abstractmethod
    def get(self, reader_id: int) -> Optional[Reader]: ...

    @abstractmethod
    def update(self, reader: Reader) -> None: ...

    @abstractmethod
    def search(self, query: str) -> list[Reader]:
        """Търсене по име или клас (UC-01, стъпка 3)."""


class LoanRepository(ABC):
    @abstractmethod
    def add(self, loan: Loan) -> Loan: ...

    @abstractmethod
    def get(self, loan_id: int) -> Optional[Loan]: ...

    @abstractmethod
    def update(self, loan: Loan) -> None: ...

    @abstractmethod
    def find_active_by_reader(self, reader_id: int) -> list[Loan]: ...

    @abstractmethod
    def find_active_by_copy(self, inventory_number: str) -> Optional[Loan]: ...

    @abstractmethod
    def find_all_active(self) -> list[Loan]: ...
