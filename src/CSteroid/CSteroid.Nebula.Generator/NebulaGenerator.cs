using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace CSteroid.Nebula.Generator
{
    [Generator]
    public sealed class NebulaGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            var configuration = context.AnalyzerConfigOptionsProvider.Select(
                    static (provider, _) => NebulaBuildConfiguration.Read(provider))
                .WithTrackingName("Nebula.Configuration");

            var evidence = context.AdditionalTextsProvider
                .Select(static (file, cancellationToken) => EvidenceFile.Read(file, cancellationToken))
                .Where(static file => file is not null)
                .Select(static (file, _) => file!)
                .Collect();
            var selection = configuration.Combine(evidence)
                .Select(static (pair, _) => NebulaSelectionParser.Parse(pair.Left, pair.Right))
                .WithTrackingName("Nebula.Detection");

            context.RegisterSourceOutput(configuration, static (productionContext, configuration) =>
            {
                if (configuration.GenerateComponents)
                {
                    productionContext.AddSource(
                        "Nebula.Components.g.cs",
                        SourceText.From(
                            NebulaComponentEmitter.EmitComponents(NebulaCatalog.ComponentDeclarations),
                            Encoding.UTF8));
                }
            });

            context.RegisterSourceOutput(selection, static (productionContext, selection) =>
            {
                if (selection is null)
                {
                    return;
                }

                foreach (var diagnostic in selection.Diagnostics)
                {
                    productionContext.ReportDiagnostic(diagnostic);
                }

                if (selection.Adapter is not null)
                {
                    productionContext.AddSource(
                        "Nebula.g.cs",
                        SourceText.From(NebulaEmitter.Emit(selection.Adapter), Encoding.UTF8));
                }
            });
        }
    }
}
