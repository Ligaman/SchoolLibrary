from dataclasses import dataclass
from typing import Optional

from library.domain.enums import ReaderRole


@dataclass
class Reader:
    """Читател – ученик или учител (FR-10).

    Пазят се само нужните лични данни (NFR-08).
    """

    id: Optional[int]
    full_name: str
    role: ReaderRole
    class_name: str = ""  # задължителен за ученици
    email: str = ""
    active: bool = True  # деактивиран читател не заема (BR-05)

    def __post_init__(self) -> None:
        if self.role is ReaderRole.STUDENT and not self.class_name.strip():
            raise ValueError("Ученикът трябва да има клас.")
