// Copyright 2026 Esri
// 
// Licensed under the Apache License Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// 
//     http://www.apache.org/licenses/LICENSE-2.0
// 
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

#nullable enable
using Microsoft.VisualStudio.TestPlatform.ObjectModel;
using System;
using System.Collections.Generic;
using TestAppRunner;
using TestAppRunner.ViewModels;
using TestAppRunner.Views;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;
using Microsoft.VisualStudio.TestPlatform.ObjectModel.Adapter;

[assembly: XamlCompilation (XamlCompilationOptions.Compile)]
namespace MSTestX
{
    /// <summary>
    /// The .NET MAUI Test Runner Application
    /// </summary>
    public partial class RunnerApp : Application
    {
        internal static string AppTheme = "light";
#if MAUI
        private bool isInitialized;

        /// <summary>
        /// Initializes a new instance of the test runner app
        /// </summary>
        public RunnerApp()
#else
        /// <summary>
        /// Initializes a new instance of the test runner app
        /// </summary>
        /// <param name="settings">Test options</param>
        public RunnerApp(TestOptions settings = null)
#endif
        {
            InitializeComponent();
            ApplyTheme(RequestedTheme);
            RequestedThemeChanged += (s, e) => Dispatcher.Dispatch(() => ApplyTheme(e.RequestedTheme));
            TestRunnerVM.Instance.HostApp = this;
#if !MAUI
            TestRunnerVM.Instance.Settings = settings ?? new TestOptions();
            TestRunnerVM.Instance.Initialize();
#endif            
            var navigationPage = new NavigationPage(new AllTestsPage());
            // Without explicit colors the bar background stays light while the native
            // title text follows the OS theme, leaving white-on-white titles in dark mode.
            navigationPage.SetDynamicResource(NavigationPage.BarBackgroundColorProperty, "backgroundColor");
            navigationPage.SetDynamicResource(NavigationPage.BarTextColorProperty, "foregroundColor");
            MainPage = navigationPage;

#if MAUI
#if __ANDROID__
            TestRunStarted += (a, testCases) => { Dispatcher.Dispatch(() => Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.AddFlags(Android.Views.WindowManagerFlags.KeepScreenOn)); };
            TestRunCompleted += (a, results) => { Dispatcher.Dispatch(() => Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.ClearFlags(Android.Views.WindowManagerFlags.KeepScreenOn)); };
#elif __IOS__
            TestRunStarted += (a, testCases) => { Dispatcher.Dispatch(() => UIKit.UIApplication.SharedApplication.IdleTimerDisabled = true); };
            TestRunCompleted += (a, results) => { Dispatcher.Dispatch(() => UIKit.UIApplication.SharedApplication.IdleTimerDisabled = false); };
#endif
#endif
        }
#if MAUI
        /// <summary>
        /// Starts the test run test discovery with the provided test options.
        /// </summary>
        /// <param name="settings"></param>
        public void Initialize(TestOptions? settings = null)
        {
            if (isInitialized)
                return;
            isInitialized = true;
            TestRunnerVM.Instance.Settings = settings ?? new TestOptions();
            TestRunnerVM.Instance.Initialize();
        }
#endif
        public IRunSettings? TestRunSettings => TestRunnerVM.Instance.Settings;

        /// <summary>
        /// Swaps the application resources to the light or dark theme. Pages reference
        /// theme colors with DynamicResource, so they update without being recreated.
        /// </summary>
        private void ApplyTheme(Microsoft.Maui.ApplicationModel.AppTheme theme)
        {
            bool isDark = theme == Microsoft.Maui.ApplicationModel.AppTheme.Dark;
            if (isDark && Resources is Styles.DarkTheme || !isDark && Resources is Styles.DefaultTheme)
                return;
            Resources = isDark ? new Styles.DarkTheme() : new Styles.DefaultTheme();
            AppTheme = isDark ? "dark" : "light";
        }

        /// <summary>
        /// Navigate to a page with a custom set of tests.
        /// </summary>
        /// <param name="name">Page name</param>
        /// <param name="testCases">List of tests</param>
        protected void NavigateToTestList(string name, IEnumerable<TestCase> testCases)
        {
            var cases = TestRunnerVM.Instance.Tests.IntersectBy(testCases, (t) => t.Test).ToArray();
            TestResultGroup group = new TestResultGroup(name, cases);
            _ = MainPage?.Navigation.PushAsync(new TestRunPage(group));
        }

        /// <summary>
        /// Called when the settings menu is opened
        /// </summary>
        protected internal virtual void OnSettingsMenuLoaded(List<Tuple<string, Action>> menuItems)
        {
        }
        
        /// <inheritdoc />
        protected override void OnStart()
        {
            // Handle when your app starts
        }

        /// <inheritdoc />
        protected override void OnSleep()
        {
            // Handle when your app sleeps
        }

        /// <inheritdoc />
        protected override void OnResume()
        {
            // Handle when your app resumes
        }

        /// <summary>
        /// Runs a set of tests
        /// </summary>
        /// <param name="testCases"></param>
        /// <param name="settings"></param>
        /// <returns></returns>
        public System.Threading.Tasks.Task<IEnumerable<TestResult>> RunTestsAsync(IEnumerable<TestCase> testCases, Microsoft.VisualStudio.TestPlatform.ObjectModel.Adapter.IRunSettings? settings = null)
        {
            return TestRunnerVM.Instance.Run(testCases, settings ?? TestRunnerVM.Instance.Settings);
        }

        /// <summary>
        /// Requests cancellation of the active test run, including run until failure.
        /// A test already executing may finish before the run stops. Does nothing when idle.
        /// </summary>
        public void CancelTestRun() => TestRunnerVM.Instance.Cancel();

        /// <summary>
        /// Gets a list of tests discovered
        /// </summary>
        protected IEnumerable<TestCase> TestCases => TestRunnerVM.Instance.Tests.Select(t => t.Test);

        internal void RaiseTestRunStarted(IEnumerable<TestCase> tests) => TestRunStarted?.Invoke(this, tests);

        internal void RaiseTestRunCompleted(IEnumerable<TestResult> results) => TestRunCompleted?.Invoke(this, results);

        internal void RaiseTestsDiscovered(IEnumerable<TestCase> results) => TestsDiscovered?.Invoke(this, results);

        /// <summary>
        /// Raised when a test run has started
        /// </summary>
        public event EventHandler<IEnumerable<TestCase>>? TestRunStarted;

        /// <summary>
        /// Raised when a test run has completed
        /// </summary>
        public event EventHandler<IEnumerable<TestResult>>? TestRunCompleted;

        /// <summary>
        /// Raised when all tests have been discovered
        /// /// </summary>
        public event EventHandler<IEnumerable<TestCase>>? TestsDiscovered;
    }
}