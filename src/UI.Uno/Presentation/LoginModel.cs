using System.Collections.Immutable;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared;
using Uno.Extensions.Reactive;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>MVUX presentation model for the sign-in page.</summary>
public partial record LoginModel(IBus Bus, IUserSession UserSession)
{
    /// <summary>Username for the Timothy Lovejoy quick-sign-in shortcut.</summary>
    public const string TimothyLovejoyUsername = "tlovejoy";

    /// <summary>Reactive list of employees formatted for sign-in selection.</summary>
    public IListFeed<LoginEmployeeOption> Employees => ListFeed.Async(async ct =>
    {
        var employees = await Bus.Send(new EmployeeGetAllQuery());
        return employees
            .Select(e => new LoginEmployeeOption(
                e.UserName,
                LoginDisplayNameFormatter.FormatForLoginDropdown(e.GetFullName()),
                e.GetFullName()))
            .ToImmutableList();
    });

    /// <summary>Validates and signs in the selected employee username.</summary>
    public async Task<string?> SignInAsync(string? username, IReadOnlyList<LoginEmployeeOption> loaded)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return "Please select an employee";
        }

        if (!await EmployeeExistsAsync(username, loaded))
        {
            return "Invalid employee selection";
        }

        await UserSession.SignInAsync(username);
        await Bus.Publish(new Core.Model.Events.UserLoggedInEvent(username));
        return null;
    }

    private async Task<bool> EmployeeExistsAsync(string userName, IReadOnlyList<LoginEmployeeOption> loaded)
    {
        if (loaded.Any(e => e.UserName == userName))
        {
            return true;
        }

        try
        {
            await Bus.Send(new EmployeeByUserNameQuery(userName));
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
