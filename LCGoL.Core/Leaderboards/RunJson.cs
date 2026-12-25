using System.Text.Json.Serialization;

namespace LCGoL.Core.Leaderboards;

[JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[JsonSerializable(typeof(RunRecord))]
[JsonSerializable(typeof(FullRunRecord))]
internal sealed partial class RunJson : JsonSerializerContext;
