"""Допустими стойности за статус на копие и роля на потребител."""

from enum import Enum


class CopyStatus(Enum):
    """Статус на физическо копие (FR-08)."""

    AVAILABLE = "налично"
    LOANED = "заето"
    LOST = "изгубено"
    WRITTEN_OFF = "отписано"


class ReaderRole(Enum):
    """Роля на потребителя (FR-02)."""

    STUDENT = "ученик"
    TEACHER = "учител"
    LIBRARIAN = "библиотекар"
