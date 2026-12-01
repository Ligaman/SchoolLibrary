using System.Windows;
using System.Windows.Controls;
using Library.Core.Domain;
using Library.Core.Services;

namespace Library.Wpf;

/// <summary>Регистриране или редактиране на читател.</summary>
public partial class ReaderDialog : Window
{
    private readonly LibraryService _service;
    private readonly Reader? _reader;
    private readonly bool _ready;

    public Reader? Result { get; private set; }

    public ReaderDialog(LibraryService service, Reader? reader)
    {
        _service = service;
        _reader = reader;
        InitializeComponent();
        _ready = true;

        if (reader == null)
        {
            Title = "Нов читател";
            RoleBox.SelectedIndex = 0;
        }
        else
        {
            Title = "Редактиране на читател";
            CardText.Text = "Читателски номер: " + reader.CardNumber + " (не се променя)";
            NameBox.Text = reader.FullName;
            RoleBox.SelectedIndex = reader.Role == ReaderRole.Student ? 0 : 1;
            ClassBox.Text = reader.ClassName;
            EmailBox.Text = reader.Email;
        }

        UpdateClassField();
        Loaded += (sender, e) => NameBox.Focus();
    }

    private ReaderRole SelectedRole
    {
        get { return RoleBox.SelectedIndex == 1 ? ReaderRole.Teacher : ReaderRole.Student; }
    }

    /// <summary>Класът е само за ученици.</summary>
    private void UpdateClassField()
    {
        var isStudent = SelectedRole == ReaderRole.Student;
        ClassBox.IsEnabled = isStudent;
        ClassLabel.IsEnabled = isStudent;
        if (!isStudent)
        {
            ClassBox.Text = "";
        }
    }

    private void RoleBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_ready)
        {
            UpdateClassField();
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_reader == null)
            {
                Result = _service.RegisterReader(NameBox.Text, SelectedRole, ClassBox.Text, EmailBox.Text);
            }
            else
            {
                Result = _service.UpdateReader(_reader.Id, NameBox.Text, SelectedRole, ClassBox.Text, EmailBox.Text);
            }
            DialogResult = true;
        }
        catch (LibraryException error)
        {
            DialogErrors.Show(ErrorText, error, ControlFor(DialogErrors.FieldOf(error)));
        }
    }

    private Control? ControlFor(string? field)
    {
        switch (field)
        {
            case Fields.FullName: return NameBox;
            case Fields.Role: return RoleBox;
            case Fields.ClassName: return ClassBox;
            case Fields.Email: return EmailBox;
            default: return null;
        }
    }
}
