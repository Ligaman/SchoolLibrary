"""Проверки, че скелетът е свързан правилно.

Стартиране от корена на проекта:  python -m unittest discover -s tests -t .
"""

import sys
import unittest
from datetime import date
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))

from library.domain import Book, BookCopy, CopyStatus, Loan, Reader, ReaderRole  # noqa: E402
from library.repositories.memory import (  # noqa: E402
    InMemoryBookRepository,
    InMemoryCopyRepository,
    InMemoryLoanRepository,
    InMemoryReaderRepository,
)
from library.services import LibraryService, LoanPolicy  # noqa: E402


class DomainTests(unittest.TestCase):
    def test_book_requires_title(self):
        with self.assertRaises(ValueError):
            Book(id=None, title=" ", author="Иван Вазов")

    def test_student_requires_class(self):
        with self.assertRaises(ValueError):
            Reader(id=None, full_name="Мария Иванова", role=ReaderRole.STUDENT)

    def test_reference_only_copy_is_not_available(self):
        copy = BookCopy("INV-0001", book_id=1, reference_only=True)
        self.assertFalse(copy.is_available())

    def test_loan_overdue_from_day_after_due(self):  # BR-10
        loan = Loan(None, "INV-0112", 1, date(2026, 10, 24), date(2026, 11, 7))
        self.assertFalse(loan.is_overdue(date(2026, 11, 7)))
        self.assertTrue(loan.is_overdue(date(2026, 11, 8)))
        self.assertEqual(loan.days_overdue(date(2026, 11, 12)), 5)


class RepositoryTests(unittest.TestCase):
    def test_duplicate_inventory_number_rejected(self):  # FR-07
        repo = InMemoryCopyRepository()
        repo.add(BookCopy("INV-0457", book_id=1))
        with self.assertRaises(ValueError):
            repo.add(BookCopy("INV-0457", book_id=2))

    def test_book_search_is_case_insensitive_and_partial(self):  # FR-19
        repo = InMemoryBookRepository()
        repo.add(Book(None, "Под игото", "Иван Вазов"))
        self.assertEqual(len(repo.search("под иго")), 1)


class WiringTests(unittest.TestCase):
    def test_service_builds_with_in_memory_repositories(self):
        service = LibraryService(
            InMemoryBookRepository(), InMemoryCopyRepository(),
            InMemoryReaderRepository(), InMemoryLoanRepository(),
        )
        self.assertEqual(service.policy.max_loans(ReaderRole.STUDENT), 3)
        self.assertEqual(LoanPolicy().loan_days(ReaderRole.TEACHER), 30)
        self.assertIs(CopyStatus.AVAILABLE, BookCopy("X", 1).status)


if __name__ == "__main__":
    unittest.main()
