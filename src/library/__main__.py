"""Входна точка. От корена на проекта: python main.py [--demo] [--db файл]"""

import argparse
import sys

from library import __version__
from library.app import build_service
from library.ui.console import ConsoleApp
from library.ui.demo import run_demo


def main(argv=None) -> None:
    parser = argparse.ArgumentParser(description="Училищна библиотека")
    parser.add_argument("--db", default="library.db",
                        help="файл с данните (по подразбиране library.db)")
    parser.add_argument("--demo", action="store_true",
                        help="показва основните операции върху примерни данни")
    args = parser.parse_args(argv)

    for stream in (sys.stdout, sys.stdin):
        try:  # кирилица в конзолата на Windows
            stream.reconfigure(encoding="utf-8", errors="replace")
        except (AttributeError, ValueError):
            pass

    print(f"Училищна библиотека v{__version__}")
    if args.demo:
        run_demo()
        return
    print(f"Данните се пазят в: {args.db}")
    ConsoleApp(build_service(args.db)).run()


if __name__ == "__main__":
    main()
