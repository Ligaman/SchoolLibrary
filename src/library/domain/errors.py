"""Грешки с разбираеми съобщения за потребителя.

Интерфейсът хваща LibraryError и показва `message` – без технически детайли.
"""


class LibraryError(Exception):
    """Основа за всички очаквани грешки в приложението."""

    def __init__(self, message: str) -> None:
        self.message = message
        super().__init__(message)


class ValidationError(LibraryError, ValueError):
    """Невалидни данни в поле (напр. празно заглавие, грешен ISBN)."""

    def __init__(self, field: str, message: str) -> None:
        self.field = field
        super().__init__(message)


class DuplicateError(LibraryError, ValueError):
    """Стойност, която трябва да е уникална, вече съществува."""

    def __init__(self, field: str, message: str) -> None:
        self.field = field
        super().__init__(message)


class NotFoundError(LibraryError, LookupError):
    """Търсеният запис не съществува."""
