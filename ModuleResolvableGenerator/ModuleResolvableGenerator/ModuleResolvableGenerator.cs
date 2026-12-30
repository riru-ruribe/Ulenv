using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Text;
using Ulenv;

namespace ModuleResolvableGenerator;

[Generator(LanguageNames.CSharp)]
public sealed class ModuleResolvableGenerator : IIncrementalGenerator
{
    const string Ns = "Ulenv";
    const string Atr = "ModuleResolvableAttribute";
    const string AtrDisp = $"{Ns}.{Atr}";
    const string IRsv = "Ulenv.IResolvable";

    readonly struct Diag(DiagnosticDescriptor desc, Location loc, string arg)
    {
        public readonly DiagnosticDescriptor Desc = desc;
        public readonly Location Loc = loc;
        public readonly string Arg = arg;
        public Diagnostic Create() => Diagnostic.Create(Desc, Loc, Arg);
    }

    readonly struct Result(bool isRoot, string output, string ns, Node root, ImmutableArray<Diag> ds)
    {
        public readonly bool IsRoot = isRoot;
        public readonly string Output = output, Ns = ns;
        public readonly Node Root = root;
        public readonly ImmutableArray<Diag> Ds = ds;
        public readonly bool HasError => Ds.Length > 0;
        public Result(string output, Diag d) : this(false, output, string.Empty, default, ImmutableArray.Create(d)) { }
    }

    readonly struct Node(string access, string keyword, string name, string qualified, string method,
        ulong count, ulong loop,
        bool isStatic, bool isClass, bool both, bool hasAtr, bool extend,
        ImmutableArray<Node> childs)
    {
        public readonly string Access = access, Keyword = keyword, Name = name, Qualified = qualified, Method = method;
        public readonly ulong Count = count, Loop = loop;
        public readonly bool IsStatic = isStatic, IsClass = isClass, Both = both, HasAtr = hasAtr, Extend = extend;
        public readonly ImmutableArray<Node> Childs = childs;
    }

    static readonly HashSet<string> typeSet = [];
    static readonly Dictionary<string, Node> nodeMap = [];

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static ctx => ctx.AddSource($"{Ns}.ModuleResolvable.g.cs", PostAtr()));
        var targets = context.SyntaxProvider.ForAttributeWithMetadataName(
            AtrDisp,
            static (node, _) => node is ClassDeclarationSyntax or InterfaceDeclarationSyntax,
            static (ctx, ct) => Transform(ctx, ct)
        );
        typeSet.Clear();
        context.RegisterSourceOutput(targets, static (spc, model) => EmitTypeFile(spc, model));
        context.RegisterSourceOutput(targets.Collect(), static (spc, models) => EmitExtensions(spc, models));
    }

    static Result Transform(GeneratorAttributeSyntaxContext ctx, CancellationToken ct)
    {
        var symbol = (INamedTypeSymbol)ctx.TargetSymbol;
        var node = (TypeDeclarationSyntax)ctx.TargetNode;
        var loc = node.Identifier.GetLocation();

        var root = symbol;
        while (root.ContainingType is { } t) root = t;
        var isRoot = SymbolEqualityComparer.Default.Equals(root, symbol);

        if (root.DeclaredAccessibility != Accessibility.Public)
        {
            return new Result(root.ToDisplayString(), new Diag(DiagDesc.E0001, isRoot ? loc : GetFirstLoc(root), root.Name));
        }
        if (!IsPartial(symbol))
        {
            return new Result(symbol.ToDisplayString(), new Diag(DiagDesc.E0002, loc, symbol.Name));
        }
        if (!isRoot && !AreParentPartial(symbol))
        {
            return new Result(root.ToDisplayString(), new Diag(DiagDesc.E0002, GetFirstLoc(root), root.Name));
        }

        var ns = root.ContainingNamespace.IsGlobalNamespace
            ? string.Empty
            : root.ContainingNamespace.ToDisplayString();
        var diags = new List<Diag>();
        var build = BuildNode(root, root.Name, false, diags, ct);
        return new Result(isRoot, symbol.Name, ns, build, diags.ToImmutableArray());
    }

    static Node BuildNode(INamedTypeSymbol symbol, string name, bool inner, List<Diag> diags, CancellationToken ct)
    {
        ulong loop = 0;
        bool isStatic = false, hasAtr = false;
        foreach (var atr in symbol.GetAttributes())
        {
            if (atr.AttributeClass?.ToDisplayString() == AtrDisp)
            {
                if (atr.ConstructorArguments.Length > 0 && atr.ConstructorArguments[0].Value is ulong l) loop = l;
                if (atr.ConstructorArguments.Length > 1 && atr.ConstructorArguments[1].Value is bool s) isStatic = s;
                hasAtr = true;
                break;
            }
        }

        var childs = ImmutableArray.CreateBuilder<Node>();
        foreach (var member in symbol.GetTypeMembers())
        {
            ct.ThrowIfCancellationRequested();
            if (member.TypeKind is not (TypeKind.Class or TypeKind.Interface)) continue;
            var has = false;
            foreach (var atr in member.GetAttributes())
            {
                if (atr.AttributeClass?.ToDisplayString() == AtrDisp)
                {
                    has = true;
                    break;
                }
            }
            if (!has) continue;
            if (!IsPartial(member))
            {
                diags.Add(new Diag(DiagDesc.E0002, GetFirstLoc(member), member.Name));
                continue;
            }
            childs.Add(BuildNode(member, $"{name}_{member.Name}", true, diags, ct));
        }

        var hash = inner
            ? symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            : symbol.ToDisplayString();

        return new Node(
             ToAccessibility(symbol),
             symbol.TypeKind == TypeKind.Interface ? "interface" : "class",
             symbol.Name,
             symbol.ToDisplayString(),
             name,
             SerialHash.Get(hash),
             loop,
             isStatic,
             symbol.TypeKind is TypeKind.Class,
             isStatic && symbol.AllInterfaces.Any(x => x.ToDisplayString() == IRsv),
             hasAtr,
             hasAtr && symbol.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal,
             childs.ToImmutable()
         );
    }

    static void EmitTypeFile(SourceProductionContext context, Result model)
    {
        if (model.HasError)
        {
            foreach (var d in model.Ds) context.ReportDiagnostic(d.Create());
            return;
        }
        if (model.IsRoot)
        {
            emit();
            return;
        }
        if (!model.Root.HasAtr)
        {
            if (typeSet.Contains(model.Root.Qualified)) return;
            typeSet.Add(model.Root.Qualified);
            emit();
            return;
        }
        void emit()
        {
            var sb = new StringBuilder();
            sb.AppendLine("// <auto-generated/>");
            sb.AppendLine("using Ulenv;");
            if (model.Ns?.Length > 0) sb.AppendLine($"namespace {model.Ns};");
            AppendNodeDeclaration(sb, model.Root, 0);
            context.AddSource($"{model.Output}.ModuleResolvable.g.cs", SourceText.From(sb.ToString(), Encoding.UTF8));
        }
    }

    static void AppendNodeDeclaration(StringBuilder sb, Node node, int indentLevel)
    {
        var indent = new string(' ', indentLevel * 4);
        if (node.HasAtr)
        {
            var iface = node.IsStatic ? "SResolvable" : "IResolvable";
            sb.AppendLine($"{indent}{node.Access} partial {node.Keyword} {node.Name} : {iface}");
            sb.AppendLine($"{indent}{{");
            if (node.IsStatic)
            {
                sb.AppendLine($"{indent}    static Unique SResolvable.Unique => new({node.Count}, {node.Loop});");
                if (node.IsClass) sb.AppendLine($"{indent}    public static Unique Unique => new({node.Count}, {node.Loop});");
                else sb.AppendLine($"{indent}    new public static Unique Unique => new({node.Count}, {node.Loop});");
                if (node.Both) sb.AppendLine($"{indent}    Unique IResolvable.Unique => new({node.Count}, {node.Loop});");
            }
            else
            {
                sb.AppendLine($"{indent}    Unique IResolvable.Unique => new({node.Count}, {node.Loop});");
            }
        }
        else
        {
            sb.AppendLine($"{indent}{node.Access} partial {node.Keyword} {node.Name}");
            sb.AppendLine($"{indent}{{");
        }
        foreach (var child in node.Childs) AppendNodeDeclaration(sb, child, indentLevel + 1);
        sb.AppendLine($"{indent}}}");
    }

    static void EmitExtensions(SourceProductionContext context, ImmutableArray<Result> models)
    {
        nodeMap.Clear();
        foreach (var model in models)
        {
            if (model.HasError) continue;
            Recursive(model.Root);
        }
        if (nodeMap.Count == 0) return;
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("using System.Runtime.CompilerServices;");
        sb.AppendLine("using Ulenv;");
        sb.AppendLine("public static class ResolvableExtend");
        sb.AppendLine("{");
        foreach (var n in nodeMap.Values)
        {
            sb.AppendLine("    [MethodImpl(MethodImplOptions.AggressiveInlining)]");
            sb.AppendLine($"    public static {n.Qualified} {n.Method}(this IModuleMap moduleMap) => ({n.Qualified})moduleMap[new({n.Count}, {n.Loop})];");
            sb.AppendLine("    [MethodImpl(MethodImplOptions.AggressiveInlining)]");
            sb.AppendLine($"    public static bool {n.Method}(this IModuleMap moduleMap, out {n.Qualified} value) => moduleMap.TryGetValue(new({n.Count}, {n.Loop}), out value);");
        }
        sb.AppendLine("}");
        context.AddSource("ResolvableExtend.g.cs", SourceText.From(sb.ToString(), Encoding.UTF8));
    }

    static void Recursive(Node node)
    {
        if (node.Extend && !nodeMap.ContainsKey(node.Qualified)) nodeMap.Add(node.Qualified, node);
        foreach (var child in node.Childs) Recursive(child);
    }

    static bool AreParentPartial(INamedTypeSymbol symbol)
    {
        var current = symbol.ContainingType;
        while (current is not null)
        {
            if (!IsPartial(current)) return false;
            current = current.ContainingType;
        }
        return true;
    }

    static bool IsPartial(INamedTypeSymbol symbol)
        => symbol.DeclaringSyntaxReferences
            .Select(r => r.GetSyntax())
            .OfType<TypeDeclarationSyntax>()
            .Any(d => d.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword)));

    static string ToAccessibility(INamedTypeSymbol symbol)
    {
        return symbol.DeclaredAccessibility switch
        {
            Accessibility.Public => "public",
            Accessibility.Internal => "internal",
            Accessibility.Protected => "protected",
            Accessibility.ProtectedOrInternal => "protected internal",
            Accessibility.Private => "private",
            _ => string.Empty
        };
    }

    static Location GetFirstLoc(INamedTypeSymbol symbol) => symbol.Locations.FirstOrDefault() ?? Location.None;

    static string PostAtr() => $$"""
// <auto-generated/>
using System;
namespace {{Ns}}
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, AllowMultiple = false)]
    internal sealed class {{Atr}} : Attribute
    {
        /// <param name="loop">second argument of 'Unique' constructor.</param>
        public {{Atr}}(ulong loop) { }
        public {{Atr}}(ulong loop, bool isStatic) { }
    }
}
""";
}
