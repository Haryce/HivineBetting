using System.Windows;
using System.Windows.Controls;
using HivineBetting.Data;
using HivineBetting.Models;

namespace HivineBetting.Views.Admin;

public partial class AdminUsersPage : Page
{
    private User? _selectedUser;

    public AdminUsersPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await RefreshUsers();
    }

    private void UsersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedUser = UsersGrid.SelectedItem as User;
        if (_selectedUser != null)
            BalanceBox.Text = _selectedUser.Balance.ToString("F2");
    }

    private async void SetBalance_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedUser == null)
        {
            MessageBox.Show("Выберите пользователя в таблице.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!decimal.TryParse(BalanceBox.Text, out var balance) || balance < 0)
        {
            MessageBox.Show("Введите корректную сумму (число >= 0).", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        await UserRepository.UpdateBalanceAsync(_selectedUser.Id, balance);
        MessageBox.Show("Баланс обновлён.", "Hivine", MessageBoxButton.OK, MessageBoxImage.Information);
        await RefreshUsers();
    }

    private async System.Threading.Tasks.Task RefreshUsers()
    {
        var users = await UserRepository.GetAllUsersAsync();
        UsersGrid.ItemsSource = null;
        UsersGrid.ItemsSource = users;
    }
}
