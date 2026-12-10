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

using Microsoft.VisualStudio.TestPlatform.ObjectModel;
using MSTestX.UnitTestRunner.Views;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TestAppRunner.ViewModels;
using Microsoft.Maui.ApplicationModel.DataTransfer;

#if MAUI
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;
#else
using Xamarin.Forms;
using Xamarin.Forms.Xaml;
#endif

namespace TestAppRunner.Views
{
    /// <summary>
    /// Shows the results for a single test
    /// </summary>
	[XamlCompilation(XamlCompilationOptions.Compile)]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public partial class ItemDetailPage : ContentPage
    {
        internal ItemDetailPage(TestResultVM vm)
        {
            this.BindingContext = vm;
            InitializeComponent();
            loopIterationLabel.BindingContext = TestRunnerVM.Instance;
            startStopButton.BindingContext = TestRunnerVM.Instance;
            runUntilFailureButton.BindingContext = TestRunnerVM.Instance;
        }

        private async void Button_Clicked(object sender, EventArgs e)
        {
            if (!TestRunnerVM.Instance.IsBusy)
            {
                try
                {
                    await TestRunnerVM.Instance.Run(new[] { ((TestResultVM)BindingContext).Test });
                }
                catch (Exception ex)
                {
                    Logger.Log($"Run command failed: {ex}");
                    await DisplayAlertAsync("Test Run Error", ex.Message, "OK");
                }
            }
        }

        private async void RunUntilFailureButton_Clicked(object sender, EventArgs e)
        {
            if (TestRunnerVM.Instance.IsBusy)
            {
                TestRunnerVM.Instance.Cancel();
            }
            else
            {
                try
                {
                    await TestRunnerVM.Instance.RunUntilFailure(new[] { ((TestResultVM)BindingContext).Test });
                }
                catch (Exception ex)
                {
                    Logger.Log($"Run-until-failure command failed: {ex}");
                    await DisplayAlertAsync("Test Run Error", ex.Message, "OK");
                }
            }
        }

        private async void list_ItemSelected(object sender, SelectionChangedEventArgs args)
        {
            var item = args.CurrentSelection?.FirstOrDefault() as TestResult;
            if (item == null)
                return;
            await Navigation.PushAsync(new ItemDetailPage(new TestResultVM(item.TestCase) { Result = item }));

            // Manually deselect item.
            (sender as CollectionView).SelectedItem = null;
        }

        private async void attachment_Selected(object sender, SelectionChangedEventArgs e)
        {
            var attachment = e.CurrentSelection?.FirstOrDefault() as UriDataAttachment;
            if (attachment != null)
            {
                await Navigation.PushAsync(new AttachmentPage(attachment));
            }

            // Manually deselect item.
            (sender as CollectionView).SelectedItem = null;
        }

        private async void copyButton_Clicked(object sender, EventArgs e)
        {
            if (!(BindingContext is TestResultVM vm))
                return;

            try
            {
                copyButton.IsEnabled = false;
                StringBuilder sb = new StringBuilder();

                sb.AppendLine("# Test Name\n");
                sb.AppendLine($"Test: {vm.DisplayName}");
                sb.AppendLine($"Class: {vm.ClassName}");

                if (vm.Result != null)
                {
                    sb.AppendLine($"Outcome: {vm.Result?.Outcome}");
                    sb.AppendLine($"Duration: {vm.Result?.Duration}\n");

                    if (vm.Result.Messages.Count > 0)
                    {
                        sb.AppendLine("# Messsages\n");
                        foreach (var msg in vm.Result.Messages)
                            sb.AppendLine(msg.Text.Trim());

                        sb.AppendLine("\n\n");
                    }

                    if (!String.IsNullOrWhiteSpace(vm.Result.ErrorMessage))
                    {
                        sb.AppendLine("# Error Messsage\n");
                        sb.AppendLine(vm.Result.ErrorMessage);
                        sb.AppendLine("\n\n");
                    }

                    if (!String.IsNullOrWhiteSpace(vm.Result.ErrorStackTrace))
                    {
                        sb.AppendLine("# Stack Trace\n");
                        sb.AppendLine(vm.Result.ErrorStackTrace);
                        sb.AppendLine("\n\n");
                    }
                }

                var text = sb.ToString();
                if (!string.IsNullOrEmpty(text))
                {
                    await Clipboard.SetTextAsync(text);
                }
            }
            finally
            {
                copyButton.Text = "Copied!";
                await Task.Delay(1000);
                copyButton.Text = "Copy";
                copyButton.IsEnabled = true;
            }
        }
    }

    /// <summary>
    /// Internal use
    /// </summary>
    public class AttachmentNameConverter : IValueConverter
    {
        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is UriDataAttachment uda)
            {
                return uda.Uri.OriginalString.Split('\\', '/').LastOrDefault();
            }
            return value;
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
