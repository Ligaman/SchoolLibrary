"""Входна точка: python -m library (от папка src)."""

from library import __version__


def main() -> None:
    print(f"Училищна библиотека v{__version__}")
    print("Скелетът е готов. Уеб интерфейсът идва в спринт 5 (виж BACKLOG.md).")


if __name__ == "__main__":
    main()
