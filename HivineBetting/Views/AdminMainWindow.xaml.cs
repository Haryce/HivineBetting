using System.Windows;
using HivineBetting.Views.Admin;

namespace HivineBetting.Views;

public partial class AdminMainWindow : Window
{
    private AdminUsersPage? _usersPage;
    private AdminMatchesPage? _matchesPage;

    public AdminMainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => MatchesTab_Click(null!, null!);
    }

    private void UsersTab_Click(object sender, RoutedEventArgs e)
    {
        _usersPage ??= new AdminUsersPage();
        AdminFrame.Navigate(_usersPage);
    }

    private void MatchesTab_Click(object sender, RoutedEventArgs e)
    {
        _matchesPage ??= new AdminMatchesPage();
        AdminFrame.Navigate(_matchesPage);
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        App.CurrentUser = null;
        new LoginWindow().Show();
        Close();
    }
}
