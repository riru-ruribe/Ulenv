using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text;

namespace ModuleResolverGenerator;

[Generator(LanguageNames.CSharp)]
public sealed class ModuleResolverGenerator : IIncrementalGenerator
{
    const string Ns = "Ulenv";
    const string Atr = "AwakableGenAttribute";
    const string AtrDisp = $"{Ns}.{Atr}";
    const string AtrField = "FieldAwakeAttribute";
    const string AtrFieldDisp = $"{Ns}.{AtrField}";
    const string Mod = "Ulenv.IModuleMap";
    static readonly HashSet<string> inUsings = [], outUsings = [];

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static ctx => ctx.AddSource($"{Ns}.ModuleResolver.cs", PostAtr()));
        var source = context.SyntaxProvider.ForAttributeWithMetadataName(
            AtrDisp,
            static (node, token) => node is ClassDeclarationSyntax,
            static (context, token) => context
        );
        context.RegisterSourceOutput(source, Emit);
    }

    static void Emit(SourceProductionContext context, GeneratorAttributeSyntaxContext source)
    {
        var typeSymbol = (INamedTypeSymbol)source.TargetSymbol;
        var typeNode = (TypeDeclarationSyntax)source.TargetNode;
        var className = typeSymbol.Name;

        var accessibility = typeSymbol.DeclaredAccessibility switch
        {
            Accessibility.Private => "private",
            Accessibility.Protected => "protected",
            Accessibility.Internal => "internal",
            Accessibility.Public => "public",
            _ => null,
        };
        if (string.IsNullOrEmpty(accessibility))
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagDesc.E0001, typeNode.Identifier.GetLocation(), typeSymbol.Name));
            return;
        }

        if (!typeNode.Modifiers.Any(x => x.IsKind(SyntaxKind.PartialKeyword)))
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagDesc.E0002, typeNode.Identifier.GetLocation(), typeSymbol.Name));
            return;
        }

        string lazy = string.Empty, func = string.Empty;
        foreach (var atr in typeSymbol.GetAttributes())
        {
            if (atr?.AttributeClass?.ToDisplayString() == AtrDisp)
            {
                if (atr.ConstructorArguments.Length > 0) lazy = (bool)atr.ConstructorArguments[0].Value! ? "true" : "false";
                if (atr.ConstructorArguments.Length > 1) func = atr.ConstructorArguments[1].Value!.ToString();
                break;
            }
        }

        var args = string.Empty;
        var sb = new StringBuilder();
        foreach (var member in typeSymbol.GetMembers())
        {
            if (member.Name == func)
            {
                if (member is IMethodSymbol m && m.Parameters.Length == 1 && m.Parameters[0].Type.ToDisplayString() == Mod)
                {
                    args = "moduleMap";
                }
                continue;
            }
            foreach (var atr in member.GetAttributes())
            {
                if (atr?.AttributeClass?.ToDisplayString() == AtrFieldDisp)
                {
                    sb.Append('\n');
                    if (atr.ConstructorArguments.Length > 0)
                    {
                        sb.Append($"        {member.Name} = moduleMap.{atr.ConstructorArguments[0].Value};");
                    }
                    else
                    {
                        var f = (IFieldSymbol)member;
                        sb.Append(f.Type.ToDisplayString() == Mod
                            ? $"        this.{member.Name} = moduleMap;"
                            : $"        {member.Name} = moduleMap.{f.Type.Name}();"
                        );
                    }
                    break;
                }
            }
        }

        if (!string.IsNullOrEmpty(func))
        {
            sb.Append('\n');
            sb.Append($"        {func}({args});");
        }

        var isNamespace = !typeSymbol.ContainingNamespace.IsGlobalNamespace;

        inUsings.Clear();
        outUsings.Clear();
        outUsings.Add("using Ulenv;");
        foreach (var ancestor in typeNode.Ancestors())
        {
            switch (ancestor)
            {
                case BaseNamespaceDeclarationSyntax ns:
                    foreach (var u in ns.Usings)
                    {
                        if (u.Alias != null)
                            inUsings.Add($"using {u.Alias.Name.Identifier.Text} = {u.Name};");
                        else if (!u.StaticKeyword.IsKind(SyntaxKind.None))
                            inUsings.Add($"using static {u.Name};");
                        else
                            inUsings.Add($"using {u.Name};");
                    }
                    break;
                case CompilationUnitSyntax unit:
                    foreach (var u in unit.Usings)
                    {
                        if (u.Alias != null)
                            outUsings.Add($"using {u.Alias.Name.Identifier.Text} = {u.Name};");
                        else if (!u.StaticKeyword.IsKind(SyntaxKind.None))
                            outUsings.Add($"using static {u.Name};");
                        else
                            outUsings.Add($"using {u.Name};");
                    }
                    break;
            }
        }

        var pre = new StringBuilder();
        if (outUsings.Count > 0)
        {
            pre.Append('\n');
            pre.Append(string.Join("\n", outUsings));
        }
        if (isNamespace)
        {
            pre.Append('\n');
            pre.Append($"namespace {typeSymbol.ContainingNamespace};");
        }
        if (inUsings.Count > 0)
        {
            pre.Append('\n');
            pre.Append(string.Join("\n", inUsings));
        }

        context.AddSource($"{className}.ModuleResolver.g.cs", $$"""
// <auto-generated/>
#pragma warning disable IDE0005{{pre}}
{{accessibility}} partial class {{className}} : IAwakable
{
    bool IAwakable.Lazy => {{lazy}};
    void IAwakable.Awaken(IModuleMap moduleMap)
    {{{sb}}
    }
}
""");
    }

    static string PostAtr()
    {
        return $$"""
using System;
namespace {{Ns}};
/// <summary>
/// auto implement <see cref="Ulenv.IAwakable"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
internal sealed class {{Atr}} : Attribute
{
    public {{Atr}}(bool lazy) { }
    public {{Atr}}(bool lazy, string additionalFunc) { }
}
/// <summary>
/// auto resolve in <see cref="Ulenv.IAwakable.Awaken"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
internal sealed class {{AtrField}} : Attribute
{
    public {{AtrField}}() { }
    public {{AtrField}}(string rule) { }
}
""";
    }
}
