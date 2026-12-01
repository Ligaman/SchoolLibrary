"""Правила за валидност на данните – на едно място.

Всяка функция връща почистената стойност или хвърля ValidationError
със съобщение, което може да се покаже директно на потребителя.
"""

import re
from datetime import date
from typing import Optional

from library.domain.errors import ValidationError

MAX_TEXT = 200
MIN_YEAR = 1450  # преди това няма печатни книги

_INVENTORY = re.compile(r"^INV-\d{4,6}$")
_CARD = re.compile(r"^R-\d{4,6}$")
_CLASS = re.compile(r"^(1[0-2]|[1-9])\s*([А-Яа-я])$")
_EMAIL = re.compile(r"^[^@\s]+@[^@\s]+\.[^@\s]+$")


def _clean(value) -> str:
    """Маха излишните интервали в началото, края и между думите."""
    return " ".join(str(value or "").split())


def clean_title(value) -> str:
    text = _clean(value)
    if not text:
        raise ValidationError("title", "Заглавието е задължително.")
    if len(text) > MAX_TEXT:
        raise ValidationError("title", f"Заглавието е твърде дълго (до {MAX_TEXT} знака).")
    return text


def clean_author(value) -> str:
    text = _clean(value)
    if not text:
        raise ValidationError("author", "Авторът е задължителен.")
    if len(text) > MAX_TEXT:
        raise ValidationError("author", f"Името на автора е твърде дълго (до {MAX_TEXT} знака).")
    return text


def clean_optional_text(value, field: str, label: str, max_len: int = 100) -> str:
    text = _clean(value)
    if len(text) > max_len:
        raise ValidationError(field, f"{label}: най-много {max_len} знака.")
    return text


def clean_year(value) -> Optional[int]:
    if value is None or value == "":
        return None
    try:
        year = int(value)
    except (TypeError, ValueError):
        raise ValidationError("year", "Годината трябва да е число, напр. 1998.") from None
    this_year = date.today().year
    if not MIN_YEAR <= year <= this_year:
        raise ValidationError("year", f"Годината трябва да е между {MIN_YEAR} и {this_year}.")
    return year


def clean_isbn(value) -> str:
    """Приема ISBN-10 или ISBN-13, с или без тирета. Връща само цифрите."""
    raw = _clean(value)
    if not raw:
        return ""
    digits = raw.replace("-", "").replace(" ", "").upper()
    if len(digits) == 10 and digits[:9].isdigit() and (digits[9].isdigit() or digits[9] == "X"):
        total = sum((10 - i) * (10 if ch == "X" else int(ch)) for i, ch in enumerate(digits))
        valid = total % 11 == 0
    elif len(digits) == 13 and digits.isdigit():
        total = sum(int(ch) * (1 if i % 2 == 0 else 3) for i, ch in enumerate(digits))
        valid = total % 10 == 0
    else:
        raise ValidationError("isbn", "ISBN трябва да има 10 или 13 цифри.")
    if not valid:
        raise ValidationError("isbn", "ISBN е невалиден – проверете дали цифрите са въведени правилно.")
    return digits


def clean_inventory_number(value) -> str:
    text = _clean(value).upper()
    if not text:
        raise ValidationError("inventory_number", "Инвентарният номер е задължителен.")
    if not _INVENTORY.match(text):
        raise ValidationError(
            "inventory_number",
            "Инвентарният номер трябва да е във формат INV-0001 (INV-, после 4 до 6 цифри).",
        )
    return text


def clean_card_number(value) -> str:
    text = _clean(value).upper()
    if not text:
        return ""
    if not _CARD.match(text):
        raise ValidationError(
            "card_number",
            "Читателският номер трябва да е във формат R-0001 (R-, после 4 до 6 цифри).",
        )
    return text


def clean_full_name(value) -> str:
    text = _clean(value)
    if not text:
        raise ValidationError("full_name", "Името е задължително.")
    if len(text) > MAX_TEXT:
        raise ValidationError("full_name", f"Името е твърде дълго (до {MAX_TEXT} знака).")
    if not all(ch.isalpha() or ch in " -'" for ch in text):
        raise ValidationError("full_name", "Името може да съдържа само букви, интервал и тире.")
    if len(text.split()) < 2:
        raise ValidationError("full_name", "Въведете име и фамилия.")
    return text


def clean_class_name(value) -> str:
    """„8а“ → „8А“. Клас от 1 до 12 и една буква на кирилица."""
    text = _clean(value)
    if not text:
        return ""
    match = _CLASS.match(text)
    if not match:
        raise ValidationError(
            "class_name",
            "Класът трябва да е като 8А – число от 1 до 12 и буква на кирилица.",
        )
    return f"{match.group(1)}{match.group(2).upper()}"


def clean_email(value) -> str:
    text = _clean(value).lower()
    if not text:
        return ""
    if len(text) > MAX_TEXT or not _EMAIL.match(text):
        raise ValidationError("email", "Имейлът е невалиден. Пример: ime@uchilishte.bg")
    return text
