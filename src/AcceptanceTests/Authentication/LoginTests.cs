using System.Text.RegularExpressions;
using ClearMeasure.Bootcamp.AcceptanceTests.TestSupport;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Pages;

namespace ClearMeasure.Bootcamp.AcceptanceTests.Authentication;

[TestFixture]
public class LoginTests : AuthAcceptanceTestBase
{
    /// <summary>Login fixtures exercise the employee dropdown; do not pre-authenticate via storage state.</summary>
    protected override bool UseStorageStateSignIn => false;

    /// <summary>
    /// The employee &lt;option&gt; elements are rendered only after the Blazor WASM app
    /// boots interactively and the employee list loads. a network-idle wait
    /// does not guarantee that render has happened, so wait for the option itself
    /// (<see cref="SelectOptionWait"/>, shared with <see cref="AcceptanceTestBase"/>.Select).
    /// </summary>
    private Task WaitForEmployeeOptionAsync(string userName) =>
        SelectOptionWait.ForOptionAsync(
            Page.GetByTestId(nameof(Login.Elements.User)), nameof(Login.Elements.User), userName);

    [Test, Retry(2)]
    public async Task VerifySetup()
    {
        var employee = await SeedDirectoryEmployeeAsync();
        employee.UserName.ShouldStartWith($"test_{TestTag}_");
        employee.LastName.ShouldBe(DirectoryFirstLastName);
    }

    [Test, Retry(2)]
    public async Task Should_DisplayUppercaseNames_InLoginDropdown()
    {
        var first = await SeedDirectoryEmployeeAsync("Homer", DirectoryFirstLastName + "a");
        var second = await SeedDirectoryEmployeeAsync("Ned", DirectoryFirstLastName + "b");

        await Page.GotoAsync("/login");
        var userSelect = Page.GetByTestId(nameof(Login.Elements.User));
        var firstOption = userSelect.Locator($"option[value='{first.UserName}']");
        await WaitForEmployeeOptionAsync(first.UserName);

        var placeholderOption = userSelect.Locator("option[value='']");
        await Expect(placeholderOption).ToHaveTextAsync("-- Select a parishioner or staff member --");
        await Expect(firstOption).ToHaveTextAsync(
            LoginDisplayNameFormatter.FormatForLoginDropdown($"{first.FirstName} {first.LastName}"));
        await Expect(userSelect.Locator($"option[value='{second.UserName}']")).ToHaveTextAsync(
            LoginDisplayNameFormatter.FormatForLoginDropdown($"{second.FirstName} {second.LastName}"));
    }

    [Test, Retry(2)]
    public async Task Should_ExposeUserSelectIdMatchingLabelFor()
    {
        var employee = await SeedDirectoryEmployeeAsync();
        await Page.GotoAsync("/login");

        var userSelect = Page.GetByTestId(nameof(Login.Elements.User));
        await WaitForEmployeeOptionAsync(employee.UserName);

        await Expect(userSelect).ToHaveAttributeAsync("id", nameof(Login.Elements.User));
        await Expect(Page.Locator($"label[for='{Login.Elements.User}']")).ToBeAttachedAsync();
    }

    [Test, Retry(2)]
    public async Task Should_DescribeUserSelectWithHint_AndAnnounceHelpLinkOpensNewTab()
    {
        var employee = await SeedDirectoryEmployeeAsync();
        await Page.GotoAsync("/login");

        var userSelect = Page.GetByTestId(nameof(Login.Elements.User));
        await WaitForEmployeeOptionAsync(employee.UserName);

        await Expect(userSelect).ToHaveAttributeAsync("aria-describedby", "login-user-hint");
        await Expect(Page.Locator("#login-user-hint")).ToHaveTextAsync("Not listed? Ask the church office to add you.");

        var hidden = Page.Locator("a[href='https://www.clear-measure.com']").Locator(".visually-hidden");
        await Expect(hidden).ToHaveTextAsync("(opens in a new tab)");

        await Expect(Page.GetByTestId(nameof(Login.Elements.User))).ToBeAttachedAsync();
        await Expect(Page.GetByTestId(nameof(Login.Elements.LoginButton))).ToBeAttachedAsync();
        await Expect(Page.GetByTestId(nameof(Login.Elements.LovejoyShortcut))).ToBeAttachedAsync();
        await Expect(Page.GetByTestId(nameof(Login.Elements.RememberMySelection))).ToBeAttachedAsync();
        await Expect(Page.GetByTestId(nameof(Login.Elements.LoginHint))).ToBeAttachedAsync();
        await Expect(Page.GetByTestId(nameof(Login.Elements.LoginHeadingTooltip))).ToBeAttachedAsync();
    }

    [Test, Retry(2)]
    public async Task Should_ShowHelpLine_DirectlyUnderLoginHint()
    {
        await Page.GotoAsync("/login");

        var hint = Page.GetByTestId(nameof(Login.Elements.LoginHint));
        var helpLine = Page.GetByTestId(nameof(Login.Elements.LoginHelpLine));

        await Expect(hint).ToHaveTextAsync("Choose your user to sign in.");
        await Expect(helpLine).ToHaveTextAsync("Don't see your name? Ask your administrator.");
        var hintBox = (await hint.BoundingBoxAsync())!;
        var helpLineBox = (await helpLine.BoundingBoxAsync())!;
        helpLineBox.X.ShouldBe(hintBox.X, 1);
        var gap = helpLineBox.Y - (hintBox.Y + hintBox.Height);
        gap.ShouldBeInRange(0, 24);
    }

    [Test, Retry(2)]
    public async Task Should_LoginSuccessfully_UsingUsernameValue_NotDisplayLabel()
    {
        var employee = await SeedDirectoryEmployeeAsync("Homer", DirectoryFirstLastName);
        await Page.GotoAsync("/login");

        var userSelect = Page.GetByTestId(nameof(Login.Elements.User));
        var option = userSelect.Locator($"option[value='{employee.UserName}']");
        await WaitForEmployeeOptionAsync(employee.UserName);
        await Expect(option).ToHaveTextAsync(
            LoginDisplayNameFormatter.FormatForLoginDropdown($"{employee.FirstName} {employee.LastName}"));

        await Select(nameof(Login.Elements.User), employee.UserName);
        await Click(nameof(Login.Elements.LoginButton));

        var welcomeTextLocator = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        await Expect(welcomeTextLocator).ToBeVisibleAsync();
        await Expect(welcomeTextLocator).ToHaveTextAsync($"Welcome {employee.UserName}!");
        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToHaveCountAsync(0);
    }

    [Test, Retry(2)]
    public async Task Should_ShowFullNameWithMiddleName_WhenEmployeeHasMiddleName()
    {
        var employee = await SeedDirectoryEmployeeAsync("First", DirectoryFirstLastName, "Middle");
        await Page.GotoAsync("/login");

        await WaitForEmployeeOptionAsync(employee.UserName);

        await Select(nameof(Login.Elements.User), employee.UserName);
        await Click(nameof(Login.Elements.LoginButton));

        var welcomeTextLocator = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        await Expect(welcomeTextLocator).ToBeVisibleAsync();
        await Expect(welcomeTextLocator).ToHaveTextAsync($"Welcome First Middle {DirectoryFirstLastName}!");
    }

    [Test, Retry(2)]
    public async Task Should_ShowLoginLinkWithBlinkClass_WhenAnonymous()
    {
        await EnsureAnonymousHomeAsync();

        var loginLink = Page.GetByTestId(nameof(LoginLink.Elements.LoginLink));
        await Expect(loginLink).ToBeVisibleAsync();
        await Expect(loginLink).ToHaveClassAsync(new Regex("login-link-blink"));
        await Expect(loginLink).ToHaveAttributeAsync("id", "login-link-blink");
        await Expect(loginLink).ToHaveAttributeAsync("href", "/login");
        await Expect(loginLink).ToHaveTextAsync("Login");
    }

    [Test, Retry(2)]
    public async Task Should_ExposeBlinkIdOnSameHeaderAnchorAsTestId_WhenAnonymous()
    {
        await EnsureAnonymousHomeAsync();

        var byId = Page.Locator("#login-link-blink");
        await Expect(byId).ToHaveCountAsync(1);
        await Expect(byId).ToBeVisibleAsync();
        await Expect(byId).ToHaveAttributeAsync("data-testid", nameof(LoginLink.Elements.LoginLink));
        await Expect(byId).ToHaveClassAsync(new Regex("login-link-blink"));
        await Expect(byId).ToHaveAttributeAsync("href", "/login");
    }

    [Test, Retry(2)]
    public async Task Should_PulseLoginLinkColorAtFullOpacity_WhenAnonymous()
    {
        await EnsureAnonymousHomeAsync();

        var loginLink = Page.GetByTestId(nameof(LoginLink.Elements.LoginLink));
        await Expect(loginLink).ToBeVisibleAsync();

        var animationName = await loginLink.EvaluateAsync<string>(
            "element => getComputedStyle(element).animationName");
        animationName.ShouldStartWith("login-link-blink-pulse");

        var observedOpacities = new List<double>();
        var observedColors = new List<string>();
        for (var sample = 0; sample < 30; sample++)
        {
            var reading = await loginLink.EvaluateAsync<string>(
                "element => parseFloat(getComputedStyle(element).opacity) + '|' + getComputedStyle(element).color");
            var splitAt = reading.IndexOf('|');
            observedOpacities.Add(double.Parse(reading[..splitAt], System.Globalization.CultureInfo.InvariantCulture));
            observedColors.Add(reading[(splitAt + 1)..]);
            await Task.Delay(100);
        }

        observedOpacities.Min().ShouldBeGreaterThanOrEqualTo(0.99);
        observedColors.Distinct().Count().ShouldBeGreaterThan(1);
    }

    [Test, Retry(2)]
    public async Task Should_HideBlinkId_WhenLoggedIn()
    {
        await LoginAsCurrentUser();

        await Expect(Page.Locator("#login-link-blink")).ToHaveCountAsync(0);
        await Expect(Page.GetByTestId(nameof(Logout.Elements.UserMenuToggle))).ToBeVisibleAsync();
    }

    [Test, Retry(2)]
    public async Task Should_NavigateToLogin_WhenBlinkingLoginClicked()
    {
        await EnsureAnonymousHomeAsync();

        var loginLink = Page.GetByTestId(nameof(LoginLink.Elements.LoginLink));
        await Expect(loginLink).ToHaveClassAsync(new Regex("login-link-blink"));

        await Click(nameof(LoginLink.Elements.LoginLink));
        await Page.WaitForURLAsync("**/login");
        await Expect(Page.GetByTestId(nameof(Login.Elements.User))).ToBeVisibleAsync();
    }

    [Test, Retry(2)]
    public async Task Should_HideBlinkingLogin_WhenLoggedIn()
    {
        await LoginAsCurrentUser();

        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToHaveCountAsync(0);
        await Expect(Page.Locator(".login-link-blink")).ToHaveCountAsync(0);
        await Expect(Page.GetByTestId(nameof(Logout.Elements.UserMenuToggle))).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText))).ToBeVisibleAsync();
    }

    [Test, Retry(2)]
    public async Task Should_RestoreBlinkingLogin_WhenLoggedOut()
    {
        await LoginAsCurrentUser();
        await LogoutViaUserMenu();
        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToBeVisibleAsync();

        var loginLink = Page.GetByTestId(nameof(LoginLink.Elements.LoginLink));
        await Expect(loginLink).ToHaveClassAsync(new Regex("login-link-blink"));
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText))).ToHaveCountAsync(0);
    }

    [Test, Retry(2)]
    [Category("Smoke")]
    public async Task LoginWithUsernameOnlyForwardsToHomePage()
    {
        var employee = await SeedDirectoryEmployeeAsync();
        await EnsureAnonymousHomeAsync();
        await TakeScreenshotAsync(1);
        await Click(nameof(LoginLink.Elements.LoginLink));
        await Page.WaitForURLAsync("**/login");
        await TakeScreenshotAsync(2);
        await SelectDirectoryEmployeeAsync(employee.UserName);
        await TakeScreenshotAsync(3);
        await Click(nameof(Login.Elements.LoginButton));
        var welcomeTextLocator = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        await Expect(welcomeTextLocator).ToBeVisibleAsync();
        await TakeScreenshotAsync(4);
        await Expect(welcomeTextLocator).ToHaveTextAsync($"Welcome {employee.UserName}!");
        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToHaveCountAsync(0);
    }

    [Test, Retry(2)]
    public async Task Should_ShowLovejoyShortcut_OnLogin_WithoutSelectingMember()
    {
        await Page.GotoAsync("/login");

        var shortcut = Page.GetByTestId(nameof(Login.Elements.LovejoyShortcut));
        await shortcut.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 90_000
        });

        await Expect(shortcut).ToBeVisibleAsync();
        await Expect(shortcut).ToHaveTextAsync("Log in as Timothy Lovejoy");
    }

    [Test, Retry(2)]
    public async Task Should_LoginAsTlovejoy_WhenLovejoyShortcutClicked()
    {
        await Page.GotoAsync("/login");

        var shortcut = Page.GetByTestId(nameof(Login.Elements.LovejoyShortcut));
        await shortcut.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 90_000
        });

        await Click(nameof(Login.Elements.LovejoyShortcut));

        var welcomeTextLocator = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        await Expect(welcomeTextLocator).ToBeVisibleAsync();
        await Expect(welcomeTextLocator).ToHaveTextAsync("Welcome tlovejoy!");
        await Expect(Page.GetByTestId(nameof(Logout.Elements.UserMenuToggle))).ToBeVisibleAsync();
    }

    [Test, Retry(2)]
    public async Task Should_RetainWelcomeTlovejoy_WhenPageReloadedAfterLovejoyLogin()
    {
        await LoginAsLovejoyViaShortcutAsync();

        await Page.ReloadAsync();
        var welcomeText = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        await Expect(welcomeText).ToBeVisibleAsync();

        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText)))
            .ToHaveTextAsync("Welcome tlovejoy!");
        await Expect(Page.GetByTestId(nameof(Logout.Elements.UserMenuToggle))).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToHaveCountAsync(0);
        await Expect(Page.GetByTestId(nameof(NavMenu.Elements.NewWorkOrder))).ToBeVisibleAsync();
    }

    [Test, Retry(2)]
    public async Task Should_RetainWelcomeTlovejoy_WhenHardNavigatingHomeAfterLovejoyLogin()
    {
        await LoginAsLovejoyViaShortcutAsync();

        await Page.GotoAsync(ServerFixture.ApplicationBaseUrl + "/");

        var welcomeText = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        await Expect(welcomeText).ToBeVisibleAsync();
        await Expect(welcomeText)
            .ToHaveTextAsync("Welcome tlovejoy!");
        await Expect(Page.GetByTestId(nameof(Logout.Elements.UserMenuToggle))).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToHaveCountAsync(0);
    }

    [Test, Retry(2)]
    public async Task Should_RetainWelcomeTlovejoy_WhenHardNavigatingHomeAfterHealthcheck()
    {
        await LoginAsLovejoyViaShortcutAsync();

        await Page.GotoAsync(ServerFixture.ApplicationBaseUrl + "/_healthcheck");
        var pageContent = Page.Locator("body");
        await pageContent.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });

        await Page.GotoAsync(ServerFixture.ApplicationBaseUrl + "/");
        var welcomeText = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        await Expect(welcomeText).ToBeVisibleAsync();

        await Expect(welcomeText)
            .ToHaveTextAsync("Welcome tlovejoy!");
        await Expect(Page.GetByTestId(nameof(Logout.Elements.UserMenuToggle))).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToHaveCountAsync(0);
    }

    [Test, Retry(2)]
    public async Task Should_ShowLogin_WhenHardNavigatingHomeAfterLogout()
    {
        await LoginAsLovejoyViaShortcutAsync();

        await LogoutViaUserMenu();
        await Page.WaitForURLAsync("**/login");

        var loginLink = Page.GetByTestId(nameof(LoginLink.Elements.LoginLink));
        await Expect(loginLink).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText))).ToHaveCountAsync(0);
        (await GetPersistedUsernameAsync()).ShouldBeNull();

        await Page.GotoAsync(ServerFixture.ApplicationBaseUrl + "/");
        await Expect(loginLink).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText))).ToHaveCountAsync(0);
        (await GetPersistedUsernameAsync()).ShouldBeNull();
    }

    [Test, Retry(2)]
    public async Task Should_ClearLocalStorage_AndShowLogin_ImmediatelyAfterLogout_BeforeHardNavigation()
    {
        await LoginAsLovejoyViaShortcutAsync();

        var logoutControl = Page.GetByTestId(nameof(Logout.Elements.LogoutLink));
        var tagName = await logoutControl.EvaluateAsync<string>("el => el.tagName.toLowerCase()");
        tagName.ShouldBe("button");
        await Expect(logoutControl).ToHaveAttributeAsync("type", "button");

        await LogoutViaUserMenu();
        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText))).ToHaveCountAsync(0);
        (await GetPersistedUsernameAsync()).ShouldBeNull();
    }

    [Test, Retry(2)]
    public async Task Should_RemainAnonymous_WhenHardNavigatingHomeAfterHealthcheckAfterLogout()
    {
        await LoginAsLovejoyViaShortcutAsync();
        await LogoutViaUserMenu();
        await Page.WaitForURLAsync("**/login");
        (await GetPersistedUsernameAsync()).ShouldBeNull();

        await Page.GotoAsync(ServerFixture.ApplicationBaseUrl + "/_healthcheck");
        var pageContent = Page.Locator("body");
        await pageContent.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });

        await Page.GotoAsync(ServerFixture.ApplicationBaseUrl + "/");
        var loginLink = Page.GetByTestId(nameof(LoginLink.Elements.LoginLink));
        await Expect(loginLink).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText))).ToHaveCountAsync(0);
        (await GetPersistedUsernameAsync()).ShouldBeNull();
    }

    [Test, Retry(2)]
    public async Task Should_PersistSecondUser_NotTlovejoy_WhenSwitchingUserAfterLogout()
    {
        var other = await SeedDirectoryEmployeeAsync("Grounds", DirectoryFirstLastName);
        await LoginAsLovejoyViaShortcutAsync();
        await LogoutViaUserMenu();
        await Page.WaitForURLAsync("**/login");
        (await GetPersistedUsernameAsync()).ShouldBeNull();
        await EnsureAnonymousHomeAsync();
        await Click(nameof(LoginLink.Elements.LoginLink));
        await Page.WaitForURLAsync("**/login");
        await SelectDirectoryEmployeeAsync(other.UserName);
        await Click(nameof(Login.Elements.LoginButton));
        await ExpectWelcomeAsync(other.UserName);
        (await GetPersistedUsernameAsync()).ShouldBe(other.UserName);
        await Page.GotoAsync(ServerFixture.ApplicationBaseUrl + "/");
        await ExpectWelcomeAsync(other.UserName);
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText)))
            .Not.ToHaveTextAsync("Welcome tlovejoy!");
        (await GetPersistedUsernameAsync()).ShouldBe(other.UserName);
    }

    [Test, Retry(2)]
    public async Task Should_ShowHelperTextBelowMemberDropdown()
    {
        var employee = await SeedDirectoryEmployeeAsync();
        await Page.GotoAsync("/login");

        await WaitForEmployeeOptionAsync(employee.UserName);

        var helperText = Page.Locator("small.form-text.text-muted");
        await Expect(helperText).ToBeVisibleAsync();
        await Expect(helperText).ToHaveTextAsync("Not listed? Ask the church office to add you.");
    }

    private async Task LoginAsLovejoyViaShortcutAsync()
    {
        await Page.GotoAsync("/login");

        var shortcut = Page.GetByTestId(nameof(Login.Elements.LovejoyShortcut));
        await shortcut.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 90_000
        });

        await Click(nameof(Login.Elements.LovejoyShortcut));

        var welcomeText = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        await Expect(welcomeText).ToBeVisibleAsync();
        await Expect(welcomeText)
            .ToHaveTextAsync("Welcome tlovejoy!");
    }

    private async Task EnsureAnonymousHomeAsync()
    {
        await Page.GotoAsync("/");
        var userMenuToggle = Page.GetByTestId(nameof(Logout.Elements.UserMenuToggle));
        var loginLink = Page.GetByTestId(nameof(LoginLink.Elements.LoginLink));
        try
        {
            await userMenuToggle.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 5_000 });
        }
        catch (TimeoutException)
        {
            await loginLink.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });
        }

        var logoutLink = Page.GetByTestId(nameof(Logout.Elements.LogoutLink));
        if (await logoutLink.CountAsync() > 0)
        {
            await OpenUserMenu();
            await logoutLink.ClickAsync();
            await Page.WaitForURLAsync("**/");
        }

        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToBeVisibleAsync();
    }

    private async Task<string?> GetPersistedUsernameAsync() =>
        await Page.EvaluateAsync<string?>(
            "() => localStorage.getItem('bootcamp.userSession.username')");

    /// <summary>
    /// Regression (#9086): Lovejoy shortcut must await the in-flight EmployeeGetAllQuery
    /// so an early click still authenticates as tlovejoy once employees load.
    /// </summary>
    [Test, Retry(2)]
    public async Task Should_LoginAsTlovejoy_WhenLovejoyClickedBeforeEmployeesLoaded()
    {
        await DelayEmployeeGetAllAsync(1_000);
        await Page.GotoAsync("/login");
        var shortcut = Page.GetByTestId(nameof(Login.Elements.LovejoyShortcut));
        await shortcut.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 90_000
        });
        var employeeOptions = Page.GetByTestId(nameof(Login.Elements.User))
            .Locator("option[value]:not([value=''])");
        await Expect(employeeOptions).ToHaveCountAsync(0);
        await Click(nameof(Login.Elements.LovejoyShortcut));
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText))).ToHaveTextAsync(
            "Welcome tlovejoy!",
            new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });
    }

    /// <summary>Chooses <paramref name="userName"/> in the login User list; Select waits for its option first.</summary>
    private Task SelectDirectoryEmployeeAsync(string userName) =>
        Select(nameof(Login.Elements.User), userName);

    private async Task ExpectWelcomeAsync(string userName)
    {
        var welcomeText = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        await Expect(welcomeText).ToBeVisibleAsync();
        await Expect(welcomeText).ToHaveTextAsync($"Welcome {userName}!");
    }

    private async Task DelayEmployeeGetAllAsync(int delayMs)
    {
        await Page.RouteAsync("**/*blazor-wasm-single-api*", async route =>
        {
            if (string.Equals(route.Request.Method, "POST", StringComparison.OrdinalIgnoreCase)
                && (route.Request.PostData ?? string.Empty).Contains("EmployeeGetAllQuery", StringComparison.Ordinal))
            {
                await Task.Delay(delayMs);
            }

            await route.ContinueAsync();
        });
    }
}
