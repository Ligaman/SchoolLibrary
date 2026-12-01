"""Хранилища в паметта – за тестове и демонстрации.

Данните изчезват при спиране на програмата. Трайното хранилище е в sqlite.py.
"""

from dataclasses import replace
from typing import Optional

from library.domain import Book, BookCopy, DuplicateError, Loan, Reader
from library.repositories.base import (
    BookRepository,
    CopyRepository,
    LoanRepository,
    ReaderRepository,
)


class InMemoryBookRepository(BookRepository):
    def __init__(self) -> None:
        self._items: dict[int, Book] = {}
        self._next_id = 1

    def add(self, book: Book) -> Book:
        saved = replace(book, id=self._next_id)
        self._items[saved.id] = saved
        self._next_id += 1
        return replace(saved)

    def get(self, book_id: int) -> Optional[Book]:
        found = self._items.get(book_id)
        return replace(found) if found else None

    def update(self, book: Book) -> None:
        self._items[book.id] = replace(book)

    def find_by_isbn(self, isbn: str) -> Optional[Book]:
        for book in self._items.values():
            if isbn and book.isbn == isbn:
                return replace(book)
        return None

    def search(self, query: str) -> list[Book]:
        q = query.strip().lower()
        found = [
            replace(b) for b in self._items.values()
            if q in f"{b.title} {b.author} {b.isbn}".lower()
        ]
        return sorted(found, key=lambda b: (b.title.lower(), b.id))


class InMemoryCopyRepository(CopyRepository):
    def __init__(self) -> None:
        self._items: dict[str, BookCopy] = {}

    def add(self, copy: BookCopy) -> BookCopy:
        if copy.inventory_number in self._items:
            raise DuplicateError(
                "inventory_number",
                f"Инвентарен номер {copy.inventory_number} вече съществува.",
            )
        self._items[copy.inventory_number] = replace(copy)
        return replace(copy)

    def get(self, inventory_number: str) -> Optional[BookCopy]:
        found = self._items.get(inventory_number)
        return replace(found) if found else None

    def update(self, copy: BookCopy) -> None:
        self._items[copy.inventory_number] = replace(copy)

    def find_by_book(self, book_id: int) -> list[BookCopy]:
        found = [replace(c) for c in self._items.values() if c.book_id == book_id]
        return sorted(found, key=lambda c: c.inventory_number)


class InMemoryReaderRepository(ReaderRepository):
    def __init__(self) -> None:
        self._items: dict[int, Reader] = {}
        self._next_id = 1

    def add(self, reader: Reader) -> Reader:
        saved = replace(reader, id=self._next_id)
        self._items[saved.id] = saved
        self._next_id += 1
        return replace(saved)

    def get(self, reader_id: int) -> Optional[Reader]:
        found = self._items.get(reader_id)
        return replace(found) if found else None

    def update(self, reader: Reader) -> None:
        self._items[reader.id] = replace(reader)

    def find_by_card_number(self, card_number: str) -> Optional[Reader]:
        for reader in self._items.values():
            if card_number and reader.card_number == card_number:
                return replace(reader)
        return None

    def find_by_email(self, email: str) -> Optional[Reader]:
        for reader in self._items.values():
            if email and reader.email == email:
                return replace(reader)
        return None

    def search(self, query: str) -> list[Reader]:
        q = query.strip().lower()
        found = [
            replace(r) for r in self._items.values()
            if q in f"{r.full_name} {r.class_name} {r.card_number}".lower()
        ]
        return sorted(found, key=lambda r: (r.full_name.lower(), r.id))


class InMemoryLoanRepository(LoanRepository):
    def __init__(self) -> None:
        self._items: dict[int, Loan] = {}
        self._next_id = 1

    def add(self, loan: Loan) -> Loan:
        saved = replace(loan, id=self._next_id)
        self._items[saved.id] = saved
        self._next_id += 1
        return replace(saved)

    def get(self, loan_id: int) -> Optional[Loan]:
        found = self._items.get(loan_id)
        return replace(found) if found else None

    def update(self, loan: Loan) -> None:
        self._items[loan.id] = replace(loan)

    def find_active_by_reader(self, reader_id: int) -> list[Loan]:
        return [replace(l) for l in self._items.values()
                if l.reader_id == reader_id and l.is_active()]

    def find_active_by_copy(self, inventory_number: str) -> Optional[Loan]:
        for loan in self._items.values():
            if loan.inventory_number == inventory_number and loan.is_active():
                return replace(loan)
        return None

    def find_all_active(self) -> list[Loan]:
        return [replace(l) for l in self._items.values() if l.is_active()]
