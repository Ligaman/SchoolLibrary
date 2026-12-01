"""Грешки при заемане и връщане, които услугата връща към интерфейса.

Общите грешки (ValidationError, DuplicateError, NotFoundError) са в domain/errors.py.
"""

from enum import Enum

from library.domain.errors import LibraryError


class RefusalCode(Enum):
    """Причини за отказ на заемане (FR-14, UC-01 алтернативи A1–A5)."""

    READER_NOT_FOUND = "Няма такъв читател."
    READER_INACTIVE = "Читателят е деактивиран."               # BR-05
    HAS_OVERDUE = "Читателят има просрочена книга."            # BR-03, A1
    LIMIT_REACHED = "Достигнат е лимитът на заети книги."      # BR-01, A2
    COPY_NOT_FOUND = "Няма копие с този номер."                # A3
    COPY_NOT_AVAILABLE = "Копието не е налично."               # BR-04, A4
    REFERENCE_ONLY = "Тази книга не се изнася."                # BR-06, A5
    NOT_LOANED = "Това копие не е заето."                      # UC-02, B2
    CANNOT_EXTEND = "Заемането не може да се удължи."          # BR-07


class LoanRefusedError(LibraryError):
    """Действието е отказано заради бизнес правило.

    Интерфейсът показва `message` на потребителя, а по `code` решава
    каква следваща стъпка да предложи (напр. бутон за връщане при HAS_OVERDUE).
    """

    def __init__(self, code: RefusalCode, details: str = "") -> None:
        self.code = code
        super().__init__(f"{code.value} {details}".strip())
