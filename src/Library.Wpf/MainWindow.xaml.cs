using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Library.Core.Domain;
using Library.Core.Services;

namespace Library.Wpf;

/// <summary>
/// Главен прозорец с разделите „Книги“ и „Читатели“.
/// Само показва данни и предава действията на LibraryService – тук няма бизнес правила.
/// </summary>
public partial class MainWindow : Window
{
    private readonly LibraryService _service;
    private readonly bool _ready;

    public MainWindow(LibraryService service, string dataPath)
    {
        _service = service;
        InitializeComponent();
        _ready = true;

        StatusText.Text = "Данните се пазят в: " + dataPath;
        RefreshBooks(null);
        RefreshReaders(null);
        RefreshLoanReaders();
        RefreshActiveLoans();
        UpdateReturnPreview();
    }

    /// <summary>Днешната дата – от нея се смятат срокът и просрочията.</summary>
    private static DateOnly Today
    {
        get { return DateOnly.FromDateTime(DateTime.Today); }
    }

    /// <summary>Изпълнява действие и показва очакваните грешки като съобщение.</summary>
    private void Try(Action action)
    {
        try
        {
            action();
        }
        catch (LibraryException error)
        {
            MessageBox.Show(this, error.Message, "Училищна библиотека", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // ------------------------------------------------------------------ Книги

    private Book? SelectedBook
    {
        get
        {
            var row = BooksGrid.SelectedItem as BookRow;
            return row == null ? null : row.Book;
        }
    }

    private BookCopy? SelectedCopy
    {
        get
        {
            var row = CopiesGrid.SelectedItem as CopyRow;
            return row == null ? null : row.Copy;
        }
    }

    private void RefreshBooks(int? selectId)
    {
        var current = SelectedBook;
        var keepId = selectId ?? (current == null ? (int?)null : current.Id);

        var rows = _service.SearchBooks(BookSearchBox.Text)
            .Select(b => new BookRow(b, _service.AvailableCopies(b.Id), _service.TotalCopies(b.Id)))
            .ToList();

        BooksGrid.ItemsSource = rows;
        BooksGrid.SelectedItem = rows.FirstOrDefault(r => r.Id == keepId);
        RefreshCopies(null);
    }

    private void RefreshCopies(string? selectNumber)
    {
        var book = SelectedBook;
        EditBookButton.IsEnabled = book != null;
        AddCopyButton.IsEnabled = book != null;

        if (book == null)
        {
            CopiesTitle.Text = "Изберете книга, за да видите екземплярите ѝ.";
            CopiesGrid.ItemsSource = null;
        }
        else
        {
            var rows = _service.CopiesOfBook(book.Id).Select(c => new CopyRow(c)).ToList();
            CopiesTitle.Text = "Екземпляри на „" + book.Title + "“ (" + rows.Count + ")";
            CopiesGrid.ItemsSource = rows;
            CopiesGrid.SelectedItem = rows.FirstOrDefault(r => r.InventoryNumber == selectNumber);
        }
        UpdateCopyButtons();
    }

    private void UpdateCopyButtons()
    {
        var copy = SelectedCopy;
        EditCopyButton.IsEnabled = copy != null && copy.Status != CopyStatus.WrittenOff;
        WriteOffButton.IsEnabled = copy != null && copy.Status != CopyStatus.WrittenOff;
    }

    private void BookSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_ready)
        {
            RefreshBooks(null);
        }
    }

    private void BooksGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_ready)
        {
            RefreshCopies(null);
        }
    }

    private void CopiesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_ready)
        {
            UpdateCopyButtons();
        }
    }

    private void BooksGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        EditBook_Click(sender, e);
    }

    private void CopiesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        EditCopy_Click(sender, e);
    }

    private void AddBook_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new BookDialog(_service, null);
        dialog.Owner = this;
        if (dialog.ShowDialog() == true && dialog.Result != null)
        {
            BookSearchBox.Text = ""; // за да се вижда новата книга
            RefreshBooks(dialog.Result.Id);
        }
    }

    private void EditBook_Click(object sender, RoutedEventArgs e)
    {
        var book = SelectedBook;
        if (book == null)
        {
            return;
        }
        var dialog = new BookDialog(_service, book);
        dialog.Owner = this;
        if (dialog.ShowDialog() == true)
        {
            RefreshBooks(book.Id);
        }
    }

    private void AddCopy_Click(object sender, RoutedEventArgs e)
    {
        var book = SelectedBook;
        if (book == null)
        {
            return;
        }
        var dialog = new CopyDialog(_service, book, null);
        dialog.Owner = this;
        if (dialog.ShowDialog() == true && dialog.Result != null)
        {
            RefreshBooks(book.Id);
            RefreshCopies(dialog.Result.InventoryNumber);
        }
    }

    private void EditCopy_Click(object sender, RoutedEventArgs e)
    {
        var book = SelectedBook;
        var copy = SelectedCopy;
        if (book == null || copy == null || copy.Status == CopyStatus.WrittenOff)
        {
            return;
        }
        var dialog = new CopyDialog(_service, book, copy);
        dialog.Owner = this;
        if (dialog.ShowDialog() == true)
        {
            RefreshBooks(book.Id);
            RefreshCopies(copy.InventoryNumber);
        }
    }

    private void WriteOffCopy_Click(object sender, RoutedEventArgs e)
    {
        var book = SelectedBook;
        var copy = SelectedCopy;
        if (book == null || copy == null)
        {
            return;
        }

        var answer = MessageBox.Show(this,
            "Отписване на екземпляр " + copy.InventoryNumber + ".\n" +
            "Номерът остава зает и не може да се даде на друга книга. Продължавате ли?",
            "Отписване", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes)
        {
            return;
        }

        Try(() => _service.WriteOffCopy(copy.InventoryNumber));
        RefreshBooks(book.Id);
        RefreshCopies(copy.InventoryNumber);
    }

    // --------------------------------------------------------------- Читатели

    private Reader? SelectedReader
    {
        get
        {
            var row = ReadersGrid.SelectedItem as ReaderRow;
            return row == null ? null : row.Reader;
        }
    }

    private void RefreshReaders(int? selectId)
    {
        var current = SelectedReader;
        var keepId = selectId ?? (current == null ? (int?)null : current.Id);

        var rows = _service.SearchReaders(ReaderSearchBox.Text).Select(r => new ReaderRow(r)).ToList();
        ReadersGrid.ItemsSource = rows;
        ReadersGrid.SelectedItem = rows.FirstOrDefault(r => r.Id == keepId);
        UpdateReaderButtons();
    }

    private void UpdateReaderButtons()
    {
        var reader = SelectedReader;
        EditReaderButton.IsEnabled = reader != null;
        ToggleReaderButton.IsEnabled = reader != null;
        ToggleReaderButton.Content = reader != null && !reader.Active ? "Активирай" : "Деактивирай";
    }

    private void ReaderSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_ready)
        {
            RefreshReaders(null);
        }
    }

    private void ReadersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_ready)
        {
            UpdateReaderButtons();
        }
    }

    private void ReadersGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        EditReader_Click(sender, e);
    }

    private void AddReader_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ReaderDialog(_service, null);
        dialog.Owner = this;
        if (dialog.ShowDialog() == true && dialog.Result != null)
        {
            ReaderSearchBox.Text = "";
            RefreshReaders(dialog.Result.Id);
            RefreshLoanReaders();
            MessageBox.Show(this,
                dialog.Result.FullName + " е регистриран(а) с читателски номер " + dialog.Result.CardNumber + ".",
                "Нов читател", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void EditReader_Click(object sender, RoutedEventArgs e)
    {
        var reader = SelectedReader;
        if (reader == null)
        {
            return;
        }
        var dialog = new ReaderDialog(_service, reader);
        dialog.Owner = this;
        if (dialog.ShowDialog() == true)
        {
            RefreshReaders(reader.Id);
            RefreshLoanReaders();
            RefreshActiveLoans();
        }
    }

    private void ToggleReader_Click(object sender, RoutedEventArgs e)
    {
        var reader = SelectedReader;
        if (reader == null)
        {
            return;
        }
        Try(() => _service.SetReaderActive(reader.Id, !reader.Active));
        RefreshReaders(reader.Id);
        RefreshLoanReaders();
    }

    // ------------------------------------------------------ Заемане и връщане

    private Reader? SelectedLoanReader
    {
        get
        {
            var row = LoanReaderList.SelectedItem as ReaderRow;
            return row == null ? null : row.Reader;
        }
    }

    private static void ShowError(TextBlock block, string message)
    {
        block.Text = message;
        block.Visibility = message.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Списъкът с читатели за избор; запазва избрания, ако още е в списъка.</summary>
    private void RefreshLoanReaders()
    {
        var keepId = SelectedLoanReader == null ? (int?)null : SelectedLoanReader.Id;
        var rows = _service.SearchReaders(LoanReaderSearchBox.Text).Select(r => new ReaderRow(r)).ToList();
        LoanReaderList.ItemsSource = rows;
        LoanReaderList.SelectedItem = rows.FirstOrDefault(r => r.Id == keepId);
        if (LoanReaderList.SelectedItem == null && rows.Count == 1)
        {
            LoanReaderList.SelectedItem = rows[0]; // единствен резултат – избира се сам
        }
        UpdateReaderStatus();
    }

    /// <summary>Показва какво има заето читателят и дали може да заема (UC-01, стъпка 4).</summary>
    private void UpdateReaderStatus()
    {
        var reader = SelectedLoanReader;
        OverdueAlert.Visibility = Visibility.Collapsed;

        if (reader == null)
        {
            ReaderStatusText.Text = "Изберете читател от списъка.";
            ReaderStatusText.Foreground = System.Windows.Media.Brushes.DimGray;
            UpdateLoanPreview();
            return;
        }

        var status = _service.GetReaderStatus(reader.Id, Today);
        ReaderStatusText.Foreground = System.Windows.Media.Brushes.Black;
        ReaderStatusText.Text = reader.FullName + " има " + status.ActiveLoans.Count + " от " + status.MaxLoans +
                                " позволени книги.";

        if (status.Refusal != null)
        {
            if (status.Refusal.Code == RefusalCode.HasOverdue)
            {
                // Корекцията от теста за използваемост (документ 03, т. 4.6):
                // ясна причина и следваща стъпка вместо неактивен бутон без обяснение.
                OverdueText.Text = "Не може да заема нови книги. " + status.Refusal.Message;
                OverdueAlert.Visibility = Visibility.Visible;
                ReturnOverdueButton.Tag = status.OverdueLoans[0].Copy.InventoryNumber;
            }
            else
            {
                ReaderStatusText.Text += "\n" + status.Refusal.Message;
                ReaderStatusText.Foreground = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(0xB3, 0x26, 0x1E));
            }
        }
        UpdateLoanPreview();
    }

    /// <summary>
    /// Докато се пише инвентарният номер: показва книгата и срока, ако заемането е възможно.
    /// Грешки във формата на номера се показват чак при натискане на „Заеми“.
    /// </summary>
    private void UpdateLoanPreview()
    {
        LoanPreviewText.Text = "";
        ShowError(LoanErrorText, "");
        var reader = SelectedLoanReader;
        LendButton.IsEnabled = reader != null;

        var text = LoanInventoryBox.Text.Trim();
        if (reader == null || text.Length == 0)
        {
            return;
        }

        try
        {
            var preview = _service.CheckLoan(reader.Id, text, Today);
            LoanPreviewText.Text = "„" + preview.Book.Title + "“ – " + preview.Book.Author + "\n" +
                                   "Срок за връщане: " + preview.DueOn.ToString("dd.MM.yyyy") +
                                   " (" + _service.Policy.LoanDays(reader.Role) + " дни)";
        }
        catch (ValidationException)
        {
            // номерът още се пише
        }
        catch (LibraryException error)
        {
            ShowError(LoanErrorText, error.Message);
        }
    }

    private void LoanReaderSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_ready)
        {
            RefreshLoanReaders();
        }
    }

    private void LoanReaderList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_ready)
        {
            LoanResultText.Text = "";
            UpdateReaderStatus();
        }
    }

    private void LoanInventory_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_ready)
        {
            LoanResultText.Text = "";
            UpdateLoanPreview();
        }
    }

    private void LoanInventory_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && LendButton.IsEnabled)
        {
            Lend_Click(sender, e);
            e.Handled = true;
        }
    }

    private void Lend_Click(object sender, RoutedEventArgs e)
    {
        var reader = SelectedLoanReader;
        if (reader == null)
        {
            ShowError(LoanErrorText, "Първо изберете читател.");
            return;
        }

        try
        {
            var loan = _service.LendCopy(reader.Id, LoanInventoryBox.Text, Today);
            var book = _service.GetBook(_service.GetCopy(loan.InventoryNumber).BookId);
            LoanInventoryBox.Text = ""; // готово за следващата книга на същия читател
            LoanResultText.Text = "✓ „" + book.Title + "“ (" + loan.InventoryNumber + ") е заета от " +
                                  reader.FullName + " до " + loan.DueOn.ToString("dd.MM.yyyy") + ".";
            AfterLoanChange();
            LoanInventoryBox.Focus();
        }
        catch (LibraryException error)
        {
            LoanPreviewText.Text = "";
            ShowError(LoanErrorText, error.Message);
            LoanInventoryBox.Focus();
            LoanInventoryBox.SelectAll();
        }
    }

    /// <summary>Бутонът в червеното съобщение: приема просрочената книга и връща към заемането.</summary>
    private void ReturnOverdue_Click(object sender, RoutedEventArgs e)
    {
        var number = ReturnOverdueButton.Tag as string;
        if (number == null)
        {
            return;
        }
        try
        {
            var details = _service.FindActiveLoan(number);
            var closed = _service.ReturnCopy(number, Today);
            LoanResultText.Text = "✓ „" + details.Book.Title + "“ (" + number + ") е приета, закъсняла с " +
                                  LibraryService.DaysText(closed.DaysLate) + ".";
            AfterLoanChange();
            LoanInventoryBox.Focus();
        }
        catch (LibraryException error)
        {
            ShowError(LoanErrorText, error.Message);
        }
    }

    // --- Връщане ---

    /// <summary>Показва кой е заел книгата и срока, преди да се приеме (UC-02, стъпка 4).</summary>
    private void UpdateReturnPreview()
    {
        ReturnPreviewText.Text = "";
        ShowError(ReturnErrorText, "");

        var text = ReturnInventoryBox.Text.Trim();
        ReturnButton.IsEnabled = text.Length > 0;
        if (text.Length == 0)
        {
            return;
        }

        try
        {
            var details = _service.FindActiveLoan(text);
            var line = "„" + details.Book.Title + "“ – " + details.Reader.FullName + " (" +
                       details.Reader.CardNumber + ")\n" +
                       "Заета на " + details.Loan.LoanedOn.ToString("dd.MM.yyyy") +
                       ", срок " + details.Loan.DueOn.ToString("dd.MM.yyyy");
            var days = details.Loan.DaysOverdue(Today);
            if (days > 0)
            {
                line += "\nПросрочена с " + LibraryService.DaysText(days);
            }
            ReturnPreviewText.Text = line;
        }
        catch (ValidationException)
        {
            // номерът още се пише
        }
        catch (LibraryException error)
        {
            ShowError(ReturnErrorText, error.Message);
        }
    }

    private void ReturnInventory_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_ready)
        {
            ReturnResultText.Text = "";
            UpdateReturnPreview();
        }
    }

    private void ReturnInventory_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && ReturnButton.IsEnabled)
        {
            Return_Click(sender, e);
            e.Handled = true;
        }
    }

    private void Return_Click(object sender, RoutedEventArgs e)
    {
        ReturnByNumber(ReturnInventoryBox.Text);
    }

    private void ReturnSelected_Click(object sender, RoutedEventArgs e)
    {
        var row = ActiveLoansGrid.SelectedItem as LoanRow;
        if (row != null)
        {
            ReturnByNumber(row.InventoryNumber);
        }
    }

    private void ReturnByNumber(string number)
    {
        try
        {
            var details = _service.FindActiveLoan(number);
            var closed = _service.ReturnCopy(number, Today);

            var message = "✓ „" + details.Book.Title + "“ (" + closed.InventoryNumber + ") е върната от " +
                          details.Reader.FullName + ".";
            if (closed.DaysLate > 0)
            {
                message += " Закъсняла с " + LibraryService.DaysText(closed.DaysLate) + ".";
            }

            ReturnInventoryBox.Text = "";
            ReturnResultText.Text = message;
            AfterLoanChange();
            ReturnInventoryBox.Focus();
        }
        catch (LibraryException error)
        {
            ReturnPreviewText.Text = "";
            ShowError(ReturnErrorText, error.Message);
            ReturnInventoryBox.Focus();
            ReturnInventoryBox.SelectAll();
        }
    }

    // --- Заети в момента ---

    private void RefreshActiveLoans()
    {
        var rows = _service.ActiveLoans(ActiveLoansSearchBox.Text).Select(d => new LoanRow(d, Today)).ToList();
        var overdue = rows.Count(r => r.IsOverdue);
        ActiveLoansGrid.ItemsSource = rows;
        ActiveLoansTitle.Text = "Заети в момента: " + rows.Count + (overdue > 0 ? " (просрочени: " + overdue + ")" : "");
        ReturnSelectedButton.IsEnabled = false;
    }

    private void ActiveLoansSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_ready)
        {
            RefreshActiveLoans();
        }
    }

    private void ActiveLoansGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_ready)
        {
            ReturnSelectedButton.IsEnabled = ActiveLoansGrid.SelectedItem != null;
        }
    }

    /// <summary>След заемане или връщане: обновява всичко, което зависи от наличността.</summary>
    private void AfterLoanChange()
    {
        UpdateReaderStatus();
        UpdateReturnPreview();
        RefreshActiveLoans();
        RefreshBooks(null);
    }
}
