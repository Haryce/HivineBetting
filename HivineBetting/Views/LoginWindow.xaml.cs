using System.Windows;
using System.Windows.Controls;
using HivineBetting.Data;
using HivineBetting.Views;

namespace HivineBetting.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
    }

    private async void LoginBtn_Click(object sender, RoutedEventArgs e)
    {
        var email = EmailBox.Text.Trim();
        var password = PasswordBox.Password;

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ShowError("Введите email и пароль");
            return;
        }

        LoginBtn.IsEnabled = false;
        ErrorText.Visibility = Visibility.Collapsed;

        try
        {
            var user = await UserRepository.AuthenticateAsync(email, password);
            if (user == null)
            {
                ShowError("Неверный email или пароль");
                return;
            }

            App.CurrentUser = user;

            if (user.RoleId == 2)
            {
                var adminWin = new AdminMainWindow();
                adminWin.Show();
            }
            else
            {
                var userWin = new UserMainWindow();
                userWin.Show();
            }

            Close();
        }
        finally
        {
            LoginBtn.IsEnabled = true;
        }
    }

    private async void RegisterBtn_Click(object sender, RoutedEventArgs e)
    {
        var email = EmailBox.Text.Trim();
        var password = PasswordBox.Password;

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ShowError("Введите email и пароль");
            return;
        }

        if (password.Length < 6)
        {
            ShowError("Пароль должен быть не менее 6 символов");
            return;
        }

        RegisterBtn.IsEnabled = false;
        ErrorText.Visibility = Visibility.Collapsed;

        try
        {
            var ok = await UserRepository.RegisterAsync(email, password);
            if (ok)
                ShowError("Регистрация успешна! Войдите в систему.");
            else
                ShowError("Такой email уже зарегистрирован");
        }
        finally
        {
            RegisterBtn.IsEnabled = true;
        }
    }

    private void ShowError(string msg)
    {
        ErrorText.Text = msg;
        ErrorText.Visibility = Visibility.Visible;
    }
}
