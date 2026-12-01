"""Трайно съхранение във файл и конзолният интерфейс."""

import os
import sqlite3
import tempfile
import unittest
from datetime import date

from library.app import build_service
from library.domain import DuplicateError, Loan, ReaderRole
from library.repositories.sqlite import SqliteCopyRepository, SqliteLoanRepository, connect
from library.domain import BookCopy
from library.ui.console import ConsoleApp
from library.ui.demo import run_demo


class PersistenceTests(unittest.TestCase):
    def test_data_survives_restart(self):
        with tempfile.TemporaryDirectory() as folder:
            path = os.path.join(folder, "library.db")
            first = build_service(path)
            book = first.add_book("Под игото", "Иван Вазов")
            first.add_copy(book.id, "INV-0001", shelf="Б-3")
            first.register_reader("Мария Иванова", ReaderRole.STUDENT, "8А")
            first.books._conn.close()

            second = build_service(path)  # „рестарт“ на програмата
            self.assertEqual(second.search_books()[0].title, "Под игото")
            self.assertEqual(second.get_copy("INV-0001").shelf, "Б-3")
            self.assertEqual(second.get_reader_by_card("R-0001").class_name, "8А")
            self.assertEqual(
                second.register_reader("Иван Петров", ReaderRole.STUDENT, "7Б").card_number,
                "R-0002",
            )
            second.books._conn.close()

    def test_database_itself_refuses_duplicate_inventory_number(self):
        """Втора защита: дори да се заобиколи услугата, базата отказва."""
        service = build_service(":memory:")
        book = service.add_book("Под игото", "Иван Вазов")
        repo: SqliteCopyRepository = service.copies
        repo.add(BookCopy("INV-0001", book.id))
        with self.assertRaises(DuplicateError):
            repo.add(BookCopy("INV-0001", book.id))

    def test_loan_repository_round_trip(self):
        service = build_service(":memory:")
        book = service.add_book("Под игото", "Иван Вазов")
        service.add_copy(book.id, "INV-0001")
        reader = service.register_reader("Мария Иванова", ReaderRole.STUDENT, "8А")
        loans: SqliteLoanRepository = service.loans
        loan = loans.add(Loan(None, "INV-0001", reader.id, date(2026, 11, 12), date(2026, 11, 26)))
        self.assertEqual(loans.find_active_by_copy("INV-0001"), loan)
        loan.returned_on = date(2026, 11, 20)
        loans.update(loan)
        self.assertEqual(loans.find_active_by_reader(reader.id), [])

    def test_connect_creates_schema_once(self):
        conn = connect(":memory:")
        tables = {row[0] for row in conn.execute(
            "SELECT name FROM sqlite_master WHERE type = 'table'")}
        self.assertTrue({"books", "copies", "readers", "loans"} <= tables)
        self.assertIsInstance(conn, sqlite3.Connection)


class ConsoleTests(unittest.TestCase):
    def run_console(self, answers):
        service = build_service()
        output = []
        feed = iter(answers)
        app = ConsoleApp(service, input_fn=lambda prompt: next(feed),
                         print_fn=lambda *parts: output.append(" ".join(str(p) for p in parts)))
        app.run()
        return service, "\n".join(output)

    def test_add_book_copy_and_reader_through_menus(self):
        service, text = self.run_console([
            "1",                                           # Книги
            "1", "Под игото", "Иван Вазов", "", "1894", "роман",   # добави книга
            "5", "1", "inv-0001", "Б-3", "н",              # добави екземпляр
            "3", "1",                                      # преглед
            "0",
            "2",                                           # Читатели
            "1", "Мария Иванова", "1", "8а", "",           # регистрирай
            "0", "0",
        ])
        self.assertEqual(service.get_copy("INV-0001").shelf, "Б-3")
        self.assertEqual(service.get_reader_by_card("R-0001").class_name, "8А")
        self.assertIn("INV-0001 · налично · рафт Б-3", text)
        self.assertIn("читателски номер R-0001", text)

    def test_errors_are_shown_as_friendly_messages_and_menu_continues(self):
        service, text = self.run_console([
            "1",
            "1", "", "Иван Вазов", "", "", "",             # книга без заглавие
            "1", "Под игото", "Иван Вазов", "", "", "",    # валидна
            "5", "1", "INV-0001", "", "",
            "5", "1", "INV-0001", "", "",                  # дублиран номер
            "9",                                           # невалиден избор
            "0", "0",
        ])
        self.assertIn("Грешка: Заглавието е задължително.", text)
        self.assertIn("Грешка: Инвентарен номер INV-0001 вече е даден", text)
        self.assertIn("Въведете число от 0 до 7.", text)
        self.assertNotIn("Traceback", text)
        self.assertEqual(len(service.copies_of_book(1)), 1)

    def test_edit_keeps_values_on_enter(self):
        service, _ = self.run_console([
            "1",
            "1", "Под игото", "Иван Вазов", "", "1894", "",
            "4", "1", "", "", "", "", "роман",             # сменя само жанра
            "0", "0",
        ])
        book = service.get_book(1)
        self.assertEqual((book.title, book.year, book.genre), ("Под игото", 1894, "роман"))

    def test_demo_runs_and_every_bad_case_is_refused(self):
        lines = []
        run_demo(print_fn=lines.append)
        text = "\n".join(lines)
        self.assertNotIn("!!", text)
        self.assertEqual(text.count("✗"), 13)


if __name__ == "__main__":
    unittest.main()
