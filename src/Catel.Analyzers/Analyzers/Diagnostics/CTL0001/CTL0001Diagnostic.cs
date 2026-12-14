namespace Catel.Analyzers
{
    using System.Linq;
    using Gu.Roslyn.AnalyzerExtensions;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;
    using Microsoft.CodeAnalysis.Diagnostics;
    using Microsoft.CodeAnalysis.Operations;

    public class CTL0001Diagnostic : DiagnosticBase
    {
        public override void HandleSyntaxNode(SyntaxNodeAnalysisContext context)
        {
            var methodSymbol = context.ContainingSymbol as IMethodSymbol;
            if (methodSymbol is null)
            {
                return;
            }

            if (context.CancellationToken.IsCancellationRequested)
            {
                return;
            }

            var expression = context.Node as InvocationExpressionSyntax;
            if (expression is null)
            {
                return;
            }

            if (context.CancellationToken.IsCancellationRequested)
            {
                return;
            }

            var validTarget = expression.ArgumentList is { }
                && expression.TryGetMethodName(out var name) && name == KnownSymbols.Catel_MVVM.IDispatcherService.InvokeAsync.Name;

            if (!validTarget || expression.ArgumentList is null)
            {
                return;
            }

            var dispatcherServiceType = context.Compilation.GetTypeByMetadataName(KnownSymbols.Catel_MVVM.IDispatcherService.FullName);
            var receiverType = (context.SemanticModel.GetOperation(expression, context.CancellationToken) as IInvocationOperation)?.Instance?.Type;
            if (dispatcherServiceType is null || receiverType is null ||
                !IsDispatcherServiceType(receiverType, dispatcherServiceType))
            {
                return;
            }

            if (context.CancellationToken.IsCancellationRequested)
            {
                return;
            }

            // TODO: Optimize performance by different check for async

            // Check if async () is being used
            var firstArgument = expression.ArgumentList.Arguments.FirstOrDefault();
            if (firstArgument is null || !firstArgument.ToString().StartsWith("async"))
            {
                return;
            }

            context.ReportDiagnostic(
                Diagnostic.Create(
                    Descriptors.CTL0001_UseDispatcherServiceInvokeTaskAsyncForTasks,
                    expression.GetLocation()));
        }

        private static bool IsDispatcherServiceType(ITypeSymbol type, INamedTypeSymbol dispatcherServiceType)
        {
            if (SymbolEqualityComparer.Default.Equals(type, dispatcherServiceType) ||
                type.AllInterfaces.Any(x => SymbolEqualityComparer.Default.Equals(x, dispatcherServiceType)))
            {
                return true;
            }

            return type is ITypeParameterSymbol typeParameter &&
                   typeParameter.ConstraintTypes.Any(x => IsDispatcherServiceType(x, dispatcherServiceType));
        }
    }
}
