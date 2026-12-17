using System.Text.Json.Serialization;

namespace Snip.Output.UnitTests;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true)]
[JsonSerializable(typeof(SampleResult))]
internal sealed partial class IndentedSampleContext : JsonSerializerContext;
