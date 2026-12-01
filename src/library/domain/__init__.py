"""Модел на данните. Не зависи от нищо друго в приложението."""

from library.domain.book import Book
from library.domain.book_copy import BookCopy
from library.domain.enums import CopyStatus, ReaderRole
from library.domain.errors import (
    DuplicateError,
    LibraryError,
    NotFoundError,
    ValidationError,
)
from library.domain.loan import Loan
from library.domain.reader import Reader

__all__ = [
    "Book", "BookCopy", "CopyStatus", "Loan", "Reader", "ReaderRole",
    "LibraryError", "ValidationError", "DuplicateError", "NotFoundError",
]
