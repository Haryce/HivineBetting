using System.Windows;
using HivineBetting.Views;

namespace HivineBetting;

public partial class App : Application
{
    public static Models.User? CurrentUser { get; set; }
    public static bool IsAdmin => CurrentUser?.RoleId == 2;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        new LoginWindow().Show();
    }
}
