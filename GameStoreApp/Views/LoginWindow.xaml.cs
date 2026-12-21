using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using GameStoreApp.Data;
using GameStoreApp.Models;
using GameStoreApp.Services;
using Microsoft.EntityFrameworkCore;

namespace GameStoreApp.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        UpdateDbIndicator();
        TxtLoginEmail.Text = "ivanov@mail.ru";
        TxtLoginPassword.Password = "client123";
    }

    private void UpdateDbIndicator()
    {
        TxtDbMode.Text = $"Подключение: {AppConfig.ActiveProviderDescription}";
    }

    public void SwitchToRegisterModeForCapture()
    {
        BtnShowRegister_Click(this, new RoutedEventArgs());
        TxtRegFullName.Text = "Новиков Кирилл Андреевич";
        DpRegBirthDate.SelectedDate = new DateTime(2003, 4, 18);
        TxtRegPhone.Text = "+7 (913) 555-82-19";
        TxtRegEmail.Text = "novikov@tusur.ru";
        TxtRegPassword.Password = "student2026";
        TxtRegPasswordConfirm.Password = "student2026";
    }

    private void BtnShowLogin_Click(object sender, RoutedEventArgs e)
    {
        PanelLogin.Visibility = Visibility.Visible;
        PanelRegister.Visibility = Visibility.Collapsed;
        BtnTabLogin.Style = (Style)FindResource("PrimaryButton");
        BtnTabRegister.Style = (Style)FindResource("SecondaryButton");
    }

    private void BtnShowRegister_Click(object sender, RoutedEventArgs e)
    {
        PanelLogin.Visibility = Visibility.Collapsed;
        PanelRegister.Visibility = Visibility.Visible;
        BtnTabLogin.Style = (Style)FindResource("SecondaryButton");
        BtnTabRegister.Style = (Style)FindResource("PrimaryButton");
    }

    private void BtnQuickAdmin_Click(object sender, RoutedEventArgs e)
    {
        BtnShowLogin_Click(sender, e);
        TxtLoginEmail.Text = "admin@gamestore.ru";
        TxtLoginPassword.Password = "admin123";
        LoginErrorBorder.Visibility = Visibility.Collapsed;
    }

    private void BtnQuickManager_Click(object sender, RoutedEventArgs e)
    {
        BtnShowLogin_Click(sender, e);
        TxtLoginEmail.Text = "manager@gamestore.ru";
        TxtLoginPassword.Password = "manager123";
        LoginErrorBorder.Visibility = Visibility.Collapsed;
    }

    private void BtnQuickCustomer_Click(object sender, RoutedEventArgs e)
    {
        BtnShowLogin_Click(sender, e);
        TxtLoginEmail.Text = "ivanov@mail.ru";
        TxtLoginPassword.Password = "client123";
        LoginErrorBorder.Visibility = Visibility.Collapsed;
    }

    private void BtnDbSettings_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new DbSettingsWindow { Owner = this };
        if (dlg.ShowDialog() == true)
            UpdateDbIndicator();
    }

    private void ShowLoginError(string msg)
    {
        TxtLoginError.Text = msg;
        LoginErrorBorder.Visibility = Visibility.Visible;
    }

    private void BtnLoginSubmit_Click(object sender, RoutedEventArgs e)
    {
        string email = TxtLoginEmail.Text.Trim();
        string password = TxtLoginPassword.Password;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            ShowLoginError("Необходима авторизация: заполните поля Email и Пароль.");
            return;
        }

        using var db = new GameStoreDbContext();

        // 1. Check employees first
        var emp = db.Employees
            .Include(x => x.Role)
            .FirstOrDefault(x => x.Email.ToLower() == email.ToLower());

        if (emp != null)
        {
            if (emp.IsBlocked)
            {
                ShowLoginError("Учётная запись сотрудника заблокирована администратором системы.");
                return;
            }

            if (!SecurityService.VerifyPassword(password, emp.PasswordHash))
            {
                ShowLoginError("Неверно указан Email или пароль. Проверьте правильность ввода данных.");
                return;
            }

            string roleName = emp.Role?.RoleName ?? "Менеджер";
            var roleType = roleName.Contains("Администратор", StringComparison.OrdinalIgnoreCase)
                ? UserRoleType.Administrator
                : UserRoleType.Manager;

            OpenMainWindow(new UserSession
            {
                UserId = emp.IdEmployee,
                FullName = emp.FullName,
                Email = emp.Email,
                RoleType = roleType,
                RoleDisplayName = roleName
            });
            return;
        }

        // 2. Check customers
        var cust = db.Customers.FirstOrDefault(x => x.Email.ToLower() == email.ToLower());
        if (cust != null && SecurityService.VerifyPassword(password, cust.PasswordHash))
        {
            OpenMainWindow(new UserSession
            {
                UserId = cust.IdCustomer,
                FullName = cust.FullName,
                Email = cust.Email,
                RoleType = UserRoleType.Customer,
                RoleDisplayName = "Клиент"
            });
            return;
        }

        ShowLoginError("Неверно указан Email или пароль. Проверьте правильность ввода данных.");
    }

    private void BtnRegisterSubmit_Click(object sender, RoutedEventArgs e)
    {
        string fullName = TxtRegFullName.Text.Trim();
        string email = TxtRegEmail.Text.Trim();
        string phone = TxtRegPhone.Text.Trim();
        DateTime? birthDate = DpRegBirthDate.SelectedDate;
        string pass = TxtRegPassword.Password;
        string pass2 = TxtRegPasswordConfirm.Password;

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(phone) || birthDate == null || string.IsNullOrWhiteSpace(pass))
        {
            ShowRegError("Заполните все обязательные поля формы регистрации клиента.");
            return;
        }

        if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            ShowRegError("Укажите корректный адрес электронной почты (например, user@mail.ru).");
            return;
        }

        if (pass.Length < 5)
        {
            ShowRegError("Длина пароля должна составлять не менее 5 символов.");
            return;
        }

        if (pass != pass2)
        {
            ShowRegError("Введённые пароли не совпадают.");
            return;
        }

        using var db = new GameStoreDbContext();
        bool emailTaken = db.Customers.Any(c => c.Email.ToLower() == email.ToLower()) ||
                          db.Employees.Any(emp => emp.Email.ToLower() == email.ToLower());

        if (emailTaken)
        {
            ShowRegError("Пользователь с указанным адресом Email уже зарегистрирован в системе.");
            return;
        }

        var customer = new Customer
        {
            FullName = fullName,
            BirthDate = birthDate.Value.Date,
            Email = email,
            Phone = phone,
            PasswordHash = SecurityService.HashPassword(pass)
        };
        db.Customers.Add(customer);
        db.SaveChanges();

        MessageBox.Show(
            $"Регистрация клиента «{fullName}» успешно завершена!\nВыполняется вход в личный кабинет покупателя.",
            "Регистрация выполнена",
            MessageBoxButton.OK,
            MessageBoxImage.Information);

        OpenMainWindow(new UserSession
        {
            UserId = customer.IdCustomer,
            FullName = customer.FullName,
            Email = customer.Email,
            RoleType = UserRoleType.Customer,
            RoleDisplayName = "Клиент"
        });
    }

    private void ShowRegError(string msg)
    {
        TxtRegMessage.Text = msg;
        RegMessageBorder.Visibility = Visibility.Visible;
    }

    private void OpenMainWindow(UserSession session)
    {
        var main = new MainWindow(session);
        main.Show();
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        if (Application.Current.Windows.Count == 0)
            Application.Current.Shutdown();
    }
}
