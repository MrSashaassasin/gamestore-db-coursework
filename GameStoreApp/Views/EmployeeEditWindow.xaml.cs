using System.Linq;
using System.Windows;
using GameStoreApp.Data;
using GameStoreApp.Models;
using GameStoreApp.Services;

namespace GameStoreApp.Views;

public partial class EmployeeEditWindow : Window
{
    private readonly int? _employeeId;

    public EmployeeEditWindow(int? employeeId = null)
    {
        InitializeComponent();
        _employeeId = employeeId;
        LoadData();
    }

    private void LoadData()
    {
        using var db = new GameStoreDbContext();
        CmbRole.ItemsSource = db.EmployeeRoles.OrderBy(r => r.IdRole).ToList();

        if (_employeeId.HasValue)
        {
            TxtHeader.Text = "Редактирование данных сотрудника";
            LblPassword.Text = "Новый пароль (оставьте пустым для сохранения текущего):";
            var emp = db.Employees.FirstOrDefault(e => e.IdEmployee == _employeeId.Value);
            if (emp != null)
            {
                TxtLastName.Text = emp.LastName;
                TxtFirstName.Text = emp.FirstName;
                TxtMiddleName.Text = emp.MiddleName ?? "";
                TxtEmail.Text = emp.Email;
                CmbRole.SelectedValue = emp.IdRole;
            }
        }
        else
        {
            if (CmbRole.Items.Count > 1) CmbRole.SelectedIndex = 1;
            else if (CmbRole.Items.Count > 0) CmbRole.SelectedIndex = 0;
        }
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        string lastName = TxtLastName.Text.Trim();
        string firstName = TxtFirstName.Text.Trim();
        string middleName = TxtMiddleName.Text.Trim();
        string email = TxtEmail.Text.Trim();
        string password = TxtPassword.Password;

        if (string.IsNullOrWhiteSpace(lastName) || string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(email) || CmbRole.SelectedValue is not int roleId)
        {
            MessageBox.Show("Заполните фамилию, имя, Email и выберите роль сотрудника.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!_employeeId.HasValue && string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show("Для нового сотрудника необходимо задать пароль.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        using var db = new GameStoreDbContext();
        if (db.Employees.Any(x => x.Email.ToLower() == email.ToLower() && x.IdEmployee != (_employeeId ?? 0)))
        {
            MessageBox.Show("Сотрудник с таким Email уже зарегистрирован.", "Дублирование Email", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Employee entity;
        if (_employeeId.HasValue)
        {
            entity = db.Employees.First(x => x.IdEmployee == _employeeId.Value);
            if (!string.IsNullOrWhiteSpace(password))
            {
                bool wasBlocked = entity.IsBlocked;
                string newHash = SecurityService.HashPassword(password);
                entity.PasswordHash = SecurityService.ToggleBlockedHash(newHash, wasBlocked);
            }
        }
        else
        {
            entity = new Employee
            {
                PasswordHash = SecurityService.HashPassword(password)
            };
            db.Employees.Add(entity);
        }

        entity.LastName = lastName;
        entity.FirstName = firstName;
        entity.MiddleName = string.IsNullOrWhiteSpace(middleName) ? null : middleName;
        entity.Email = email;
        entity.IdRole = roleId;

        db.SaveChanges();
        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => Close();
}
