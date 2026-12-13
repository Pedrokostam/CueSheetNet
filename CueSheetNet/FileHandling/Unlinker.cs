using Microsoft.Extensions.Logging;

namespace CueSheetNet.FileHandling;

public record Unlinker(bool NoCache = false) : IFileManagement, IDisposable
{
    public readonly record struct UndoToken
    {
        private Unlinker _undoable { get; }
        public void Undo() => _undoable.Cancel();
        internal UndoToken(Unlinker unlinker)
        {
            _undoable = unlinker;
        }
    }
    private bool _disposedValue;
    private string? _bin = null;
    private ILogger? _logger;
    private CueSheet? _sheet;
    private readonly List<(string source, string cache)> _cachedFiles = [];

    public void Cancel()
    {
        if (_cachedFiles.Count == 0)
        {
            return;
        }
        foreach (var (source, cache) in _cachedFiles)
        {
            File.Move(cache, source);
        }
        _bin = null;
        _cachedFiles.Clear();
    }

    public CueSheet? Finish()
    {
        return null;
    }

    public void Prepare(CueSheet sheet, ILogger logger)
    {
        _logger = logger;
        _sheet = sheet;
        _bin = null;
        _cachedFiles.Clear();
        if (NoCache)
        {
            return;
        }
        var tempath = Path.GetTempPath();
        var bin = Directory.CreateDirectory(Path.Join(tempath, "CueSharp_cache_" + DateTime.UtcNow.ToString("yyyy-MM-dd-HH-mm-ss-ff")));
        _bin = bin.Exists ? bin.FullName : throw new DirectoryNotFoundException($"Could not find the cache directory at {bin.FullName}");
    }
    public void Process()
    {
        ArgumentNullException.ThrowIfNull(_sheet);
        Process(_sheet.Files.Select(x => x.Info));
        Process(_sheet.AdditionalFiles.Select(x => x.Info));
        if (_sheet.SourceFile?.Exists ?? false)
        {
            Process([_sheet.SourceFile]);
        }
    }
    private void Process(IEnumerable<FileInfo?> files)
    {
        foreach (var item in files)
        {
            if (item is null)
            {
                continue;
            }
            if (_bin is not null)
            {
                var cachedPath = Path.Join(_bin, item.Name);
                item.MoveTo(cachedPath);
                _cachedFiles.Add((item.FullName, cachedPath));
            }
            else
            {
                item.Delete();
            }
        }
    }

    public UndoToken GetToken() => new UndoToken(this);

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposedValue)
        {
            if (disposing)
            {
                Cancel();
            }
            _disposedValue = true;
        }
    }

    public void Dispose()
    {
        // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }




}
