using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KursachGame.VisualNovel;

public class DialogueFile
{
    public Dictionary<string, string> Characters { get; set; } = new();
    public Dictionary<string, DialogueDef> Dialogues { get; set; } = new();
}

public class DialogueDef
{
    public string Start { get; set; } = "";
    public List<StartIfEntry> StartIf { get; set; } = new();
    public Dictionary<string, DialogueNode> Nodes { get; set; } = new();
}

public class StartIfEntry
{
    [JsonPropertyName("if")]
    public Condition Condition { get; set; } = new();
    public string Node { get; set; } = "";
}

public class DialogueNode
{
    public string Speaker { get; set; } = "";
    public string? Sprite { get; set; }
    public string? Side { get; set; }
    public string Text { get; set; } = "";
    public string? Next { get; set; }
    public bool End { get; set; }
    public Dictionary<string, string>? Set { get; set; }
    public List<Choice>? Choices { get; set; }
}

public class Choice
{
    public string Text { get; set; } = "";
    public string Next { get; set; } = "";

    [JsonPropertyName("if")]
    public Condition? Condition { get; set; }
    public Dictionary<string, string>? Set { get; set; }
}

[JsonConverter(typeof(ConditionJsonConverter))]
public class Condition
{
    public List<ConditionItem> All { get; } = new();

    public bool Holds(Core.GameState state) => All.TrueForAll(c => state.FlagEquals(c.Flag, c.Value));
}

public class ConditionItem
{
    public string Flag { get; set; } = "";

    [JsonPropertyName("equals")]
    public string Value { get; set; } = "";
}

public class ConditionJsonConverter : JsonConverter<Condition>
{
    public override Condition Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var cond = new Condition();
        if (reader.TokenType == JsonTokenType.StartArray)
        {
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                cond.All.Add(JsonSerializer.Deserialize<ConditionItem>(ref reader, options)!);
        }
        else
        {
            cond.All.Add(JsonSerializer.Deserialize<ConditionItem>(ref reader, options)!);
        }
        return cond;
    }

    public override void Write(Utf8JsonWriter writer, Condition value, JsonSerializerOptions options)
        => JsonSerializer.Serialize(writer, value.All, options);
}
