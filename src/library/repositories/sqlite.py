"""Трайни хранилища в SQLite файл (вграден в Python, без сървър).

Уникалността е защитена и в базата (PRIMARY KEY / UNIQUE), така че дори
при грешка в кода не могат да се запишат два еднакви инвентарни номера.
"""

import sqlite3
from datetime import date
from typing import Optional

from library.domain import (
    Book, BookCopy, CopyStatus, DuplicateError, Loan, Reader, ReaderRole,
)
from library.repositories.base import (
    BookRepository,
    CopyRepository,
    LoanRepository,
    ReaderRepository,
)

_SCHEMA = """
CREATE TABLE IF NOT EXISTS books (
    id      INTEGER PRIMARY KEY AUTOINCREMENT,
    title   TEXT NOT NULL,
    author  TEXT NOT NULL,
    isbn    TEXT NOT NULL DEFAULT '',
    year    INTEGER,
    genre   TEXT NOT NULL DEFAULT ''
);
CREATE UNIQUE INDEX IF NOT EXISTS books_isbn_unique ON books(isbn) WHERE isbn <> '';

CREATE TABLE IF NOT EXISTS copies (
    inventory_number TEXT PRIMARY KEY,
    book_id          INTEGER NOT NULL REFERENCES books(id),
    status           TEXT NOT NULL,
    shelf            TEXT NOT NULL DEFAULT '',
    reference_only   INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS readers (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    card_number TEXT NOT NULL DEFAULT '',
    full_name   TEXT NOT NULL,
    role        TEXT NOT NULL,
    class_name  TEXT NOT NULL DEFAULT '',
    email       TEXT NOT NULL DEFAULT '',
    active      INTEGER NOT NULL DEFAULT 1
);
CREATE UNIQUE INDEX IF NOT EXISTS readers_card_unique ON readers(card_number) WHERE card_number <> '';
CREATE UNIQUE INDEX IF NOT EXISTS readers_email_unique ON readers(email) WHERE email <> '';

CREATE TABLE IF NOT EXISTS loans (
    id               INTEGER PRIMARY KEY AUTOINCREMENT,
    inventory_number TEXT NOT NULL REFERENCES copies(inventory_number),
    reader_id        INTEGER NOT NULL REFERENCES readers(id),
    loaned_on        TEXT NOT NULL,
    due_on           TEXT NOT NULL,
    returned_on      TEXT,
    extended         INTEGER NOT NULL DEFAULT 0
);
"""


def connect(path: str) -> sqlite3.Connection:
    """Отваря (или създава) базата и подготвя таблиците.

    `path` е път до файл, или ":memory:" за временна база в паметта.
    """
    conn = sqlite3.connect(path)
    conn.row_factory = sqlite3.Row
    conn.execute("PRAGMA foreign_keys = ON")
    # Вграденият LOWER на SQLite не работи с кирилица – ползваме този на Python.
    conn.create_function("PYLOWER", 1, lambda s: (s or "").lower(), deterministic=True)
    conn.executescript(_SCHEMA)
    conn.commit()
    return conn


def _duplicate(error: sqlite3.IntegrityError) -> DuplicateError:
    text = str(error)
    if "inventory_number" in text:
        return DuplicateError("inventory_number", "Този инвентарен номер вече съществува.")
    if "card_number" in text:
        return DuplicateError("card_number", "Този читателски номер вече съществува.")
    if "email" in text:
        return DuplicateError("email", "Този имейл вече се използва от друг читател.")
    if "isbn" in text:
        return DuplicateError("isbn", "Книга с този ISBN вече съществува.")
    return DuplicateError("", "Записът вече съществува или сочи към липсващи данни.")


class SqliteBookRepository(BookRepository):
    def __init__(self, conn: sqlite3.Connection) -> None:
        self._conn = conn

    @staticmethod
    def _to_book(row: sqlite3.Row) -> Book:
        return Book(row["id"], row["title"], row["author"], row["isbn"], row["year"], row["genre"])

    def add(self, book: Book) -> Book:
        try:
            with self._conn:
                cur = self._conn.execute(
                    "INSERT INTO books (title, author, isbn, year, genre) VALUES (?, ?, ?, ?, ?)",
                    (book.title, book.author, book.isbn, book.year, book.genre),
                )
        except sqlite3.IntegrityError as error:
            raise _duplicate(error) from None
        return self.get(cur.lastrowid)

    def get(self, book_id: int) -> Optional[Book]:
        row = self._conn.execute("SELECT * FROM books WHERE id = ?", (book_id,)).fetchone()
        return self._to_book(row) if row else None

    def update(self, book: Book) -> None:
        try:
            with self._conn:
                self._conn.execute(
                    "UPDATE books SET title = ?, author = ?, isbn = ?, year = ?, genre = ? WHERE id = ?",
                    (book.title, book.author, book.isbn, book.year, book.genre, book.id),
                )
        except sqlite3.IntegrityError as error:
            raise _duplicate(error) from None

    def find_by_isbn(self, isbn: str) -> Optional[Book]:
        if not isbn:
            return None
        row = self._conn.execute("SELECT * FROM books WHERE isbn = ?", (isbn,)).fetchone()
        return self._to_book(row) if row else None

    def search(self, query: str) -> list[Book]:
        rows = self._conn.execute(
            "SELECT * FROM books "
            "WHERE instr(PYLOWER(title || ' ' || author || ' ' || isbn), ?) > 0 "
            "ORDER BY PYLOWER(title), id",
            (query.strip().lower(),),
        ).fetchall()
        return [self._to_book(r) for r in rows]


class SqliteCopyRepository(CopyRepository):
    def __init__(self, conn: sqlite3.Connection) -> None:
        self._conn = conn

    @staticmethod
    def _to_copy(row: sqlite3.Row) -> BookCopy:
        return BookCopy(
            row["inventory_number"], row["book_id"], CopyStatus[row["status"]],
            row["shelf"], bool(row["reference_only"]),
        )

    def add(self, copy: BookCopy) -> BookCopy:
        try:
            with self._conn:
                self._conn.execute(
                    "INSERT INTO copies (inventory_number, book_id, status, shelf, reference_only) "
                    "VALUES (?, ?, ?, ?, ?)",
                    (copy.inventory_number, copy.book_id, copy.status.name,
                     copy.shelf, int(copy.reference_only)),
                )
        except sqlite3.IntegrityError as error:
            raise _duplicate(error) from None
        return self.get(copy.inventory_number)

    def get(self, inventory_number: str) -> Optional[BookCopy]:
        row = self._conn.execute(
            "SELECT * FROM copies WHERE inventory_number = ?", (inventory_number,)
        ).fetchone()
        return self._to_copy(row) if row else None

    def update(self, copy: BookCopy) -> None:
        with self._conn:
            self._conn.execute(
                "UPDATE copies SET status = ?, shelf = ?, reference_only = ? WHERE inventory_number = ?",
                (copy.status.name, copy.shelf, int(copy.reference_only), copy.inventory_number),
            )

    def find_by_book(self, book_id: int) -> list[BookCopy]:
        rows = self._conn.execute(
            "SELECT * FROM copies WHERE book_id = ? ORDER BY inventory_number", (book_id,)
        ).fetchall()
        return [self._to_copy(r) for r in rows]


class SqliteReaderRepository(ReaderRepository):
    def __init__(self, conn: sqlite3.Connection) -> None:
        self._conn = conn

    @staticmethod
    def _to_reader(row: sqlite3.Row) -> Reader:
        return Reader(
            row["id"], row["full_name"], ReaderRole[row["role"]], row["class_name"],
            row["email"], bool(row["active"]), row["card_number"],
        )

    def add(self, reader: Reader) -> Reader:
        try:
            with self._conn:
                cur = self._conn.execute(
                    "INSERT INTO readers (card_number, full_name, role, class_name, email, active) "
                    "VALUES (?, ?, ?, ?, ?, ?)",
                    (reader.card_number, reader.full_name, reader.role.name,
                     reader.class_name, reader.email, int(reader.active)),
                )
        except sqlite3.IntegrityError as error:
            raise _duplicate(error) from None
        return self.get(cur.lastrowid)

    def get(self, reader_id: int) -> Optional[Reader]:
        row = self._conn.execute("SELECT * FROM readers WHERE id = ?", (reader_id,)).fetchone()
        return self._to_reader(row) if row else None

    def update(self, reader: Reader) -> None:
        try:
            with self._conn:
                self._conn.execute(
                    "UPDATE readers SET card_number = ?, full_name = ?, role = ?, class_name = ?, "
                    "email = ?, active = ? WHERE id = ?",
                    (reader.card_number, reader.full_name, reader.role.name, reader.class_name,
                     reader.email, int(reader.active), reader.id),
                )
        except sqlite3.IntegrityError as error:
            raise _duplicate(error) from None

    def find_by_card_number(self, card_number: str) -> Optional[Reader]:
        if not card_number:
            return None
        row = self._conn.execute(
            "SELECT * FROM readers WHERE card_number = ?", (card_number,)
        ).fetchone()
        return self._to_reader(row) if row else None

    def find_by_email(self, email: str) -> Optional[Reader]:
        if not email:
            return None
        row = self._conn.execute("SELECT * FROM readers WHERE email = ?", (email,)).fetchone()
        return self._to_reader(row) if row else None

    def search(self, query: str) -> list[Reader]:
        rows = self._conn.execute(
            "SELECT * FROM readers "
            "WHERE instr(PYLOWER(full_name || ' ' || class_name || ' ' || card_number), ?) > 0 "
            "ORDER BY PYLOWER(full_name), id",
            (query.strip().lower(),),
        ).fetchall()
        return [self._to_reader(r) for r in rows]


class SqliteLoanRepository(LoanRepository):
    """Подготвено за спринта със заемане и връщане."""

    def __init__(self, conn: sqlite3.Connection) -> None:
        self._conn = conn

    @staticmethod
    def _to_loan(row: sqlite3.Row) -> Loan:
        returned = date.fromisoformat(row["returned_on"]) if row["returned_on"] else None
        return Loan(
            row["id"], row["inventory_number"], row["reader_id"],
            date.fromisoformat(row["loaned_on"]), date.fromisoformat(row["due_on"]),
            returned, bool(row["extended"]),
        )

    def add(self, loan: Loan) -> Loan:
        with self._conn:
            cur = self._conn.execute(
                "INSERT INTO loans (inventory_number, reader_id, loaned_on, due_on, returned_on, extended) "
                "VALUES (?, ?, ?, ?, ?, ?)",
                (loan.inventory_number, loan.reader_id, loan.loaned_on.isoformat(),
                 loan.due_on.isoformat(),
                 loan.returned_on.isoformat() if loan.returned_on else None, int(loan.extended)),
            )
        return self.get(cur.lastrowid)

    def get(self, loan_id: int) -> Optional[Loan]:
        row = self._conn.execute("SELECT * FROM loans WHERE id = ?", (loan_id,)).fetchone()
        return self._to_loan(row) if row else None

    def update(self, loan: Loan) -> None:
        with self._conn:
            self._conn.execute(
                "UPDATE loans SET due_on = ?, returned_on = ?, extended = ? WHERE id = ?",
                (loan.due_on.isoformat(),
                 loan.returned_on.isoformat() if loan.returned_on else None,
                 int(loan.extended), loan.id),
            )

    def find_active_by_reader(self, reader_id: int) -> list[Loan]:
        rows = self._conn.execute(
            "SELECT * FROM loans WHERE reader_id = ? AND returned_on IS NULL ORDER BY due_on",
            (reader_id,),
        ).fetchall()
        return [self._to_loan(r) for r in rows]

    def find_active_by_copy(self, inventory_number: str) -> Optional[Loan]:
        row = self._conn.execute(
            "SELECT * FROM loans WHERE inventory_number = ? AND returned_on IS NULL",
            (inventory_number,),
        ).fetchone()
        return self._to_loan(row) if row else None

    def find_all_active(self) -> list[Loan]:
        rows = self._conn.execute(
            "SELECT * FROM loans WHERE returned_on IS NULL ORDER BY due_on"
        ).fetchall()
        return [self._to_loan(r) for r in rows]
