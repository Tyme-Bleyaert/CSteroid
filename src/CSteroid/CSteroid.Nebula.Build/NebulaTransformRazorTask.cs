using System;
using System.Globalization;
using System.IO;
using System.Text;
using CSteroid.Nebula.Generator;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace CSteroid.Nebula.Build
{
    public sealed class NebulaTransformRazorTask : Task
    {
        private static readonly UTF8Encoding Utf8WithoutBom = new UTF8Encoding(false);

        [Required]
        public string OutputRoot { get; set; } = string.Empty;

        public ITaskItem[] Inputs { get; set; } = Array.Empty<ITaskItem>();

        [Output]
        public ITaskItem[] TransformedInputs { get; private set; } = Array.Empty<ITaskItem>();

        public override bool Execute()
        {
            try
            {
                Directory.CreateDirectory(OutputRoot);
                var outputs = new ITaskItem[Inputs.Length];
                for (var index = 0; index < Inputs.Length; index++)
                {
                    var input = Inputs[index];
                    var result = NebulaRazorTransformer.Transform(File.ReadAllText(input.GetMetadata("FullPath")));
                    if (!result.Changed)
                    {
                        outputs[index] = input;
                        continue;
                    }

                    var outputPath = Path.Combine(
                        OutputRoot,
                        index.ToString(CultureInfo.InvariantCulture) + ".razor");
                    if (!File.Exists(outputPath) ||
                        !string.Equals(File.ReadAllText(outputPath), result.Content, StringComparison.Ordinal))
                    {
                        File.WriteAllText(outputPath, result.Content, Utf8WithoutBom);
                    }

                    outputs[index] = new TaskItem(outputPath, input.CloneCustomMetadata());
                }

                TransformedInputs = outputs;
                return true;
            }
            catch (Exception exception)
            {
                Log.LogErrorFromException(exception, showStackTrace: true);
                return false;
            }
        }
    }
}
