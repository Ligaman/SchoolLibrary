"""Демонстрация на спринт 5: python main.py --demo

Изпълнява основните операции върху данни в паметта и показва и какво
се случва при невалидни и дублирани данни. Не променя истинската база.
"""

from library.app import build_service
from library.domain import LibraryError, ReaderRole


def _refused(print_fn, label: str, action) -> None:
    try:
        action()
        print_fn(f"  !! {label}: очакваше се отказ, но мина")
    except LibraryError as error:
        print_fn(f"  ✗ {label}\n      → {error.message}")


def run_demo(print_fn=print) -> None:
    s = build_service()

    print_fn("1. ДОБАВЯНЕ")
    book = s.add_book("  Под   игото ", "Иван Вазов", "978-3-16-148410-0", 1894, "роман")
    print_fn(f"  ✓ Книга [{book.id}] {book.title} – {book.author}, ISBN {book.isbn}")
    for number in ("INV-0001", "inv-0002"):
        copy = s.add_copy(book.id, number, shelf="Б-3")
        print_fn(f"  ✓ Екземпляр {copy.inventory_number} ({copy.status.value})")
    maria = s.register_reader("Мария Иванова", ReaderRole.STUDENT, "8а", "maria@uchilishte.bg")
    print_fn(f"  ✓ Читател {maria.card_number}: {maria.full_name}, {maria.class_name}")
    teacher = s.register_reader("Елена Стоянова", ReaderRole.TEACHER)
    print_fn(f"  ✓ Читател {teacher.card_number}: {teacher.full_name}, {teacher.role.value}")

    print_fn("\n2. ПРЕГЛЕД И ТЪРСЕНЕ")
    found = s.search_books("под иго")
    print_fn(f"  Търсене „под иго“ → {[b.title for b in found]}")
    print_fn(f"  Налични екземпляри: {s.available_copies(book.id)} от {s.total_copies(book.id)}")
    print_fn(f"  Търсене на читател „8А“ → {[r.full_name for r in s.search_readers('8А')]}")

    print_fn("\n3. РЕДАКТИРАНЕ")
    s.update_book(book.id, genre="исторически роман")
    print_fn(f"  ✓ Жанр → {s.get_book(book.id).genre}")
    s.update_copy("INV-0002", shelf="Б-4", reference_only=True)
    print_fn(f"  ✓ INV-0002 → рафт Б-4, само в библиотеката; "
             f"налични {s.available_copies(book.id)} от {s.total_copies(book.id)}")
    s.update_reader(maria.id, class_name="9а")
    print_fn(f"  ✓ {maria.full_name} → клас {s.get_reader(maria.id).class_name}")

    print_fn("\n4. НЕВАЛИДНИ ДАННИ СЕ ОТКАЗВАТ")
    _refused(print_fn, "Книга без заглавие", lambda: s.add_book("", "Иван Вазов"))
    _refused(print_fn, "Година 3024", lambda: s.add_book("Чичовци", "Иван Вазов", year=3024))
    _refused(print_fn, "Грешен ISBN", lambda: s.add_book("Чичовци", "Иван Вазов", "978-3-16-148410-1"))
    _refused(print_fn, "Инвентарен номер „123“", lambda: s.add_copy(book.id, "123"))
    _refused(print_fn, "Екземпляр към липсваща книга", lambda: s.add_copy(99, "INV-0009"))
    _refused(print_fn, "Ученик без клас",
             lambda: s.register_reader("Иван Петров", ReaderRole.STUDENT))
    _refused(print_fn, "Клас „13Я“",
             lambda: s.register_reader("Иван Петров", ReaderRole.STUDENT, "13Я"))
    _refused(print_fn, "Само едно име", lambda: s.register_reader("Иван", ReaderRole.TEACHER))
    _refused(print_fn, "Невалиден имейл",
             lambda: s.register_reader("Иван Петров", ReaderRole.TEACHER, email="ivan@"))

    print_fn("\n5. ДУБЛИРАНИ ДАННИ СЕ ОТКАЗВАТ")
    _refused(print_fn, "Втори екземпляр с INV-0001", lambda: s.add_copy(book.id, "inv-0001"))
    _refused(print_fn, "Втора книга със същия ISBN",
             lambda: s.add_book("Под игото (копие)", "Иван Вазов", "9783161484100"))
    _refused(print_fn, "Втори читател с номер R-0001",
             lambda: s.register_reader("Петър Колев", ReaderRole.TEACHER, card_number="R-0001"))
    _refused(print_fn, "Втори читател със същия имейл",
             lambda: s.register_reader("Ния Димова", ReaderRole.STUDENT, "6Б", "MARIA@uchilishte.bg"))

    print_fn(f"\nКрай: {len(s.search_books())} книга, {s.total_copies(book.id)} екземпляра, "
             f"{len(s.search_readers())} читатели. Нищо невалидно не е записано.")
