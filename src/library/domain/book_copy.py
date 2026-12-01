from dataclasses import dataclass

from library.domain.enums import CopyStatus


@dataclass
class BookCopy:
    """Един физически екземпляр на книга (FR-06).

    Инвентарният номер е уникален в цялата библиотека (FR-07).
    """

    inventory_number: str
    book_id: int
    status: CopyStatus = CopyStatus.AVAILABLE
    shelf: str = ""
    reference_only: bool = False  # само за четене в библиотеката (BR-06)

    def is_available(self) -> bool:
        """Може ли копието да бъде заето в момента (BR-04, BR-06)."""
        return self.status is CopyStatus.AVAILABLE and not self.reference_only
