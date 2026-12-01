from dataclasses import dataclass
from datetime import date
from typing import Optional


@dataclass
class Loan:
    """Едно заемане на копие от читател (FR-16).

    Знае дали е активно и просрочено. Дали заемането е позволено,
    решава LibraryService, а не Loan.
    """

    id: Optional[int]
    inventory_number: str
    reader_id: int
    loaned_on: date
    due_on: date
    returned_on: Optional[date] = None
    extended: bool = False

    def is_active(self) -> bool:
        return self.returned_on is None

    def is_overdue(self, today: date) -> bool:
        """Просрочено е от деня след срока, ако не е върнато (BR-10)."""
        return self.is_active() and today > self.due_on

    def days_overdue(self, today: date) -> int:
        return (today - self.due_on).days if self.is_overdue(today) else 0
