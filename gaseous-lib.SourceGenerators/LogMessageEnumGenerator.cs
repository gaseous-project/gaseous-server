using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace gaseous_lib.SourceGenerators
{
    [Generator(LanguageNames.CSharp)]
    public sealed class LogMessageEnumGenerator : IIncrementalGenerator
    {
        private static readonly DiagnosticDescriptor InvalidLocalization = new(
            "LMG001",
            "Invalid log message localization",
            "{0}",
            "Gaseous.SourceGeneration",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            var localizationFiles = context.AdditionalTextsProvider
                .Where(static file => Path.GetFileName(file.Path).Equals("en.json", StringComparison.OrdinalIgnoreCase))
                .Select(static (file, cancellationToken) => file.GetText(cancellationToken)?.ToString());

            context.RegisterSourceOutput(localizationFiles, static (productionContext, content) =>
                Generate(productionContext, content));
        }

        private static void Generate(SourceProductionContext context, string? content)
        {
            var entries = new List<(string Key, string Value)>();
            if (content is null)
            {
                ReportInvalidLocalization(context, "Unable to read en.json.");
            }
            else
            {
                try
                {
                    using var document = JsonDocument.Parse(content);
                    if (!document.RootElement.TryGetProperty("serverstrings", out var serverStrings) ||
                        serverStrings.ValueKind != JsonValueKind.Object)
                    {
                        ReportInvalidLocalization(context, "The en.json serverstrings object is missing or invalid.");
                    }
                    else
                    {
                        foreach (var property in serverStrings.EnumerateObject())
                        {
                            if (property.Value.ValueKind == JsonValueKind.String)
                            {
                                entries.Add((property.Name, property.Value.GetString() ?? string.Empty));
                            }
                        }
                    }
                }
                catch (JsonException exception)
                {
                    ReportInvalidLocalization(context, $"Unable to parse en.json: {exception.Message}");
                }
            }

            var source = new StringBuilder();
            source.AppendLine("namespace gaseous_server.Classes");
            source.AppendLine("{");
            source.AppendLine("    public partial class Logging");
            source.AppendLine("    {");
            source.AppendLine("        /// <summary>English server-string identifiers used for log messages.</summary>");
            source.AppendLine("        public enum LogMessage");
            source.AppendLine("        {");

            var identifiers = new HashSet<string>(StringComparer.Ordinal);
            var generatedEntries = new List<(string Key, string Identifier)>();
            var enumId = 0;
            foreach (var (key, value) in entries)
            {
                if (key.StartsWith("process.", StringComparison.Ordinal))
                {
                    continue;
                }

                var identifier = key.Replace('.', '_');
                if (SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None)
                {
                    identifier = "@" + identifier;
                }

                if (!SyntaxFacts.IsValidIdentifier(identifier))
                {
                    ReportInvalidLocalization(context, $"Server-string key '{key}' cannot be used as an enum member.");
                    continue;
                }

                var normalizedIdentifier = identifier.TrimStart('@');
                if (!identifiers.Add(normalizedIdentifier))
                {
                    ReportInvalidLocalization(context, $"Server-string key '{key}' collides with another enum member.");
                    continue;
                }

                generatedEntries.Add((key, identifier));
                source.Append("            /// <summary>");
                source.Append(EscapeComment(value));
                source.AppendLine("</summary>");
                source.Append("            ");
                source.Append(identifier);
                source.Append(" = ");
                source.Append(enumId++);
                source.AppendLine(",");
            }

            source.AppendLine("        }");
            source.AppendLine();
            source.AppendLine("        private static string GetLogMessageLocalizationKey(LogMessage key) => key switch");
            source.AppendLine("        {");
            foreach (var (key, identifier) in generatedEntries)
            {
                source.Append("            LogMessage.");
                source.Append(identifier);
                source.Append(" => ");
                source.Append(SyntaxFactory.Literal(key).ToString());
                source.AppendLine(",");
            }
            source.AppendLine("            _ => throw new global::System.ArgumentOutOfRangeException(nameof(key), key, null),");
            source.AppendLine("        };");
            source.AppendLine("    }");
            source.AppendLine("}");

            context.AddSource("LogMessage.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
        }

        private static string EscapeComment(string value) => (System.Security.SecurityElement.Escape(value) ?? string.Empty)
            .Replace("\r", "&#xD;")
            .Replace("\n", "&#xA;")
            .Replace("\u2028", "&#x2028;")
            .Replace("\u2029", "&#x2029;");

        private static void ReportInvalidLocalization(SourceProductionContext context, string message) =>
            context.ReportDiagnostic(Diagnostic.Create(InvalidLocalization, Location.None, message));
    }
}