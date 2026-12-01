"""Модул „Книги“: книги и екземпляри през LibraryService."""

import unittest

from library.domain import CopyStatus, DuplicateError, NotFoundError, ValidationError
from tests.helpers import VALID_ISBN_10, VALID_ISBN_13, both_backends


class BookTests:
    # --- Създаване и преглед ---

    def test_add_book_assigns_id_and_cleans_data(self):
        book = self.add_book("  Под   игото ", " Иван Вазов ", isbn=VALID_ISBN_13, year="1894")
        self.assertIsNotNone(book.id)
        self.assertEqual((book.title, book.author), ("Под игото", "Иван Вазов"))
        self.assertEqual(book.isbn, "9783161484100")
        self.assertEqual(book.year, 1894)

    def test_get_book_returns_saved_book(self):
        book = self.add_book(genre="роман")
        self.assertEqual(self.service.get_book(book.id), book)

    def test_get_missing_book_raises_not_found(self):
        with self.assertRaises(NotFoundError) as caught:
            self.service.get_book(99)
        self.assertIn("99", caught.exception.message)

    def test_each_book_gets_its_own_id(self):
        first, second = self.add_book(), self.add_book("Чичовци")
        self.assertNotEqual(first.id, second.id)

    # --- Валидация ---

    def test_invalid_book_is_rejected_and_not_saved(self):
        cases = [
            dict(title="", author="Иван Вазов"),
            dict(title="Чичовци", author="  "),
            dict(title="Чичовци", author="Иван Вазов", year=3024),
            dict(title="Чичовци", author="Иван Вазов", isbn="123"),
        ]
        for data in cases:
            with self.subTest(data=data), self.assertRaises(ValidationError):
                self.service.add_book(**data)
        self.assertEqual(self.service.search_books(), [])

    def test_duplicate_isbn_rejected_even_with_different_formatting(self):
        self.add_book(isbn=VALID_ISBN_13)
        with self.assertRaises(DuplicateError) as caught:
            self.add_book("Друго заглавие", isbn="9783161484100")
        self.assertEqual(caught.exception.field, "isbn")
        self.assertIn("Под игото", caught.exception.message)
        self.assertEqual(len(self.service.search_books()), 1)

    def test_books_without_isbn_do_not_conflict(self):
        self.add_book("Чичовци")
        self.add_book("Немили-недраги")
        self.assertEqual(len(self.service.search_books()), 2)

    # --- Редактиране ---

    def test_update_book_changes_only_given_fields(self):
        book = self.add_book(year=1894)
        self.service.update_book(book.id, genre="роман", title="Под игото (ново издание)")
        saved = self.service.get_book(book.id)
        self.assertEqual(saved.title, "Под игото (ново издание)")
        self.assertEqual(saved.genre, "роман")
        self.assertEqual((saved.author, saved.year), ("Иван Вазов", 1894))

    def test_update_with_invalid_data_keeps_old_values(self):
        book = self.add_book()
        with self.assertRaises(ValidationError):
            self.service.update_book(book.id, title="")
        self.assertEqual(self.service.get_book(book.id).title, "Под игото")

    def test_update_cannot_take_another_books_isbn(self):
        self.add_book(isbn=VALID_ISBN_13)
        other = self.add_book("Чичовци", isbn=VALID_ISBN_10)
        with self.assertRaises(DuplicateError):
            self.service.update_book(other.id, isbn=VALID_ISBN_13)

    def test_update_can_keep_own_isbn(self):
        book = self.add_book(isbn=VALID_ISBN_13)
        self.service.update_book(book.id, isbn=VALID_ISBN_13, genre="роман")
        self.assertEqual(self.service.get_book(book.id).genre, "роман")

    def test_update_rejects_unknown_field_and_missing_book(self):
        book = self.add_book()
        with self.assertRaises(ValidationError):
            self.service.update_book(book.id, id=5)
        with self.assertRaises(NotFoundError):
            self.service.update_book(99, title="Нещо")

    # --- Търсене ---

    def test_search_is_partial_and_ignores_case_in_cyrillic(self):
        self.add_book()
        self.add_book("Тютюн", "Димитър Димов")
        self.assertEqual([b.title for b in self.service.search_books("ПОД ИГО")], ["Под игото"])
        self.assertEqual([b.title for b in self.service.search_books("димов")], ["Тютюн"])
        self.assertEqual(self.service.search_books("няма такава"), [])

    def test_search_without_query_lists_all_sorted_by_title(self):
        for title in ("Тютюн", "Бай Ганьо", "Под игото"):
            self.add_book(title)
        self.assertEqual([b.title for b in self.service.search_books()],
                         ["Бай Ганьо", "Под игото", "Тютюн"])


class CopyTests:
    def test_add_copy_is_available_and_number_is_normalized(self):
        book = self.add_book()
        copy = self.service.add_copy(book.id, "inv-0001", shelf="Б-3")
        self.assertEqual(copy.inventory_number, "INV-0001")
        self.assertIs(copy.status, CopyStatus.AVAILABLE)
        self.assertEqual(self.service.get_copy("Inv-0001").shelf, "Б-3")

    def test_duplicate_inventory_number_rejected_across_books(self):  # FR-07
        first, second = self.add_book(), self.add_book("Чичовци")
        self.service.add_copy(first.id, "INV-0001")
        with self.assertRaises(DuplicateError) as caught:
            self.service.add_copy(second.id, "inv-0001")
        self.assertEqual(caught.exception.field, "inventory_number")
        self.assertIn("Под игото", caught.exception.message)
        self.assertEqual(self.service.copies_of_book(second.id), [])

    def test_invalid_inventory_number_rejected(self):
        book = self.add_book()
        for bad in ("", "1", "INV-1", "ABC-0001"):
            with self.subTest(bad=bad), self.assertRaises(ValidationError):
                self.service.add_copy(book.id, bad)
        self.assertEqual(self.service.copies_of_book(book.id), [])

    def test_copy_needs_existing_book(self):
        with self.assertRaises(NotFoundError):
            self.service.add_copy(99, "INV-0001")

    def test_get_missing_copy_raises_not_found(self):
        with self.assertRaises(NotFoundError):
            self.service.get_copy("INV-9999")

    def test_copies_are_listed_in_order_and_counted(self):
        book = self.add_book()
        for number in ("INV-0003", "INV-0001", "INV-0002"):
            self.service.add_copy(book.id, number)
        numbers = [c.inventory_number for c in self.service.copies_of_book(book.id)]
        self.assertEqual(numbers, ["INV-0001", "INV-0002", "INV-0003"])
        self.assertEqual(self.service.available_copies(book.id), 3)

    def test_update_copy_shelf_and_reference_only(self):
        book = self.add_book()
        self.service.add_copy(book.id, "INV-0001")
        self.service.update_copy("INV-0001", shelf="Ч-1", reference_only=True)
        copy = self.service.get_copy("INV-0001")
        self.assertEqual(copy.shelf, "Ч-1")
        self.assertTrue(copy.reference_only)
        self.assertEqual(self.service.available_copies(book.id), 0)  # BR-06

    def test_inventory_number_cannot_be_edited(self):
        book = self.add_book()
        self.service.add_copy(book.id, "INV-0001")
        with self.assertRaises(ValidationError):
            self.service.update_copy("INV-0001", inventory_number="INV-0002")

    def test_written_off_copy_is_kept_but_not_counted(self):  # FR-09
        book = self.add_book()
        self.service.add_copy(book.id, "INV-0001")
        self.service.add_copy(book.id, "INV-0002")
        self.service.write_off_copy("INV-0002")
        self.assertIs(self.service.get_copy("INV-0002").status, CopyStatus.WRITTEN_OFF)
        self.assertEqual(self.service.available_copies(book.id), 1)
        self.assertEqual(self.service.total_copies(book.id), 1)
        self.assertEqual(len(self.service.copies_of_book(book.id)), 2)

    def test_written_off_number_cannot_be_reused(self):
        book = self.add_book()
        self.service.add_copy(book.id, "INV-0001")
        self.service.write_off_copy("INV-0001")
        with self.assertRaises(DuplicateError):
            self.service.add_copy(book.id, "INV-0001")


BookTestsMemory, BookTestsSqlite = both_backends(BookTests)
CopyTestsMemory, CopyTestsSqlite = both_backends(CopyTests)

if __name__ == "__main__":
    unittest.main()
