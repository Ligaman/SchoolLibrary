"""Общи помощници за тестовете.

Всеки тест на услугата се изпълнява два пъти – с хранилища в паметта и със
SQLite, за да е сигурно, че двете реализации се държат еднакво.
"""

from library.app import build_service
from library.domain import ReaderRole

VALID_ISBN_13 = "978-3-16-148410-0"
VALID_ISBN_10 = "0-306-40615-2"


class ServiceCase:
    """Наследява се заедно с unittest.TestCase; `backend` се задава в подкласа."""

    backend = "memory"

    def setUp(self):
        self.service = build_service(None if self.backend == "memory" else ":memory:")

    def add_book(self, title="Под игото", author="Иван Вазов", **extra):
        return self.service.add_book(title, author, **extra)

    def add_student(self, name="Мария Иванова", class_name="8А", **extra):
        return self.service.register_reader(name, ReaderRole.STUDENT, class_name, **extra)


def both_backends(mixin):
    """От един клас с тестове прави два: за паметта и за SQLite."""
    import unittest

    memory = type(mixin.__name__ + "Memory", (mixin, ServiceCase, unittest.TestCase),
                  {"backend": "memory"})
    sqlite = type(mixin.__name__ + "Sqlite", (mixin, ServiceCase, unittest.TestCase),
                  {"backend": "sqlite"})
    return memory, sqlite
