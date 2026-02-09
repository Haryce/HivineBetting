using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using HivineBetting.Data;
using HivineBetting.Models;
using HivineBetting.Services;

namespace HivineBetting.Views;

public partial class UserMainWindow : Window
{
    private readonly CoefficientUpdater _coefUpdater = new();
    private int? _filterDisciplineId;
    private readonly ObservableCollection<CouponItem> _coupon = new();

    private sealed class CouponItem
    {
        public int MatchId { get; set; }
        public int OutcomeId { get; set; }
        public string Display { get; set; } = "";
        public decimal Coef { get; set; }
    }

    public UserMainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Closed += (_, _) => _coefUpdater.Stop();
        _coefUpdater.CoefficientsUpdated += () => Dispatcher.Invoke(RefreshMatches);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (App.CurrentUser == null) return;
        BalanceText.Text = App.CurrentUser.Balance.ToString("F2") + " ₽";
        UserEmailText.Text = App.CurrentUser.Email;
        _coefUpdater.Start();
        await RefreshMatchesAsync();
    }

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        _filterDisciplineId = FilterAll?.IsChecked == true ? null : FilterCS2?.IsChecked == true ? 1 : 2;
        _ = RefreshMatchesAsync();
    }

    private async System.Threading.Tasks.Task RefreshMatchesAsync()
    {
        var matches = await MatchRepository.GetActiveMatchesAsync(_filterDisciplineId);
        MatchesPanel.Content = null;
        var stack = new StackPanel();

        foreach (var m in matches)
        {
            var card = CreateMatchCard(m);
            stack.Children.Add(card);
        }

        MatchesPanel.Content = stack;
    }

    private void RefreshMatches() => _ = RefreshMatchesAsync();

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

        var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        header.Children.Add(new TextBlock { Text = m.DisciplineName, Foreground = (System.Windows.Media.Brush)FindResource("Gray"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) });
        if (!string.IsNullOrEmpty(m.TournamentName))
            header.Children.Add(new TextBlock { Text = m.TournamentName, Foreground = (System.Windows.Media.Brush)FindResource("Gray"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetRow(header, 0);
        grid.Children.Add(header);

        var teamsPanel = new StackPanel { Orientation = Orientation.Horizontal };
        var teams = new TextBlock { Text = $"{m.Team1Name}  —  {m.Team2Name}", Foreground = System.Windows.Media.Brushes.White, FontSize = 16, FontWeight = FontWeights.SemiBold };
        teamsPanel.Children.Add(teams);

        var timeText = new TextBlock
        {
            Text = $"До закрытия: {m.BettingClosesAt:dd.MM HH:mm}",
            Foreground = (System.Windows.Media.Brush)FindResource("Gray"),
            FontSize = 12,
            Margin = new Thickness(16, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        teamsPanel.Children.Add(timeText);
        Grid.SetRow(teamsPanel, 1);
        grid.Children.Add(teamsPanel);

        var outcomesPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        foreach (var o in m.Outcomes)
        {
            var btn = new Button
            {
                Content = $"{o.DisplayName} {o.Coefficient:F2}",
                Style = (Style)FindResource("OutcomeButton"),
                Tag = (m, o),
                Margin = new Thickness(0, 0, 12, 0)
            };
            btn.Click += Outcome_Click;
            outcomesPanel.Children.Add(btn);
        }
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(outcomesPanel, 2);
        grid.Children.Add(outcomesPanel);

        border.Child = grid;
        return border;
    }

    private void Outcome_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not (Match m, BetOutcome o)) return;
        var item = new CouponItem { MatchId = m.Id, OutcomeId = o.Id, Display = $"{m.Team1Name} — {m.Team2Name} ({o.DisplayName})", Coef = o.Coefficient };
        _coupon.Add(item);
        UpdateCouponUI();
    }

    private void UpdateCouponUI()
    {
        CouponItems.ItemsSource = null;
        CouponItems.ItemsSource = _coupon;
        CouponEmpty.Visibility = _coupon.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        CouponSum.Visibility = _coupon.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (_coupon.Count > 0)
        {
            var totalCoef = 1m;
            foreach (var c in _coupon) totalCoef *= c.Coef;
            CouponSum.Text = $"Общий коэффициент: {totalCoef:F2}";
        }
        PlaceBetBtn.IsEnabled = _coupon.Count > 0;
    }

    private async void PlaceBetBtn_Click(object sender, RoutedEventArgs e)
    {
        if (App.CurrentUser == null || _coupon.Count == 0) return;
        if (!decimal.TryParse(BetAmountBox.Text, out var amount) || amount <= 0)
        {
            MessageBox.Show("Введите корректную сумму ставки.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var totalStake = amount * _coupon.Count;
        var user = await UserRepository.GetUserByIdAsync(App.CurrentUser.Id);
        if (user != null && user.Balance < totalStake)
        {
            MessageBox.Show("Недостаточно средств на балансе.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var success = true;
        foreach (var item in _coupon)
        {
            var ok = await BetRepository.PlaceBetAsync(App.CurrentUser!.Id, item.MatchId, item.OutcomeId, amount);
            if (!ok) { success = false; break; }
        }

        if (success)
        {
            _coupon.Clear();
            UpdateCouponUI();
            var u = await UserRepository.GetUserByIdAsync(App.CurrentUser!.Id);
            if (u != null) { App.CurrentUser = u; BalanceText.Text = u.Balance.ToString("F2") + " ₽"; }
            MessageBox.Show("Ставка принята!", "Hivine", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            MessageBox.Show("Не удалось сделать ставку. Проверьте баланс.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        App.CurrentUser = null;
        new LoginWindow().Show();
        Close();
    }
}
