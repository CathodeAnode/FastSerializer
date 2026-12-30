using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CathodeAnode.FastSerializer.Generator
{
    [Generator]
    public sealed class FastSerializableGenerator : IIncrementalGenerator
    {
        internal const string AttributeName = "CathodeAnode.FastSerializer.FastSerializableAttribute";

        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValuesProvider<INamedTypeSymbol> types = context.SyntaxProvider.ForAttributeWithMetadataName(
                AttributeName,
                static (node, _) => node is TypeDeclarationSyntax,
                static (context, _) => (INamedTypeSymbol)context.TargetSymbol);

            IncrementalValueProvider<TypeClassifier> classifiers = context.CompilationProvider.Select(
                static (compilation, _) => new TypeClassifier(compilation));

            context.RegisterSourceOutput(types.Combine(classifiers),
                static (output, input) => Generate(output, input.Left, input.Right));
        }

        private static void Generate(SourceProductionContext context, INamedTypeSymbol type, TypeClassifier classifier)
        {
            DiagnosticDescriptor? error = Validate(type);
            if (error is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(error, type.Locations[0], type.Name));
                return;
            }

            string? source = TypeEmitter.Emit(type, context, classifier);
            if (source is not null)
            {
                context.AddSource($"{type}.FastSerializable.g.cs", SourceText.From(source, Encoding.UTF8));
            }
        }

        private static DiagnosticDescriptor? Validate(INamedTypeSymbol type)
        {
            if (type.ContainingType is not null)
            {
                return Diagnostics.NestedTypeNotSupported;
            }

            if (type.IsGenericType)
            {
                return Diagnostics.GenericTypeNotSupported;
            }

            if (type.IsAbstract || type.IsRefLikeType || type.IsRecord || type.IsStatic)
            {
                return Diagnostics.UnsupportedType;
            }

            foreach (SyntaxReference reference in type.DeclaringSyntaxReferences)
            {
                if (reference.GetSyntax() is not TypeDeclarationSyntax declaration ||
                    !declaration.Modifiers.Any(SyntaxKind.PartialKeyword))
                {
                    return Diagnostics.MustBePartial;
                }
            }

            // The generated method is part of the class and can call a private constructor.
            if (!type.IsValueType && !type.InstanceConstructors.Any(c => c.Parameters.Length == 0))
            {
                return Diagnostics.MissingParameterlessConstructor;
            }

            return null;
        }
    }
}
