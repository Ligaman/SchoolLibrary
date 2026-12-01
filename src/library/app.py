"""Сглобяване на приложението: кое хранилище се подава на услугата."""

from typing import Optional

from library.repositories.memory import (
    InMemoryBookRepository,
    InMemoryCopyRepository,
    InMemoryLoanRepository,
    InMemoryReaderRepository,
)
from library.repositories.sqlite import (
    SqliteBookRepository,
    SqliteCopyRepository,
    SqliteLoanRepository,
    SqliteReaderRepository,
    connect,
)
from library.services import LibraryService


def build_service(db_path: Optional[str] = None) -> LibraryService:
    """Без път – данните са само в паметта. С път – пазят се в SQLite файл."""
    if db_path is None:
        return LibraryService(
            InMemoryBookRepository(), InMemoryCopyRepository(),
            InMemoryReaderRepository(), InMemoryLoanRepository(),
        )
    conn = connect(db_path)
    return LibraryService(
        SqliteBookRepository(conn), SqliteCopyRepository(conn),
        SqliteReaderRepository(conn), SqliteLoanRepository(conn),
    )
