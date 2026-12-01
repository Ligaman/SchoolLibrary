"""Достъп до данните. Услугата зависи само от интерфейсите в base.py."""

from library.repositories.base import (
    BookRepository,
    CopyRepository,
    LoanRepository,
    ReaderRepository,
)

__all__ = ["BookRepository", "CopyRepository", "LoanRepository", "ReaderRepository"]
