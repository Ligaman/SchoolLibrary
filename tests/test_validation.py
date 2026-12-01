"""Правилата за валидност на отделните полета."""

import unittest

from library.domain import ValidationError
from library.domain import validation as v


class TextTests(unittest.TestCase):
    def test_title_is_trimmed_and_spaces_collapsed(self):
        self.assertEqual(v.clean_title("  Под   игото "), "Под игото")

    def test_empty_title_and_author_rejected(self):
        with self.assertRaises(ValidationError):
            v.clean_title("   ")
        with self.assertRaises(ValidationError):
            v.clean_author("")

    def test_too_long_title_rejected(self):
        with self.assertRaises(ValidationError):
            v.clean_title("а" * 201)


class YearTests(unittest.TestCase):
    def test_empty_year_is_allowed(self):
        self.assertIsNone(v.clean_year(""))
        self.assertIsNone(v.clean_year(None))

    def test_year_as_text_is_converted(self):
        self.assertEqual(v.clean_year("1894"), 1894)

    def test_bad_years_rejected(self):
        for bad in ("абв", 1200, 3024, "18.5"):
            with self.subTest(bad=bad), self.assertRaises(ValidationError):
                v.clean_year(bad)


class IsbnTests(unittest.TestCase):
    def test_valid_isbn13_and_isbn10_are_normalized(self):
        self.assertEqual(v.clean_isbn("978-3-16-148410-0"), "9783161484100")
        self.assertEqual(v.clean_isbn("0-306-40615-2"), "0306406152")
        self.assertEqual(v.clean_isbn("0-8044-2957-x"), "080442957X")

    def test_empty_isbn_is_allowed(self):
        self.assertEqual(v.clean_isbn(""), "")

    def test_wrong_length_or_check_digit_rejected(self):
        for bad in ("12345", "978-3-16-148410-1", "0-306-40615-3", "abcdefghij"):
            with self.subTest(bad=bad), self.assertRaises(ValidationError):
                v.clean_isbn(bad)


class IdentifierTests(unittest.TestCase):
    def test_inventory_number_is_uppercased(self):
        self.assertEqual(v.clean_inventory_number(" inv-0457 "), "INV-0457")

    def test_bad_inventory_numbers_rejected(self):
        for bad in ("", "457", "INV-12", "INV-ABCD", "ИНВ-0001", "INV-1234567"):
            with self.subTest(bad=bad), self.assertRaises(ValidationError):
                v.clean_inventory_number(bad)

    def test_card_number_format(self):
        self.assertEqual(v.clean_card_number("r-0001"), "R-0001")
        self.assertEqual(v.clean_card_number(""), "")
        with self.assertRaises(ValidationError):
            v.clean_card_number("0001")


class ReaderFieldTests(unittest.TestCase):
    def test_class_name_is_normalized(self):
        self.assertEqual(v.clean_class_name("8а"), "8А")
        self.assertEqual(v.clean_class_name("12 б"), "12Б")

    def test_bad_class_names_rejected(self):
        for bad in ("13А", "0А", "8", "А8", "8AB", "8A"):  # последното е латинско A
            with self.subTest(bad=bad), self.assertRaises(ValidationError):
                v.clean_class_name(bad)

    def test_full_name_needs_two_words_of_letters(self):
        self.assertEqual(v.clean_full_name(" Анна-Мария  Петрова "), "Анна-Мария Петрова")
        for bad in ("", "Мария", "Мария 123", "Иван@ Петров"):
            with self.subTest(bad=bad), self.assertRaises(ValidationError):
                v.clean_full_name(bad)

    def test_email_is_lowercased_and_checked(self):
        self.assertEqual(v.clean_email("Maria@Uchilishte.BG"), "maria@uchilishte.bg")
        self.assertEqual(v.clean_email(""), "")
        for bad in ("maria", "maria@", "@x.bg", "a b@x.bg", "maria@uchilishte"):
            with self.subTest(bad=bad), self.assertRaises(ValidationError):
                v.clean_email(bad)

    def test_error_carries_field_and_message(self):
        with self.assertRaises(ValidationError) as caught:
            v.clean_title("")
        self.assertEqual(caught.exception.field, "title")
        self.assertEqual(caught.exception.message, "Заглавието е задължително.")


if __name__ == "__main__":
    unittest.main()
