"""Хранилища в паметта – за скелета и автоматичните тестове.

Данните изчезват при спиране на програмата. Трайното хранилище (SQLite)
е задача #4 от backlog-а.
"""

from dataclasses import replace
from typing import Optional

from library.domain import Book, BookCopy, Loan, Reader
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
        return saved

    def get(self, book_id: int) -> Optional[Book]:
        return self._items.get(book_id)

    def update(self, book: Book) -> None:
        self._items[book.id] = book

    def search(self, query: str) -> list[Book]:
        q = query.strip().lower()
        return [
            b for b in self._items.values()
            if q in f"{b.title} {b.author} {b.isbn}".lower()
        ]


class InMemoryCopyRepository(CopyRepository):
    def __init__(self) -> None:
        self._items: dict[str, BookCopy] = {}

    def add(self, copy: BookCopy) -> BookCopy:
        if copy.inventory_number in self._items:
            raise ValueError(f"Инвентарен номер {copy.inventory_number} вече съществува.")
        self._items[copy.inventory_number] = copy
        return copy

    def get(self, inventory_number: str) -> Optional[BookCopy]:
        return self._items.get(inventory_number)

    def update(self, copy: BookCopy) -> None:
        self._items[copy.inventory_number] = copy

    def find_by_book(self, book_id: int) -> list[BookCopy]:
        return [c for c in self._items.values() if c.book_id == book_id]


class InMemoryReaderRepository(ReaderRepository):
    def __init__(self) -> None:
        self._items: dict[int, Reader] = {}
        self._next_id = 1

    def add(self, reader: Reader) -> Reader:
        saved = replace(reader, id=self._next_id)
        self._items[saved.id] = saved
        self._next_id += 1
        return saved

    def get(self, reader_id: int) -> Optional[Reader]:
        return self._items.get(reader_id)

    def update(self, reader: Reader) -> None:
        self._items[reader.id] = reader

    def search(self, query: str) -> list[Reader]:
        q = query.strip().lower()
        return [
            r for r in self._items.values()
            if q in f"{r.full_name} {r.class_name}".lower()
        ]


class InMemoryLoanRepository(LoanRepository):
    def __init__(self) -> None:
        self._items: dict[int, Loan] = {}
        self._next_id = 1

    def add(self, loan: Loan) -> Loan:
        saved = replace(loan, id=self._next_id)
        self._items[saved.id] = saved
        self._next_id += 1
        return saved

    def get(self, loan_id: int) -> Optional[Loan]:
        return self._items.get(loan_id)

    def update(self, loan: Loan) -> None:
        self._items[loan.id] = loan

    def find_active_by_reader(self, reader_id: int) -> list[Loan]:
        return [l for l in self._items.values() if l.reader_id == reader_id and l.is_active()]

    def find_active_by_copy(self, inventory_number: str) -> Optional[Loan]:
        for loan in self._items.values():
            if loan.inventory_number == inventory_number and loan.is_active():
                return loan
        return None

    def find_all_active(self) -> list[Loan]:
        return [l for l in self._items.values() if l.is_active()]
