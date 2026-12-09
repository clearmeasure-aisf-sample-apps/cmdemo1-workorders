using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UI.Uno.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Teams, employee workload, and vendor directory page.</summary>
public sealed partial class TeamsAndVendorsPage : UserControl
{
    private readonly TeamsAndVendorsModel _model;
    private readonly AppRouter _router;

    /// <summary>Creates the Teams &amp; Vendors page.</summary>
    public TeamsAndVendorsPage(IServiceProvider services)
    {
        InitializeComponent();
        _model = new TeamsAndVendorsModel(services.GetRequiredService<IBus>(), services.GetRequiredService<IFeatureFlags>());
        _router = services.GetRequiredService<AppRouter>();
        BrowserInterop.SetTitle("Teams & Vendors - .NET Conf Work Orders");
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        var data = await _model.Data;
        if (data is null || (!data.TeamManagementEnabled && !data.VendorManagementEnabled))
        {
            StatusText.Text = "Teams & Vendors is unavailable.";
            AutomationProperties.SetAutomationId(StatusText, "teams-unavailable");
            return;
        }

        StatusText.Visibility = Visibility.Collapsed;
        if (data.TeamManagementEnabled)
        {
            RenderWorkloads(data.Workloads);
            RenderTeams(data.Teams);
        }

        if (data.VendorManagementEnabled)
        {
            RenderVendors(data.Vendors);
        }
    }

    private void RenderWorkloads(EmployeeWorkLoadSummary[] rows)
    {
        WorkloadSection.Visibility = Visibility.Visible;
        WorkloadSection.Children.Add(new TextBlock { Text = "Workload", FontSize = 18, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        if (rows.Length == 0)
        {
            var empty = new TextBlock { Text = "No assignable employees found." };
            AutomationProperties.SetAutomationId(empty, nameof(TeamsAndVendors.Elements.WorkloadEmptyState));
            WorkloadSection.Children.Add(empty);
            return;
        }

        foreach (var item in rows)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16 };
            row.Children.Add(TaggedText(item.Employee.GetFullName(), nameof(TeamsAndVendors.Elements.TableRowName)));
            row.Children.Add(TaggedText(string.Join(", ", item.Employee.Roles.Select(r => r.Name)), nameof(TeamsAndVendors.Elements.TableRowRole)));
            row.Children.Add(TaggedText($"Open: {item.Load.AssignedAndOpen}", nameof(TeamsAndVendors.Elements.TableRowAssignedOpen)));
            row.Children.Add(TaggedText($"In Progress: {item.Load.InProgress}", nameof(TeamsAndVendors.Elements.TableRowInProgress)));
            row.Children.Add(TaggedText($"Overdue: {item.Load.Overdue}", nameof(TeamsAndVendors.Elements.TableRowOverdue)));
            row.Children.Add(TaggedText($"Completed: {item.Load.CompletedLast30Days}", nameof(TeamsAndVendors.Elements.TableRowCompleted)));
            WorkloadSection.Children.Add(row);
        }
    }

    private void RenderTeams(Team[] teams)
    {
        TeamsSection.Visibility = Visibility.Visible;
        TeamsSection.Children.Add(new TextBlock { Text = "Teams", FontSize = 18, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        if (teams.Length == 0)
        {
            var empty = new TextBlock { Text = "No teams found." };
            AutomationProperties.SetAutomationId(empty, nameof(TeamsAndVendors.Elements.TeamsEmptyState));
            TeamsSection.Children.Add(empty);
            return;
        }

        foreach (var team in teams)
        {
            var card = new StackPanel { Spacing = 4, Padding = new Thickness(12) };
            AutomationProperties.SetAutomationId(card, nameof(TeamsAndVendors.Elements.TeamCard));
            card.Children.Add(TaggedText(team.Name, nameof(TeamsAndVendors.Elements.TeamName)));
            card.Children.Add(TaggedText(team.Description ?? "", nameof(TeamsAndVendors.Elements.TeamDescription)));
            card.Children.Add(TaggedText($"{team.Members.Count} members", nameof(TeamsAndVendors.Elements.TeamMemberCount)));
            foreach (var member in team.Members)
            {
                var link = new HyperlinkButton { Content = member.GetFullName() };
                AutomationProperties.SetAutomationId(link, nameof(TeamsAndVendors.Elements.TeamMemberLink));
                link.Click += (_, _) => _router.NavigateTo($"/workorder/search?Assignee={Uri.EscapeDataString(member.UserName)}");
                card.Children.Add(link);
            }

            TeamsSection.Children.Add(new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Child = card });
        }
    }

    private void RenderVendors(Vendor[] vendors)
    {
        VendorsSection.Visibility = Visibility.Visible;
        VendorsSection.Children.Add(new TextBlock { Text = "Vendors", FontSize = 18, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        if (vendors.Length == 0)
        {
            var empty = new TextBlock { Text = "No vendors found." };
            AutomationProperties.SetAutomationId(empty, nameof(TeamsAndVendors.Elements.VendorsEmptyState));
            VendorsSection.Children.Add(empty);
            return;
        }

        foreach (var vendor in vendors)
        {
            var card = new StackPanel { Spacing = 4, Padding = new Thickness(12) };
            AutomationProperties.SetAutomationId(card, nameof(TeamsAndVendors.Elements.VendorCard));
            card.Children.Add(TaggedText(vendor.Name, nameof(TeamsAndVendors.Elements.VendorName)));
            card.Children.Add(TaggedText(vendor.IsActive ? "Active" : "Inactive", nameof(TeamsAndVendors.Elements.VendorStatus)));
            card.Children.Add(TaggedText(vendor.Trade ?? "", nameof(TeamsAndVendors.Elements.VendorTrade)));
            card.Children.Add(TaggedText(vendor.ContactName ?? "", nameof(TeamsAndVendors.Elements.VendorContactName)));
            card.Children.Add(TaggedText(vendor.EmailAddress ?? "", nameof(TeamsAndVendors.Elements.VendorEmail)));
            card.Children.Add(TaggedText(vendor.PhoneNumber ?? "", nameof(TeamsAndVendors.Elements.VendorPhone)));
            VendorsSection.Children.Add(new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Child = card });
        }
    }

    private static TextBlock TaggedText(string text, string testId)
    {
        var block = new TextBlock { Text = text };
        AutomationProperties.SetAutomationId(block, testId);
        return block;
    }
}
