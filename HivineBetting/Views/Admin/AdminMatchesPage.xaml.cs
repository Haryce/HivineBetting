using System.Windows;
using System.Windows.Controls;
using HivineBetting.Data;
using HivineBetting.Models;

namespace HivineBetting.Views.Admin;

public sealed class WinnerOption
{
    public string Name { get; }
    public int Id { get; }
    public WinnerOption(string name, int id) { Name = name; Id = id; }
}

public partial class AdminMatchesPage : Page
{
    public AdminMatchesPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        ClosesDate.SelectedDate = DateTime.Today.AddDays(1);
        SettlesDate.SelectedDate = DateTime.Today.AddDays(2);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        var disciplines = await DisciplineRepository.GetAllAsync();
        DisciplineCombo.ItemsSource = disciplines;
        if (disciplines.Count > 0)
            DisciplineCombo.SelectedIndex = 0;
        await LoadTeamsForDiscipline();
        await RefreshMatches();
    }

    private void DisciplineCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _ = LoadTeamsForDiscipline();
    }

    private async void LoadTeams_Click(object sender, RoutedEventArgs e)
    {
        await LoadTeamsForDiscipline();
    }

    private async System.Threading.Tasks.Task LoadTeamsForDiscipline()
    {
        var d = DisciplineCombo.SelectedItem as Discipline;
        if (d == null) return;
        var teams = await TeamRepository.GetTeamsByDisciplineAsync(d.Id);
        Team1Combo.ItemsSource = teams;
        Team2Combo.ItemsSource = teams;
    }

    private async void CreateMatch_Click(object sender, RoutedEventArgs e)
    {
        if (App.CurrentUser == null || App.CurrentUser.RoleId != 2) return;

        var t1 = Team1Combo.SelectedItem as Team;
        var t2 = Team2Combo.SelectedItem as Team;
        var d = DisciplineCombo.SelectedItem as Discipline;

        if (t1 == null || t2 == null || d == null)
        {
            MessageBox.Show("Выберите обе команды и дисциплину.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (t1.Id == t2.Id)
        {
            MessageBox.Show("Команды должны отличаться.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!decimal.TryParse(Coef1Box.Text, out var c1) || c1 < 1.01m || c1 > 50m) c1 = 2m;
        if (!decimal.TryParse(Coef2Box.Text, out var c2) || c2 < 1.01m || c2 > 50m) c2 = 2m;
        if (!decimal.TryParse(CoefDrawBox.Text, out var cd) || cd < 1.01m || cd > 50m) cd = 3m;

        var closesDate = ClosesDate.SelectedDate ?? DateTime.Today.AddDays(1);
        var settlesDate = SettlesDate.SelectedDate ?? DateTime.Today.AddDays(2);
        DateTime closesAt, settlesAt;

        if (TimeSpan.TryParse(ClosesTimeBox.Text, out var ct))
            closesAt = closesDate.Date.Add(ct);
        else
            closesAt = closesDate.Date.AddDays(1).AddMinutes(-1);

        if (TimeSpan.TryParse(SettlesTimeBox.Text, out var st))
            settlesAt = settlesDate.Date.Add(st);
        else
            settlesAt = settlesDate.Date;

        if (settlesAt <= closesAt)
            settlesAt = closesAt.AddHours(1);

        var matchDate = closesAt.AddHours(-2);

        try
        {
            await MatchRepository.CreateMatchAsync(t1.Id, t2.Id, null, d.Id, matchDate, closesAt, settlesAt, App.CurrentUser.Id, c1, c2, cd);
            MessageBox.Show("Матч создан.", "Hivine", MessageBoxButton.OK, MessageBoxImage.Information);
            await RefreshMatches();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async System.Threading.Tasks.Task RefreshMatches()
    {
        var matches = await MatchRepository.GetAllMatchesForAdminAsync();
        var stack = new StackPanel();

        foreach (var m in matches)
        {
            var card = CreateMatchCard(m);
            stack.Children.Add(card);
        }

        MatchesPanel.Content = stack;
    }

    private Border CreateMatchCard(Match m)
    {
        var border = new Border
        {
            Background = (System.Windows.Media.Brush)FindResource("CardBackground"),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16),
            Margin = new Thickness(0, 0, 0, 12)
        };

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var header = new TextBlock
        {
            Text = $"{m.Team1Name} — {m.Team2Name} ({m.DisciplineName})",
            Foreground = System.Windows.Media.Brushes.White,
            FontSize = 16,
            FontWeight = FontWeights.SemiBold
        };
        Grid.SetRow(header, 0);
        grid.Children.Add(header);

        var timeInfo = new TextBlock
        {
            Text = $"Закрытие: {m.BettingClosesAt:dd.MM.yyyy HH:mm} | Зачисление: {m.SettlesAt:dd.MM.yyyy HH:mm} | Статус: {m.Status}",
            Foreground = (System.Windows.Media.Brush)FindResource("Gray"),
            FontSize = 12,
            Margin = new Thickness(0, 8, 0, 0)
        };
        Grid.SetRow(timeInfo, 1);
        grid.Children.Add(timeInfo);

        var buttonsPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };

        if (m.Status == "Active" || m.Status == "BettingClosed")
        {
            var cancelBtn = new Button
            {
                Content = "Отменить матч",
                Style = (Style)FindResource("SecondaryButton"),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 0, 8, 0),
                Tag = m.Id
            };
            cancelBtn.Click += CancelMatch_Click;
            buttonsPanel.Children.Add(cancelBtn);

            var settlePanel = new StackPanel { Orientation = Orientation.Horizontal };
            var settleLabel = new TextBlock { Text = "Победитель:", Foreground = System.Windows.Media.Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            var settleCombo = new ComboBox { Width = 150, Tag = m.Id };
            settleCombo.Items.Add(new WinnerOption(m.Team1Name, m.Team1Id));
            settleCombo.Items.Add(new WinnerOption(m.Team2Name, m.Team2Id));
            settleCombo.Items.Add(new WinnerOption("Ничья", 0));
            settleCombo.DisplayMemberPath = "Name";
            settleCombo.SelectedIndex = 0;

            var settleBtn = new Button
            {
                Content = "Зачислить результаты",
                Style = (Style)FindResource("PrimaryButton"),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(8, 0, 0, 0),
                Tag = (m.Id, settleCombo)
            };
            settleBtn.Click += SettleMatch_Click;

            settlePanel.Children.Add(settleLabel);
            settlePanel.Children.Add(settleCombo);
            settlePanel.Children.Add(settleBtn);
            buttonsPanel.Children.Add(settlePanel);
        }

        Grid.SetRow(buttonsPanel, 2);
        grid.Children.Add(buttonsPanel);

        border.Child = grid;
        return border;
    }

    private async void CancelMatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not int matchId) return;
        if (MessageBox.Show("Отменить матч и вернуть ставки?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        await MatchRepository.CancelMatchAsync(matchId);
        MessageBox.Show("Матч отменён.", "Hivine", MessageBoxButton.OK, MessageBoxImage.Information);
        await RefreshMatches();
    }

    private async void SettleMatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not (int matchId, ComboBox combo)) return;

        if (combo.SelectedItem is not WinnerOption opt) return;

        await MatchRepository.SettleMatchAsync(matchId, opt.Id);
        MessageBox.Show("Результаты зачислены.", "Hivine", MessageBoxButton.OK, MessageBoxImage.Information);
        await RefreshMatches();
    }

    private async System.Threading.Tasks.Task<Match?> GetMatchById(int id)
    {
        var all = await MatchRepository.GetAllMatchesForAdminAsync();
        return all.FirstOrDefault(x => x.Id == id);
    }
}
