namespace Tellurian.Trains.Drawing.Editing.Commands;

/// <summary>
/// A document being edited, with undo and redo (MD-11, HP-6). Each command produces a new immutable
/// document, and the history keeps the previous ones, so undo can't drift from what was applied.
/// </summary>
public sealed class EditorDocument<TDocument> where TDocument : class
{
    public const int DefaultHistoryLimit = 200;

    private readonly LinkedList<HistoryEntry> _undo = new();
    private readonly Stack<HistoryEntry> _redo = new();
    private TDocument _saved;
    private readonly IEqualityComparer<TDocument> _comparer;
    private readonly Func<TDocument, TDocument, TDocument>? _consequences;

    /// <param name="document">The document to edit.</param>
    /// <param name="historyLimit">How many commands can be undone.</param>
    /// <param name="comparer">
    /// Tells whether a command changed anything, so that one that didn't isn't recorded; by default the document's own
    /// equality, which suits records. A document that is a mutable class of the shared model, copied by every command,
    /// needs a comparer by content.
    /// </param>
    /// <param name="consequences">
    /// Makes what follows from each change hold, given the document before and after it, e.g. a module's crossing slips
    /// following the crossings when the tracks are moved; part of the command, so one undo reverts both. None by default.
    /// </param>
    public EditorDocument(TDocument document, int historyLimit = DefaultHistoryLimit, IEqualityComparer<TDocument>? comparer = null, Func<TDocument, TDocument, TDocument>? consequences = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentOutOfRangeException.ThrowIfLessThan(historyLimit, 1);
        Current = document;
        _saved = document;
        HistoryLimit = historyLimit;
        _comparer = comparer ?? EqualityComparer<TDocument>.Default;
        _consequences = consequences;
    }

    /// <summary>Raised after every change of <see cref="Current"/>: apply, undo, redo or replace.</summary>
    public event EventHandler? Changed;

    public TDocument Current { get; private set; }
    public int HistoryLimit { get; }

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    /// <summary>The description of the command that undo reverts, or null.</summary>
    public string? UndoDescription => _undo.Last?.Value.Description;

    /// <summary>The description of the command that redo applies again, or null.</summary>
    public string? RedoDescription => _redo.TryPeek(out var entry) ? entry.Description : null;

    /// <summary>True if the document differs from the one last marked as saved.</summary>
    public bool IsModified => !ReferenceEquals(Current, _saved);

    /// <summary>Applies <paramref name="command"/>; a command that changes nothing isn't recorded. Returns true if the document changed.</summary>
    public bool Apply(IEditCommand<TDocument> command)
    {
        ArgumentNullException.ThrowIfNull(command);
        var changed = command.Apply(Current);
        if (_consequences is not null && !ReferenceEquals(changed, Current)) changed = _consequences(Current, changed);
        if (ReferenceEquals(changed, Current) || _comparer.Equals(changed, Current)) return false;
        _undo.AddLast(new HistoryEntry(command.Description, Current, changed));
        if (_undo.Count > HistoryLimit) _undo.RemoveFirst();
        _redo.Clear();
        SetCurrent(changed);
        return true;
    }

    public bool Undo()
    {
        if (_undo.Last is not { } last) return false;
        _undo.RemoveLast();
        _redo.Push(last.Value);
        SetCurrent(last.Value.Before);
        return true;
    }

    public bool Redo()
    {
        if (!_redo.TryPop(out var entry)) return false;
        _undo.AddLast(entry);
        SetCurrent(entry.After);
        return true;
    }

    /// <summary>Records that the current document is saved, e.g. to a draft or a file.</summary>
    public void MarkSaved() => _saved = Current;

    /// <summary>
    /// Records that <paramref name="document"/>, a version of this document, is saved. If it has been changed
    /// since that version was taken, it stays modified.
    /// </summary>
    public void MarkSaved(TDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        _saved = document;
    }

    /// <summary>Replaces the document and clears the history, e.g. after updating an embedded module (HP-16).</summary>
    public void Replace(TDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        _undo.Clear();
        _redo.Clear();
        _saved = document;
        SetCurrent(document);
    }

    private void SetCurrent(TDocument document)
    {
        Current = document;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private sealed record HistoryEntry(string Description, TDocument Before, TDocument After);
}
