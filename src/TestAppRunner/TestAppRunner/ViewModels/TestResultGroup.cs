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
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Microsoft.Maui.ApplicationModel;
#if MAUI
using Microsoft.Maui.Controls;
#else
using Xamarin.Forms;
#endif


namespace TestAppRunner.ViewModels
{
    internal class TestResultGroup : List<TestResultVM>, INotifyPropertyChanged
    {
        public TestResultGroup(string group, IEnumerable<TestResultVM> tests) : base(tests.OrderBy(t=>t.Test.FullyQualifiedName))
        {
            Group = group ?? "<None>";
            foreach (var t in tests)
            {
                t.PropertyChanged += Test_PropertyChanged;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void Test_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(TestResultVM.Result))
            {
                OnPropertyChanged(nameof(PassedTests), nameof(FailedTests), nameof(SkippedTests), nameof(NotRunTests), nameof(TestStatus), nameof(Percentage), nameof(Outcome));
            }
            else if(e.PropertyName == nameof(TestResultVM.Outcome))
            {
                OnPropertyChanged(nameof(IsInProgress));
            }
        }

        public void OnPropertyChanged(params string[] propertyNames)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    foreach (var p in propertyNames)
                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"TestResultGroup property notification failed: {ex}");
                }
            });
        }

        public TestOutcome Outcome
        {
            get
            {
                if (FailedTests > 0) return TestOutcome.Failed;
                if (SkippedTests == Count) return TestOutcome.Skipped;
                if (PassedTests + SkippedTests == Count) return TestOutcome.Passed;
                return TestOutcome.None;
            }
        }

        public string Group { get; }

        public int PassedTests => this.Where(t => t.Result?.Outcome == TestOutcome.Passed).Count();

        public int FailedTests => this.Where(t => t.Result?.Outcome == TestOutcome.Failed).Count();

        public int SkippedTests => this.Where(t => t.Result?.Outcome == TestOutcome.Skipped).Count();

        public int NotRunTests => this.Where(t => t.Result == null).Count();

        public double Percentage => this.Any(t=>t.Result?.Outcome == TestOutcome.Passed) ? (int)(PassedTests * 100d / (FailedTests + PassedTests)) : 0;

        public string TestStatus => $"{PassedTests} passed. {FailedTests} failed. {SkippedTests} skipped. {NotRunTests} not run. {Percentage.ToString("0")}%";

        public bool IsInProgress => this.Any(t => t.Outcome == Microsoft.VisualStudio.TestTools.UnitTesting.UnitTestOutcome.InProgress);
    }
}
