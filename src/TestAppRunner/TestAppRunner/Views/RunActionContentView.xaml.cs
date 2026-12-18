using TestAppRunner.ViewModels;

namespace TestAppRunner.Views;

/// <summary>
/// Content view that provides buttons to run tests or run until failure for a group of tests
/// </summary>
[XamlCompilation(XamlCompilationOptions.Compile)]
[System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
public partial class RunActionContentView : ContentView
{
    private bool cancelIfBusy = true;

    /// <summary>
    /// Gets or sets a value indicating whether a busy operation is canceled.
    /// </summary>
    public bool CancelIfBusy
    {
        get => cancelIfBusy;
        set
        {
            cancelIfBusy = value;
            OnPropertyChanged(nameof(CancelIfBusy));
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether an alert is displayed when an error occurs.
    /// </summary>
    public bool ShowAlertOnError { get; set; } = true;
    private List<TestResultVM> _tests = new();
    internal List<TestResultVM> Tests { get => _tests ?? (_tests = new()); set => _tests = value; }

    /// <summary>
    /// Initializes a new instance of the <see cref="RunActionContentView"/> class.
    /// </summary>
    public RunActionContentView()
    {
        InitializeComponent();
        this.Loaded += RunActionContentView_Loaded;
    }

    private void RunActionContentView_Loaded(object sender, EventArgs e)
    {
        if (this.Tests.Count == 0)
            return;

        if (this.Tests.Count == 1)
        {
            startStopButton.Text = "Run";
        }
        else
        {
            startStopButton.Text = "Run Tests";
        }
    }

    private async Task DisplayAlertAsync(string title, string message, string cancel)
    {
        var page = this.Parent as ContentPage;
        if (page == null)
            return;
        await page.DisplayAlertAsync(title, message, cancel);
    }

    private async void StartStopButton_Clicked(object sender, EventArgs e)
    {
        if (TestRunnerVM.Instance.IsBusy)
        {
            if (this.CancelIfBusy)
                TestRunnerVM.Instance.Cancel();
            return;
        }

        try
        {

            // all tests
            if (Tests.Count == 0)
                await TestRunnerVM.Instance.Run();
            else
                await TestRunnerVM.Instance.Run(Tests.Select(t => t.Test));
        }
        catch (Exception ex)
        {
            Logger.Log($"Run command failed: {ex}");
            if (this.ShowAlertOnError)
                await DisplayAlertAsync("Test Run Error", ex.Message, "OK");
        }
    }

    private async void RunUntilFailureButton_Clicked(object sender, EventArgs e)
    {
        if (TestRunnerVM.Instance.IsBusy)
        {
            TestRunnerVM.Instance.Cancel();
            return;
        }

        try
        {
            if (this.Tests == null || this.Tests.Count == 0)
                await TestRunnerVM.Instance.RunUntilFailure(TestRunnerVM.Instance.Tests.Select(t => t.Test));
            else
                await TestRunnerVM.Instance.RunUntilFailure(this.Tests.Select(t => t.Test));
        }
        catch (Exception ex)
        {
            Logger.Log($"Run-until-failure command failed: {ex}");
            if (this.ShowAlertOnError)
                await DisplayAlertAsync("Test Run Error", ex.Message, "OK");
        }
    }
}