using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace TrapShack.Shell.Localization;

/// <summary>
/// Generates, for the project it runs in:
/// <list type="bullet">
/// <item><c>Localize</c>: one method per string in Languages/en.xaml.</item>
/// <item><c>{Enum}Localized</c>: a bindable wrapper for every enum marked with [EnumLocalize].</item>
/// <item><c>PublicApi</c>: the IPublicAPI accessor, for projects that set LocalizeWithDependencyInjection.</item>
/// </list>
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class LocalizeGenerator : IIncrementalGenerator
{
    private const string AttributesNamespace = "TrapShack.Shell.Localization.Attributes";
    private const string EnglishFile = "Languages/en.xaml";

    private static readonly XNamespace XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";
    private static readonly Regex Placeholder = new(@"(?<!\{)\{(\d+)[^{}]*\}", RegexOptions.Compiled);

    private static readonly DiagnosticDescriptor InvalidLanguageFile = new(
        "TSL0001", "Language file cannot be read", "'{0}' is not valid XAML: {1}",
        "Localization", DiagnosticSeverity.Error, isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor MissingPluginContext = new(
        "TSL0002", "Plugin context not found",
        "No class implementing IPluginI18n exposes a non-private static PluginInitContext, so Localize was not generated",
        "Localization", DiagnosticSeverity.Warning, isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var languageFiles = context.AdditionalTextsProvider
            .Where(static file => file.Path.Replace('\\', '/').EndsWith(EnglishFile, StringComparison.OrdinalIgnoreCase))
            .Collect();

        var usesDependencyInjection = context.AnalyzerConfigOptionsProvider.Select(static (options, _) =>
            options.GlobalOptions.TryGetValue("build_property.LocalizeWithDependencyInjection", out var value) &&
            string.Equals(value, "true", StringComparison.OrdinalIgnoreCase));

        var assemblyName = context.CompilationProvider.Select(static (compilation, _) => compilation.AssemblyName ?? "Assembly");

        var pluginContexts = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax { BaseList: not null },
                static (ctx, token) => FindPluginContext(ctx, token))
            .Where(static path => path is not null)
            .Collect();

        // How generated code reaches IPublicAPI; null when it cannot
        var api = assemblyName.Combine(usesDependencyInjection).Combine(pluginContexts).Select(static (input, _) =>
        {
            var ((assembly, injected), contexts) = input;
            return injected ? $"global::{assembly}.PublicApi.Instance" : contexts.FirstOrDefault();
        });

        context.RegisterSourceOutput(assemblyName.Combine(usesDependencyInjection), static (output, input) =>
        {
            if (input.Right) output.AddSource("PublicApi.g.cs", RenderPublicApi(input.Left));
        });

        context.RegisterSourceOutput(languageFiles.Combine(assemblyName).Combine(api), static (output, input) =>
        {
            var ((files, assembly), apiPath) = input;
            if (files.IsEmpty) return;
            if (apiPath is null)
            {
                output.ReportDiagnostic(Diagnostic.Create(MissingPluginContext, Location.None));
                return;
            }

            try
            {
                output.AddSource("Localize.g.cs", RenderLocalize(assembly, apiPath, files[0].GetText(output.CancellationToken)));
            }
            catch (XmlException e)
            {
                output.ReportDiagnostic(Diagnostic.Create(InvalidLanguageFile, Location.None, files[0].Path, e.Message));
            }
        });

        var enums = context.SyntaxProvider.ForAttributeWithMetadataName(
            AttributesNamespace + ".EnumLocalizeAttribute",
            static (node, _) => node is EnumDeclarationSyntax,
            static (ctx, _) => EnumModel.From(ctx));

        context.RegisterSourceOutput(enums.Combine(api), static (output, input) =>
        {
            if (input.Right is { } apiPath)
                output.AddSource($"{input.Left.Namespace}.{input.Left.Name}Localized.g.cs", RenderEnum(input.Left, apiPath));
        });
    }

    private static string? FindPluginContext(GeneratorSyntaxContext context, System.Threading.CancellationToken token)
    {
        if (context.SemanticModel.GetDeclaredSymbol(context.Node, token) is not INamedTypeSymbol type ||
            !type.AllInterfaces.Any(static i => i.Name == "IPluginI18n"))
            return null;

        foreach (var member in type.GetMembers())
        {
            var memberType = member switch
            {
                IPropertySymbol property => property.Type,
                IFieldSymbol { AssociatedSymbol: null } field => field.Type,
                _ => null
            };

            if (memberType?.Name == "PluginInitContext" && member.IsStatic &&
                member.DeclaredAccessibility is not Accessibility.Private)
                return $"{type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{member.Name}.API";
        }

        return null;
    }

    private static SourceText RenderPublicApi(string assembly) => Source($$"""
        namespace {{assembly}};

        internal static class PublicApi
        {
            private static global::TrapShack.Shell.Plugin.IPublicAPI? _instance;

            internal static global::TrapShack.Shell.Plugin.IPublicAPI Instance => _instance ??=
                global::CommunityToolkit.Mvvm.DependencyInjection.Ioc.Default.GetRequiredService<global::TrapShack.Shell.Plugin.IPublicAPI>();
        }
        """);

    private static SourceText RenderLocalize(string assembly, string api, SourceText? language)
    {
        var body = new StringBuilder();
        var seen = new HashSet<string>();
        var root = XDocument.Parse(language?.ToString().TrimStart('\uFEFF') ?? "<Empty/>").Root!;

        foreach (var element in root.Elements().Where(static e => e.Name.LocalName == "String"))
        {
            var key = element.Attribute(XamlNamespace + "Key")?.Value;
            if (key is null || !SyntaxFacts.IsValidIdentifier(key) || !seen.Add(key)) continue;

            var count = Placeholder.Matches(element.Value).Cast<Match>()
                .Select(static m => int.Parse(m.Groups[1].Value) + 1).DefaultIfEmpty(0).Max();
            var names = Enumerable.Range(0, count).Select(static i => $"arg{i}").ToArray();
            var translation = $"{api}.GetTranslation(\"{key}\")";

            body.AppendLine(count == 0
                ? $"    public static string {key}() => {translation};"
                : $"    public static string {key}({string.Join(", ", names.Select(static n => "object? " + n))}) => " +
                  $"string.Format({translation}, {string.Join(", ", names)});");
        }

        return Source($$"""
            namespace {{assembly}};

            public static class Localize
            {
            {{body}}}
            """);
    }

    private static SourceText RenderEnum(EnumModel model, string api)
    {
        var type = $"{model.Name}Localized";
        var list = $"global::System.Collections.Generic.List<{type}>";
        var items = string.Concat(model.Members.Select(m =>
            $"        new() {{ Value = {model.Name}.{m.Name}, LocalizationKey = {Literal(m.Key)}, LocalizationValue = {Literal(m.Value)}, " +
            $"Display = {(m.Value is not null ? Literal(m.Value) : m.Key is not null ? $"{api}.GetTranslation({Literal(m.Key)})" : Literal(m.Name))} }},\r\n"));

        return Source($$"""
            namespace {{model.Namespace}};

            public class {{type}} : global::System.ComponentModel.INotifyPropertyChanged
            {
                private string? _display;

                public {{model.Name}} Value { get; private init; }

                public string? Display
                {
                    get => _display;
                    set
                    {
                        if (_display == value) return;
                        _display = value;
                        PropertyChanged?.Invoke(this, new global::System.ComponentModel.PropertyChangedEventArgs(nameof(Display)));
                    }
                }

                public string? LocalizationKey { get; set; }

                public string? LocalizationValue { get; set; }

                public event global::System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

                public static {{list}} GetValues() => new()
                {
            {{items}}    };

                /// <summary>Refreshes the display text after the UI language changes.</summary>
                public static void UpdateLabels({{list}} options)
                {
                    foreach (var item in options)
                    {
                        if (!string.IsNullOrWhiteSpace(item.LocalizationKey))
                            item.Display = {{api}}.GetTranslation(item.LocalizationKey);
                    }
                }
            }
            """);
    }

    private static string Literal(string? value) => value is null ? "null" : SymbolDisplay.FormatLiteral(value, quote: true);

    private static SourceText Source(string code) => SourceText.From(
        "// <auto-generated/>\r\n#nullable enable\r\n#pragma warning disable CS1591\r\n\r\n" + code + "\r\n", Encoding.UTF8);

    private sealed record EnumMember(string Name, string? Key, string? Value);

    private sealed class EnumModel : IEquatable<EnumModel>
    {
        public string Namespace { get; private init; } = "";
        public string Name { get; private init; } = "";
        public ImmutableArray<EnumMember> Members { get; private init; }

        public static EnumModel From(GeneratorAttributeSyntaxContext context)
        {
            var symbol = (INamedTypeSymbol)context.TargetSymbol;
            var syntax = (EnumDeclarationSyntax)context.TargetNode;
            return new EnumModel
            {
                Namespace = symbol.ContainingNamespace.ToDisplayString(),
                Name = symbol.Name,
                Members = syntax.Members.Select(static m => new EnumMember(
                    m.Identifier.ValueText,
                    AttributeArgument(m, "EnumLocalizeKey"),
                    AttributeArgument(m, "EnumLocalizeValue"))).ToImmutableArray()
            };
        }

        // Read from syntax: nameof(Localize.key) refers to code this generator has yet to produce, so it has no constant value
        private static string? AttributeArgument(EnumMemberDeclarationSyntax member, string attributeName)
        {
            var attribute = member.AttributeLists.SelectMany(static l => l.Attributes)
                .FirstOrDefault(a => a.Name.ToString().Split('.').Last() is var name &&
                                     (name == attributeName || name == attributeName + "Attribute"));

            return attribute?.ArgumentList?.Arguments.FirstOrDefault()?.Expression switch
            {
                LiteralExpressionSyntax literal => literal.Token.ValueText,
                InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.Text: "nameof" } } call =>
                    call.ArgumentList.Arguments[0].Expression.ToString().Split('.').Last(),
                _ => null
            };
        }

        public bool Equals(EnumModel? other) => other is not null && Namespace == other.Namespace && Name == other.Name &&
                                                Members.SequenceEqual(other.Members);

        public override bool Equals(object? obj) => Equals(obj as EnumModel);

        public override int GetHashCode() => (Namespace, Name, Members.Length).GetHashCode();
    }
}
