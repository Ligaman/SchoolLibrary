from dataclasses import dataclass
from typing import Optional

from library.domain import validation as v
from library.domain.enums import ReaderRole
from library.domain.errors import ValidationError


@dataclass
class Reader:
    """Читател – ученик или учител (FR-10).

    `card_number` (напр. R-0001) е уникалният идентификатор на читателя,
    който се вижда и въвежда от хората. Пазят се само нужните лични данни (NFR-08).
    """

    id: Optional[int]
    full_name: str
    role: ReaderRole
    class_name: str = ""  # задължителен за ученици
    email: str = ""
    active: bool = True  # деактивиран читател не заема (BR-05)
    card_number: str = ""

    def __post_init__(self) -> None:
        if not isinstance(self.role, ReaderRole):
            raise ValidationError("role", "Изберете роля: ученик или учител.")
        self.full_name = v.clean_full_name(self.full_name)
        self.email = v.clean_email(self.email)
        self.card_number = v.clean_card_number(self.card_number)
        if self.role is ReaderRole.STUDENT:
            self.class_name = v.clean_class_name(self.class_name)
            if not self.class_name:
                raise ValidationError("class_name", "Ученикът трябва да има клас, напр. 8А.")
        else:
            self.class_name = ""  # учителите нямат клас
        self.active = bool(self.active)
