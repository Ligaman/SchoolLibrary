"""Числата от бизнес правилата на едно място.

Задача #19 от backlog-а ще позволи библиотекарят да ги променя от настройките.
"""

from dataclasses import dataclass

from library.domain import ReaderRole


@dataclass(frozen=True)
class LoanPolicy:
    student_max_loans: int = 3     # BR-01
    teacher_max_loans: int = 10    # BR-01
    student_loan_days: int = 14    # BR-02
    teacher_loan_days: int = 30    # BR-02
    extension_days: int = 7        # BR-07
    review_after_days: int = 30    # BR-12

    def max_loans(self, role: ReaderRole) -> int:
        return self.teacher_max_loans if role is ReaderRole.TEACHER else self.student_max_loans

    def loan_days(self, role: ReaderRole) -> int:
        return self.teacher_loan_days if role is ReaderRole.TEACHER else self.student_loan_days
