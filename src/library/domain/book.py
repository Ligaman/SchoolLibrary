from dataclasses import dataclass
from typing import Optional

from library.domain import validation as v


@dataclass
class Book:
    """Заглавие в каталога (FR-05).

    Описва книгата, а не конкретен екземпляр. Наличността се определя
    от копията (BookCopy), не от Book.
    Данните се почистват и проверяват при всяко създаване и промяна.
    """

    id: Optional[int]
    title: str
    author: str
    isbn: str = ""
    year: Optional[int] = None
    genre: str = ""

    def __post_init__(self) -> None:
        self.title = v.clean_title(self.title)
        self.author = v.clean_author(self.author)
        self.isbn = v.clean_isbn(self.isbn)
        self.year = v.clean_year(self.year)
        self.genre = v.clean_optional_text(self.genre, "genre", "Жанр")
