namespace Catel.Analyzers.Tests
{
    using Catel.Analyzers;
    using Gu.Roslyn.Asserts;
    using NUnit.Framework;

    [TestFixture]
    public class CTL0001DiagnosticFacts
    {
        private static readonly MethodsAnalyzer Analyzer = new();
        private static readonly ExpectedDiagnostic ExpectedDiagnostic = ExpectedDiagnostic.Create(Descriptors.CTL0001_UseDispatcherServiceInvokeTaskAsyncForTasks);

        [Test]
        public void Valid_NoCode()
        {
            var before = string.Empty;

            RoslynAssert.Valid(Analyzer, before);
        }

        [Test]
        public void Valid_Code_01()
        {
            var before = @"
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Catel.MVVM;
    using Catel.Services;

    namespace MyWpfApp
    {
        public class MyViewModel : ViewModelBase
        {
            private readonly IDispatcherService _dispatcherService;

            public MyViewModel(IDispatcherService dispatcherService)
            {
                _dispatcherService = dispatcherService;
            }

            protected override async Task InitializeAsync()
            {
                await _dispatcherService.InvokeTaskAsync(async () => { });
            }
        }
    }";

            Solution.Verify<MethodsAnalyzer>(analyzer => RoslynAssert.NoAnalyzerDiagnostics(analyzer, Descriptors.CTL0001_UseDispatcherServiceInvokeTaskAsyncForTasks, before));
        }

        [Test]
        public void Valid_Code_02()
        {
            var before = @"
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Catel.MVVM;
    using Catel.Services;

    namespace MyWpfApp
    {
        public class MyViewModel : ViewModelBase
        {
            private readonly IDispatcherService _dispatcherService;

            public MyViewModel(IDispatcherService dispatcherService)
            {
                _dispatcherService = dispatcherService;
            }

            protected override async Task InitializeAsync()
            {
                await _dispatcherService.InvokeAsync(() => { });
            }
        }
    }";

            Solution.Verify<MethodsAnalyzer>(analyzer => RoslynAssert.NoAnalyzerDiagnostics(analyzer, Descriptors.CTL0001_UseDispatcherServiceInvokeTaskAsyncForTasks, before));
        }

        [Test]
        public void Invalid_Code_01()
        {
            var before = @"
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Catel.MVVM;
    using Catel.Services;

    namespace MyWpfApp
    {
        public class MyViewModel : ViewModelBase
        {
            private readonly IDispatcherService _dispatcherService;

            public MyViewModel(IDispatcherService dispatcherService)
            {
                _dispatcherService = dispatcherService;
            }

            protected override async Task InitializeAsync()
            {
                await ↓_dispatcherService.InvokeAsync(async () => { });
            }
        }
    }";

            Solution.Verify<MethodsAnalyzer>(analyzer => RoslynAssert.Diagnostics(analyzer, ExpectedDiagnostic, before));
        }

        [Test]
        public void Invalid_Code_02()
        {
            var before = @"
    using System.Threading;
    using System.Threading.Tasks;
    using Catel;
    using Catel.MVVM;
    using Catel.Services;

    namespace MyWpfApp
    {
        public class MyViewModel : ViewModelBase
        {
            public IDispatcherService DispatcherService { get; private set; }

            public MyViewModel(IDispatcherService dispatcherService)
            {
                DispatcherService = dispatcherService;
            }

            protected async Task MyMethod(object project)
            {
                Argument.IsNotNull(() => project);

                await ↓DispatcherService.InvokeAsync(async () =>
                {
                    // some code here
                });
            }
        }
    }";

            Solution.Verify<MethodsAnalyzer>(analyzer => RoslynAssert.Diagnostics(analyzer, ExpectedDiagnostic, before));
        }

        [Test]
        public void Valid_Unrelated_InvokeAsync()
        {
            var before = @"
    using System;
    using System.Threading.Tasks;

    class Component
    {
        protected Task InvokeAsync(Func<Task> work) => work();

        async Task RenderAsync()
        {
            await InvokeAsync(async () => await Task.Delay(1));
            await this.InvokeAsync(async () => await Task.Delay(1));
        }
    }";

            Solution.Verify<MethodsAnalyzer>(analyzer => RoslynAssert.NoAnalyzerDiagnostics(analyzer, Descriptors.CTL0001_UseDispatcherServiceInvokeTaskAsyncForTasks, before));
        }

        [Test]
        public void Valid_Similarly_Named_Interface()
        {
            var before = @"
    using System;
    using System.Threading.Tasks;

    namespace Other.Services
    {
        interface IDispatcherService
        {
            Task InvokeAsync(Func<Task> work);
        }

        class Example
        {
            async Task RunAsync(IDispatcherService dispatcher)
            {
                await dispatcher.InvokeAsync(async () => await Task.Delay(1));
            }
        }
    }";

            Solution.Verify<MethodsAnalyzer>(analyzer => RoslynAssert.NoAnalyzerDiagnostics(analyzer, Descriptors.CTL0001_UseDispatcherServiceInvokeTaskAsyncForTasks, before));
        }

        [Test]
        public void Invalid_Derived_Dispatcher_Interface()
        {
            var before = @"
    using System.Threading.Tasks;
    using Catel.Services;

    interface ICustomDispatcher : IDispatcherService { }

    class Example
    {
        async Task RunAsync(ICustomDispatcher dispatcher)
        {
            await ↓dispatcher.InvokeAsync(async () => await Task.Delay(1));
        }
    }";

            Solution.Verify<MethodsAnalyzer>(analyzer => RoslynAssert.Diagnostics(analyzer, ExpectedDiagnostic, before));
        }

        [Test]
        public void Invalid_Generic_Dispatcher_Constraint()
        {
            var before = @"
    using System.Threading.Tasks;
    using Catel.Services;

    class Example
    {
        async Task RunAsync<T>(T dispatcher) where T : IDispatcherService
        {
            await ↓dispatcher.InvokeAsync(async () => await Task.Delay(1));
        }
    }";

            Solution.Verify<MethodsAnalyzer>(analyzer => RoslynAssert.Diagnostics(analyzer, ExpectedDiagnostic, before));
        }

        [Test]
        public void Invalid_Concrete_Dispatcher()
        {
            var before = @"
    using System.Threading.Tasks;
    using Catel.Services;

    class Example
    {
        async Task RunAsync(DispatcherService dispatcher)
        {
            await ↓dispatcher.InvokeAsync(async () => await Task.Delay(1));
        }
    }";

            Solution.Verify<MethodsAnalyzer>(analyzer => RoslynAssert.Diagnostics(analyzer, ExpectedDiagnostic, before));
        }

        [Test]
        public void Invalid_Implicit_Dispatcher_Receiver()
        {
            var before = @"
    using System.Threading.Tasks;
    using Catel.Services;
    using Microsoft.Extensions.Logging;

    abstract class CustomDispatcher : DispatcherService
    {
        protected CustomDispatcher(ILogger<DispatcherService> logger, IDispatcherProviderService provider)
            : base(logger, provider) { }

        async Task RunAsync()
        {
            await ↓InvokeAsync(async () => await Task.Delay(1));
        }
    }";

            Solution.Verify<MethodsAnalyzer>(analyzer => RoslynAssert.Diagnostics(analyzer, ExpectedDiagnostic, before));
        }

        [Test]
        public void Invalid_Conditional_Dispatcher_Receiver()
        {
            var before = @"
    using System.Threading.Tasks;
    using Catel.Services;

    class Example
    {
        void Run(IDispatcherService dispatcher)
        {
            _ = dispatcher?↓.InvokeAsync(async () => await Task.Delay(1));
        }
    }";

            Solution.Verify<MethodsAnalyzer>(analyzer => RoslynAssert.Diagnostics(analyzer, ExpectedDiagnostic, before));
        }
    }
}
