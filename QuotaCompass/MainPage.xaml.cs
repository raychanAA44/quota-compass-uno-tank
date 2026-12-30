using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace QuotaCompass;

/// <summary>One tracked AI-credit grant. Seed data is fully desensitized.</summary>
public sealed record QuotaEntry(string Vendor, string Label, double AmountUsd, int DaysLeft)
{
    public string Status => DaysLeft <= 1 ? "CRITICAL" : DaysLeft <= 7 ? "EXPIRING" : "HEALTHY";
}

public sealed partial class MainPage : Page
{
    private readonly List<QuotaEntry> _entries = new()
    {
        new("Acme AI", "Builder credits", 400, 1),
        new("Northwind ML", "Startup grant", 300, 3),
        new("Contoso Cloud", "Trial credits", 200, 7),
        new("Fabrikam", "Hackathon prize", 1000, 21),
        new("Tailspin", "Developer credits", 100, 45),
        new("AdventureWorks", "Research grant", 500, 90),
    };

    public MainPage()
    {
        this.InitializeComponent();
        Refresh();
    }

    private void Show(StackPanel panel)
    {
        DashboardPanel.Visibility = Visibility.Collapsed;
        TimelinePanel.Visibility = Visibility.Collapsed;
        AddPanel.Visibility = Visibility.Collapsed;
        StatsPanel.Visibility = Visibility.Collapsed;
        panel.Visibility = Visibility.Visible;
    }

    private void NavDashboard_Click(object sender, RoutedEventArgs e) => Show(DashboardPanel);
    private void NavTimeline_Click(object sender, RoutedEventArgs e) => Show(TimelinePanel);
    private void NavAdd_Click(object sender, RoutedEventArgs e) => Show(AddPanel);
    private void NavStats_Click(object sender, RoutedEventArgs e) => Show(StatsPanel);

    private void AddEntry_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(AddVendor.Text) ||
            !double.TryParse(AddAmount.Text, out var amount) ||
            !int.TryParse(AddDays.Text, out var days))
        {
            AddStatus.Text = "Fill vendor, a numeric amount and days-to-expiry.";
            return;
        }

        _entries.Add(new QuotaEntry(
            AddVendor.Text.Trim(),
            string.IsNullOrWhiteSpace(AddLabel.Text) ? "Credits" : AddLabel.Text.Trim(),
            amount, Math.Max(0, days)));
        AddStatus.Text = $"Added {AddVendor.Text.Trim()} — check the Dashboard.";
        Refresh();
    }

    private static SolidColorBrush StatusBrush(string status) => status switch
    {
        "CRITICAL" => new SolidColorBrush(Colors.IndianRed),
        "EXPIRING" => new SolidColorBrush(Colors.DarkOrange),
        _ => new SolidColorBrush(Colors.SeaGreen),
    };

    private static Border Card(string title, string body, string status)
    {
        var stack = new StackPanel { Spacing = 4 };
        stack.Children.Add(new TextBlock
        {
            Text = title, FontSize = 18, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
        });
        stack.Children.Add(new TextBlock { Text = body, Opacity = 0.8, TextWrapping = TextWrapping.Wrap });
        stack.Children.Add(new TextBlock
        {
            Text = status, Foreground = StatusBrush(status), FontWeight = Microsoft.UI.Text.FontWeights.Bold,
        });
        return new Border
        {
            Child = stack,
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Colors.Gray),
        };
    }

    private void Refresh()
    {
        DashboardPanel.Children.Clear();
        TimelinePanel.Children.Clear();
        StatsPanel.Children.Clear();

        var total = _entries.Sum(e => e.AmountUsd);
        var atRisk = _entries.Where(e => e.DaysLeft <= 7).Sum(e => e.AmountUsd);
        DashboardPanel.Children.Add(new TextBlock
        {
            Text = $"${total:N0} tracked · ${atRisk:N0} expiring within 7 days",
            FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
        });
        foreach (var entry in _entries.OrderBy(e => e.DaysLeft))
        {
            DashboardPanel.Children.Add(Card(
                $"{entry.Vendor} — {entry.Label}",
                $"${entry.AmountUsd:N0} · expires in {entry.DaysLeft} day(s)",
                entry.Status));
        }

        foreach (var (bucket, maxDays) in new[] { ("Next 24 hours", 1), ("Within 7 days", 7), ("Later", int.MaxValue) })
        {
            var inBucket = _entries
                .Where(e => e.DaysLeft <= maxDays && (maxDays == 1 || e.DaysLeft > (maxDays == 7 ? 1 : 7)))
                .OrderBy(e => e.DaysLeft).ToList();
            TimelinePanel.Children.Add(new TextBlock
            {
                Text = $"{bucket} ({inBucket.Count})",
                FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            });
            foreach (var entry in inBucket)
            {
                TimelinePanel.Children.Add(Card(
                    entry.Vendor,
                    $"{entry.Label} · ${entry.AmountUsd:N0} · {entry.DaysLeft} day(s) left",
                    entry.Status));
            }
        }

        StatsPanel.Children.Add(new TextBlock
        {
            Text = "Credits by vendor",
            FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
        });
        foreach (var group in _entries.GroupBy(e => e.Vendor).OrderByDescending(g => g.Sum(e => e.AmountUsd)))
        {
            var sum = group.Sum(e => e.AmountUsd);
            var stack = new StackPanel { Spacing = 4 };
            stack.Children.Add(new TextBlock { Text = $"{group.Key} — ${sum:N0}" });
            stack.Children.Add(new ProgressBar
            {
                Minimum = 0, Maximum = Math.Max(1, total), Value = sum, Height = 12,
            });
            StatsPanel.Children.Add(stack);
        }
    }
}
