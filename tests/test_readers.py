"""Модул „Читатели“ през LibraryService."""

import unittest

from library.domain import DuplicateError, NotFoundError, ReaderRole, ValidationError
from tests.helpers import both_backends


class ReaderTests:
    # --- Регистриране и преглед ---

    def test_register_student_gets_card_number_and_clean_data(self):
        reader = self.add_student(" мария  Иванова ".title(), "8а", email="Maria@Uchilishte.bg")
        self.assertEqual(reader.card_number, "R-0001")
        self.assertEqual((reader.full_name, reader.class_name), ("Мария Иванова", "8А"))
        self.assertEqual(reader.email, "maria@uchilishte.bg")
        self.assertTrue(reader.active)

    def test_card_numbers_are_issued_in_sequence(self):
        numbers = [self.add_student(name).card_number
                   for name in ("Мария Иванова", "Иван Петров", "Ния Димова")]
        self.assertEqual(numbers, ["R-0001", "R-0002", "R-0003"])

    def test_auto_number_skips_numbers_already_taken(self):
        self.add_student(card_number="R-0002")
        second = self.add_student("Иван Петров")
        self.assertEqual(second.card_number, "R-0003")
        self.assertEqual(self.add_student("Ния Димова").card_number, "R-0004")

    def test_teacher_has_no_class(self):
        teacher = self.service.register_reader("Елена Стоянова", ReaderRole.TEACHER, "8А")
        self.assertEqual(teacher.class_name, "")

    def test_get_reader_by_id_and_by_card(self):
        reader = self.add_student()
        self.assertEqual(self.service.get_reader(reader.id), reader)
        self.assertEqual(self.service.get_reader_by_card("r-0001"), reader)

    def test_missing_reader_raises_not_found(self):
        with self.assertRaises(NotFoundError):
            self.service.get_reader(99)
        with self.assertRaises(NotFoundError):
            self.service.get_reader_by_card("R-0099")

    # --- Валидация и дублиране ---

    def test_invalid_reader_is_rejected_and_not_saved(self):
        cases = [
            ("", ReaderRole.STUDENT, "8А", ""),
            ("Мария", ReaderRole.STUDENT, "8А", ""),
            ("Мария Иванова", ReaderRole.STUDENT, "", ""),
            ("Мария Иванова", ReaderRole.STUDENT, "13Я", ""),
            ("Мария Иванова", ReaderRole.STUDENT, "8А", "maria@"),
            ("Мария Иванова", "ученик", "8А", ""),
        ]
        for name, role, class_name, email in cases:
            with self.subTest(name=name, class_name=class_name, email=email):
                with self.assertRaises(ValidationError):
                    self.service.register_reader(name, role, class_name, email)
        self.assertEqual(self.service.search_readers(), [])

    def test_duplicate_card_number_rejected(self):
        self.add_student(card_number="R-0007")
        with self.assertRaises(DuplicateError) as caught:
            self.add_student("Иван Петров", card_number="r-0007")
        self.assertEqual(caught.exception.field, "card_number")
        self.assertEqual(len(self.service.search_readers()), 1)

    def test_duplicate_email_rejected_ignoring_case(self):
        self.add_student(email="maria@uchilishte.bg")
        with self.assertRaises(DuplicateError) as caught:
            self.add_student("Иван Петров", email="MARIA@uchilishte.bg")
        self.assertEqual(caught.exception.field, "email")
        self.assertIn("Мария Иванова", caught.exception.message)

    def test_same_name_is_allowed_with_different_card_numbers(self):
        first = self.add_student("Мария Иванова", "8А")
        second = self.add_student("Мария Иванова", "10В")
        self.assertNotEqual(first.card_number, second.card_number)

    # --- Редактиране ---

    def test_update_reader_changes_only_given_fields(self):
        reader = self.add_student(email="maria@uchilishte.bg")
        self.service.update_reader(reader.id, class_name="9а")
        saved = self.service.get_reader(reader.id)
        self.assertEqual(saved.class_name, "9А")
        self.assertEqual((saved.full_name, saved.email, saved.card_number),
                         ("Мария Иванова", "maria@uchilishte.bg", "R-0001"))

    def test_update_with_invalid_data_keeps_old_values(self):
        reader = self.add_student()
        with self.assertRaises(ValidationError):
            self.service.update_reader(reader.id, class_name="")
        with self.assertRaises(ValidationError):
            self.service.update_reader(reader.id, full_name="Мария")
        self.assertEqual(self.service.get_reader(reader.id), reader)

    def test_update_cannot_take_another_readers_email(self):
        self.add_student(email="maria@uchilishte.bg")
        other = self.add_student("Иван Петров", email="ivan@uchilishte.bg")
        with self.assertRaises(DuplicateError):
            self.service.update_reader(other.id, email="maria@uchilishte.bg")
        self.service.update_reader(other.id, email="ivan@uchilishte.bg")  # своя имейл може

    def test_card_number_cannot_be_edited(self):
        reader = self.add_student()
        with self.assertRaises(ValidationError):
            self.service.update_reader(reader.id, card_number="R-0009")

    def test_changing_role_to_teacher_clears_class(self):
        reader = self.add_student()
        self.service.update_reader(reader.id, role=ReaderRole.TEACHER)
        self.assertEqual(self.service.get_reader(reader.id).class_name, "")

    def test_deactivate_and_activate_reader(self):  # FR-11
        reader = self.add_student()
        self.service.set_reader_active(reader.id, False)
        self.assertFalse(self.service.get_reader(reader.id).active)
        self.assertEqual(len(self.service.search_readers()), 1)  # не се изтрива
        self.service.set_reader_active(reader.id, True)
        self.assertTrue(self.service.get_reader(reader.id).active)

    # --- Търсене ---

    def test_search_by_name_class_and_card_number(self):
        self.add_student("Мария Иванова", "8А")
        self.add_student("Иван Петров", "7Б")
        self.service.register_reader("Елена Стоянова", ReaderRole.TEACHER)
        names = lambda q: [r.full_name for r in self.service.search_readers(q)]
        self.assertEqual(names("мари"), ["Мария Иванова"])
        self.assertEqual(names("7б"), ["Иван Петров"])
        self.assertEqual(names("R-0003"), ["Елена Стоянова"])
        self.assertEqual(names(""), ["Елена Стоянова", "Иван Петров", "Мария Иванова"])


ReaderTestsMemory, ReaderTestsSqlite = both_backends(ReaderTests)

if __name__ == "__main__":
    unittest.main()
