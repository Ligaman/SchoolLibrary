"""Проверки на модела и свързването на слоевете (от спринт 4)."""

import unittest
from datetime import date

from library.app import build_service
from library.domain import Book, BookCopy, CopyStatus, Loan, Reader, ReaderRole
from library.services import LoanPolicy


class DomainTests(unittest.TestCase):
    def test_book_requires_title(self):
        with self.assertRaises(ValueError):
            Book(id=None, title=" ", author="Иван Вазов")

    def test_student_requires_class(self):
        with self.assertRaises(ValueError):
            Reader(id=None, full_name="Мария Иванова", role=ReaderRole.STUDENT)

    def test_new_copy_is_available_unless_reference_only(self):
        self.assertIs(BookCopy("INV-0001", 1).status, CopyStatus.AVAILABLE)
        self.assertTrue(BookCopy("INV-0001", 1).is_available())
        self.assertFalse(BookCopy("INV-0001", 1, reference_only=True).is_available())

    def test_loan_overdue_from_day_after_due(self):  # BR-10
        loan = Loan(None, "INV-0112", 1, date(2026, 10, 24), date(2026, 11, 7))
        self.assertFalse(loan.is_overdue(date(2026, 11, 7)))
        self.assertTrue(loan.is_overdue(date(2026, 11, 8)))
        self.assertEqual(loan.days_overdue(date(2026, 11, 12)), 5)


class WiringTests(unittest.TestCase):
    def test_service_builds_with_default_policy(self):
        service = build_service()
        self.assertEqual(service.policy.max_loans(ReaderRole.STUDENT), 3)
        self.assertEqual(LoanPolicy().loan_days(ReaderRole.TEACHER), 30)

    def test_lending_is_not_implemented_yet(self):
        with self.assertRaises(NotImplementedError):
            build_service().lend_copy(1, "INV-0001", date(2026, 12, 1))


if __name__ == "__main__":
    unittest.main()
