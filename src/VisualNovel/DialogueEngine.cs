using System;
using System.Collections.Generic;
using System.Linq;
using KursachGame.Core;

namespace KursachGame.VisualNovel;

public class DialogueEngine
{
    private readonly DialogueFile _file;
    private readonly GameState _state;

    public DialogueDef Def { get; }
    public DialogueNode Current { get; private set; }
    public string DialogueId { get; }

    public DialogueEngine(DialogueFile file, GameState state, string dialogueId)
    {
        _file = file;
        _state = state;
        DialogueId = dialogueId;
        if (!file.Dialogues.TryGetValue(dialogueId, out var def))
            throw new ArgumentException($"Неизвестный диалог: {dialogueId}");
        Def = def;
        Current = def.Nodes[ResolveStart(def)];
    }

    private string ResolveStart(DialogueDef def)
    {
        foreach (var entry in def.StartIf)
        {
            if (entry.Condition.Holds(_state)) return entry.Node;
        }
        return def.Start;
    }

    public string SpeakerName =>
        Current.Speaker == "hero"
            ? _state.PlayerName
            : _file.Characters.TryGetValue(Current.Speaker, out var n) ? n : Current.Speaker;

    public string PlayerName => _state.PlayerName;

    public string Text => Current.Text.Replace("{name}", _state.PlayerName);

    public string? SpriteKey =>
        Current.Sprite == "none" ? null : Current.Sprite ?? (Current.Speaker == "hero" ? null : Current.Speaker);

    public List<Choice> AvailableChoices() =>
        Current.Choices?.Where(c => c.Condition == null || c.Condition.Holds(_state)).ToList() ?? new List<Choice>();

    public bool HasChoices => Current.Choices != null;

    public void GoNext()
    {
        ApplySet(Current.Set);
        if (Current.Next == null) return;
        Current = Def.Nodes[Current.Next];
    }

    public void Choose(Choice choice)
    {
        ApplySet(choice.Set);
        Current = Def.Nodes[choice.Next];
    }

    public void ApplyCurrentNodeFlags() => ApplySet(Current.Set);

    private void ApplySet(Dictionary<string, string>? set)
    {
        if (set == null) return;
        foreach (var (k, v) in set) _state.Set(k, v);
    }

    public bool IsEndNode => Current.End && !HasChoices;

    public void PersistPosition()
    {
        _state.DialogueId = DialogueId;
        _state.DialogueNode = CurrentKey();
    }

    public string? CurrentKey()
    {
        foreach (var (key, node) in Def.Nodes)
        {
            if (ReferenceEquals(node, Current)) return key;
        }
        return null;
    }

    public void JumpTo(string nodeKey)
    {
        if (Def.Nodes.TryGetValue(nodeKey, out var node)) Current = node;
    }
}
