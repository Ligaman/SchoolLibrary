from dataclasses import dataclass
from typing import Optional


@dataclass
class Book:
    """Заглавие в каталога (FR-05).

    Описва книгата, а не конкретен екземпляр. Наличността се определя
    от копията (BookCopy), не от Book.
    """

    id: Optional[int]
    title: str
    author: str
    isbn: str = ""
    year: Optional[int] = None
    genre: str = ""

    def __post_init__(self) -> None:
        if not self.title.strip():
            raise ValueError("Заглавието е задължително.")
        if not self.author.strip():
            raise ValueError("Авторът е задължителен.")
