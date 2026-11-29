using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MovToH264.Models;

public abstract class TreeNode : INotifyPropertyChanged
{
    public string Name { get; }

    public string FullPath { get; }

    protected TreeNode(string name, string fullPath)
    {
        Name = name;
        FullPath = fullPath;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public sealed class FolderNode : TreeNode
{
    public ObservableCollection<TreeNode> Children { get; } = new();

    public TimeSpan? TotalDuration { get; private set; }

    public string DurationText { get; private set; } = "";

    public FolderNode(string name, string fullPath)
        : base(name, fullPath)
    {
    }

    public void SetTotalDuration(TimeSpan? totalDuration, string durationText)
    {
        TotalDuration = totalDuration;
        DurationText = durationText;
    }
}

public sealed class MovieFileNode : TreeNode
{
    private double progress;
    private string status = "Oczekuje";
    private bool isIndeterminate;
    private string outputSizeText;

    public string OutputPath { get; }

    public bool IsFinished { get; set; }

    public TimeSpan? Duration { get; }

    public string DurationText { get; }

    public string SourceSizeText { get; }

    public string OutputSizeText
    {
        get => outputSizeText;
        set
        {
            if (outputSizeText == value)
                return;

            outputSizeText = value;
            OnPropertyChanged();
        }
    }

    public double Progress
    {
        get => progress;
        set
        {
            if (value is not (0d or 100d) && Math.Abs(progress - value) < 0.05)
                return;

            progress = value;
            OnPropertyChanged();
        }
    }

    public string Status
    {
        get => status;
        set
        {
            if (status == value)
                return;

            status = value;
            OnPropertyChanged();
        }
    }

    public bool IsIndeterminate
    {
        get => isIndeterminate;
        set
        {
            if (isIndeterminate == value)
                return;

            isIndeterminate = value;
            OnPropertyChanged();
        }
    }

    public MovieFileNode(string name, string fullPath, string outputPath, TimeSpan? duration, string durationText, string sourceSizeText, string outputSizeText)
        : base(name, fullPath)
    {
        OutputPath = outputPath;
        Duration = duration;
        DurationText = durationText;
        SourceSizeText = sourceSizeText;
        this.outputSizeText = outputSizeText;
    }
}
