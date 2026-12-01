from dataclasses import dataclass

from library.domain import validation as v
from library.domain.enums import CopyStatus


@dataclass
class BookCopy:
    """Един физически екземпляр на книга (FR-06).

    Инвентарният номер е уникален в цялата библиотека (FR-07)
    и не се променя след създаването – той е идентификаторът на екземпляра.
    """

    inventory_number: str
    book_id: int
    status: CopyStatus = CopyStatus.AVAILABLE
    shelf: str = ""
    reference_only: bool = False  # само за четене в библиотеката (BR-06)

    def __post_init__(self) -> None:
        self.inventory_number = v.clean_inventory_number(self.inventory_number)
        self.shelf = v.clean_optional_text(self.shelf, "shelf", "Рафт", max_len=20)
        self.reference_only = bool(self.reference_only)

    def is_available(self) -> bool:
        """Може ли копието да бъде заето в момента (BR-04, BR-06)."""
        return self.status is CopyStatus.AVAILABLE and not self.reference_only
