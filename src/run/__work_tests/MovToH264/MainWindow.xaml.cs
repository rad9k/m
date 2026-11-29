using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Microsoft.Win32;
using MovToH264.Models;
using MovToH264.Services;

namespace MovToH264;

public partial class MainWindow : Window
{
    private readonly FfmpegLocator ffmpegLocator = new();
    private readonly ObservableCollection<TreeNode> rootNodes = new();
    private List<MovieFileNode> movieFiles = new();
    private CancellationTokenSource? conversionCancellation;
    private string? selectedDirectory;
    private bool isConverting;
    private bool isCopying;
    private bool isScanning;
    private int progressGeneration;
    private int lastReportedFilePercent = -1;

    public MainWindow()
    {
        InitializeComponent();
        FileTree.ItemsSource = rootNodes;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        Dispatcher.BeginInvoke(new Action(PickFolder));
    }

    private void ChooseDirectoryButton_Click(object sender, RoutedEventArgs e)
    {
        PickFolder();
    }

    private async void ConvertButton_Click(object sender, RoutedEventArgs e)
    {
        await ConvertAllAsync();
    }

    private async void CopyOutputButton_Click(object sender, RoutedEventArgs e)
    {
        await CopyOutputAsync();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        conversionCancellation?.Cancel();
    }

    private async void PickFolder()
    {
        if (isConverting || isCopying || isScanning)
            return;

        var dialog = new OpenFolderDialog
        {
            Title = "Wybierz katalog z plikami MOV",
            Multiselect = false,
            InitialDirectory = selectedDirectory
        };

        if (dialog.ShowDialog(this) != true)
            return;

        await LoadDirectoryAsync(dialog.FolderName);
    }

    private async Task LoadDirectoryAsync(string directoryPath)
    {
        if (isScanning || isConverting || isCopying)
            return;

        isScanning = true;
        ChooseDirectoryButton.IsEnabled = false;
        ConvertButton.IsEnabled = false;
        CopyOutputButton.IsEnabled = false;
        selectedDirectory = directoryPath;
        SelectedDirectoryText.Text = directoryPath;
        OverallStatusText.Text = "Skanowanie…";
        TotalDurationText.Text = "";
        OverallProgressBar.Value = 0;
        rootNodes.Clear();
        movieFiles = new List<MovieFileNode>();

        try
        {
            (FolderNode? root, List<MovieFileNode> files) scan = await Task.Run<(FolderNode?, List<MovieFileNode>)>(() =>
            {
                FolderNode? scannedRoot = MovFileScanner.Scan(directoryPath);
                if (scannedRoot == null)
                    return (null, new List<MovieFileNode>());

                List<MovieFileNode> scannedFiles = MovFileScanner.CollectFiles(scannedRoot);
                ConversionResume.Apply(directoryPath, scannedFiles);
                return (scannedRoot, scannedFiles);
            });
            if (scan.root == null)
            {
                OverallStatusText.Text = "Brak plików MOV w tym katalogu.";
                return;
            }

            rootNodes.Add(scan.root);
            movieFiles = scan.files;
            TotalDurationText.Text = $"Suma wszystkich: {MovieFileText.FormatDuration(scan.root.TotalDuration)}";
            ShowQueueStatus();
        }
        catch (Exception exception)
        {
            OverallStatusText.Text = exception.Message;
        }
        finally
        {
            isScanning = false;
            ChooseDirectoryButton.IsEnabled = !isConverting && !isCopying;
            ConvertButton.IsEnabled = !isConverting && !isCopying && movieFiles.Any(file => !file.IsFinished);
            CopyOutputButton.IsEnabled = !isConverting && !isCopying && selectedDirectory != null;
        }
    }

    private async Task ConvertAllAsync()
    {
        if (isConverting || isCopying || movieFiles.Count == 0)
            return;

        if (!EnsureFfmpeg())
            return;

        string ffmpegPath = ffmpegLocator.FfmpegPath!;
        string ffprobePath = ffmpegLocator.FfprobePath!;
        var converter = new MovToH264Converter(ffmpegPath, ffprobePath);
        ConversionProgressStore progressStore = ConversionProgressStore.Load(selectedDirectory!);

        isConverting = true;
        conversionCancellation = new CancellationTokenSource();
        CancellationToken cancellationToken = conversionCancellation.Token;
        SetConversionUiState(isRunning: true);

        int processedFileCount = movieFiles.Count(file => file.IsFinished);
        int failedFileCount = 0;
        bool wasCancelled = false;
        OverallProgressBar.Value = movieFiles.Count == 0 ? 0 : processedFileCount * 100d / movieFiles.Count;

        try
        {
            foreach (MovieFileNode movieFile in movieFiles)
            {
                if (movieFile.IsFinished)
                    continue;

                cancellationToken.ThrowIfCancellationRequested();
                ResetFile(movieFile);
                movieFile.Status = "Konwersja…";
                movieFile.IsIndeterminate = true;
                lastReportedFilePercent = -1;

                int fileGeneration = progressGeneration;
                int processedBeforeThisFile = processedFileCount;
                var fileProgress = new Progress<double>(percent =>
                {
                    if (fileGeneration != progressGeneration)
                        return;

                    ApplyFileProgress(movieFile, percent, processedBeforeThisFile);
                });

                try
                {
                    await converter.ConvertAsync(movieFile.FullPath, movieFile.OutputPath, fileProgress, cancellationToken);
                    movieFile.IsIndeterminate = false;
                    movieFile.Progress = 100;
                    movieFile.Status = "Gotowe";
                    movieFile.IsFinished = true;
                    long? outputLength = MovieFileText.TryGetFileLength(movieFile.OutputPath);
                    movieFile.OutputSizeText = MovieFileText.FormatOutputSize(outputLength);
                    progressStore.MarkCompleted(
                        movieFile.FullPath,
                        MovieFileText.TryGetFileLength(movieFile.FullPath) ?? 0,
                        outputLength ?? 0,
                        movieFile.Duration?.TotalSeconds);
                    processedFileCount++;
                }
                catch (OperationCanceledException)
                {
                    movieFile.IsIndeterminate = false;
                    movieFile.Status = "Anulowano";
                    throw;
                }
                catch (Exception exception)
                {
                    movieFile.IsIndeterminate = false;
                    movieFile.Status = exception.Message;
                    failedFileCount++;
                    processedFileCount++;
                }
                finally
                {
                    progressGeneration++;
                }

                UpdateOverall(processedFileCount, currentFileFraction: 0);
            }
        }
        catch (OperationCanceledException)
        {
            wasCancelled = true;
        }
        finally
        {
            conversionCancellation.Dispose();
            conversionCancellation = null;
            isConverting = false;
            SetConversionUiState(isRunning: false);
            ShowQueueStatus();
            if (wasCancelled)
                OverallStatusText.Text = "Anulowano. " + OverallStatusText.Text;
            if (failedFileCount > 0)
                OverallStatusText.Text += $" Błędy: {failedFileCount}.";
        }
    }

    private void ShowQueueStatus()
    {
        int total = movieFiles.Count;
        int finished = movieFiles.Count(file => file.IsFinished);
        int remaining = total - finished;
        ConvertButton.IsEnabled = !isConverting && !isCopying && remaining > 0;
        CopyOutputButton.IsEnabled = !isConverting && !isCopying && !isScanning && selectedDirectory != null;
        if (total == 0)
        {
            ConvertButton.Content = "Konwertuj";
            return;
        }

        if (remaining == 0)
        {
            OverallStatusText.Text = $"Wszystkie pliki są ukończone ({finished}).";
            ConvertButton.Content = "Konwertuj";
            OverallProgressBar.Value = 100;
            return;
        }

        MovieFileNode nextFile = movieFiles.First(file => !file.IsFinished);
        ConvertButton.Content = finished == 0 ? "Konwertuj" : "Wznów";
        OverallStatusText.Text = finished == 0
            ? $"Pliki MOV: {total}. Gotowe do konwersji."
            : $"Ukończone {finished} / {total}. Wznowienie od {nextFile.Name}.";
        OverallProgressBar.Value = finished * 100d / total;
    }

    private void ApplyFileProgress(MovieFileNode movieFile, double percent, int completedFileCount)
    {
        int reportedPercent = (int)Math.Round(percent);
        if (reportedPercent == lastReportedFilePercent && reportedPercent < 99)
            return;

        lastReportedFilePercent = reportedPercent;
        movieFile.IsIndeterminate = false;
        movieFile.Progress = percent;
        movieFile.Status = $"{reportedPercent}%";
        UpdateOverall(completedFileCount, percent / 100d);
    }

    private void UpdateOverall(int completedFileCount, double currentFileFraction)
    {
        if (movieFiles.Count == 0)
            return;

        double fraction = (completedFileCount + currentFileFraction) / movieFiles.Count;
        OverallProgressBar.Value = Math.Clamp(fraction * 100d, 0d, 100d);
        OverallStatusText.Text = $"Konwersja {Math.Min(completedFileCount + 1, movieFiles.Count)} / {movieFiles.Count}";
    }

    private bool EnsureFfmpeg()
    {
        if (!string.IsNullOrEmpty(ffmpegLocator.FfmpegPath) && !string.IsNullOrEmpty(ffmpegLocator.FfprobePath))
            return true;

        if (ffmpegLocator.TryLocate())
            return true;

        MessageBox.Show(
            this,
            "Nie znaleziono ffmpeg i ffprobe na PATH ani obok programu. Wskaż plik ffmpeg.exe. ffprobe.exe musi leżeć w tym samym katalogu.",
            "FFmpeg",
            MessageBoxButton.OK,
            MessageBoxImage.Information);

        var dialog = new OpenFileDialog
        {
            Title = "Wskaż ffmpeg.exe",
            Filter = "ffmpeg.exe|ffmpeg.exe|Programy|*.exe",
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) != true)
        {
            OverallStatusText.Text = "Brak FFmpeg. Konwersja nie została uruchomiona.";
            return false;
        }

        if (ffmpegLocator.TryUseFfmpegExecutable(dialog.FileName))
            return true;

        MessageBox.Show(
            this,
            "W katalogu wskazanego ffmpeg.exe nie ma ffprobe.exe.",
            "FFmpeg",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        OverallStatusText.Text = "Brak ffprobe.exe obok ffmpeg.exe.";
        return false;
    }

    private void SetConversionUiState(bool isRunning)
    {
        ChooseDirectoryButton.IsEnabled = !isRunning;
        ConvertButton.IsEnabled = !isRunning && movieFiles.Any(file => !file.IsFinished);
        CopyOutputButton.IsEnabled = !isRunning && selectedDirectory != null;
        CancelButton.IsEnabled = isRunning;
    }

    private async Task CopyOutputAsync()
    {
        if (isConverting || isCopying || isScanning)
            return;

        if (string.IsNullOrEmpty(selectedDirectory))
        {
            OverallStatusText.Text = "Najpierw wybierz katalog źródłowy.";
            return;
        }

        var dialog = new OpenFolderDialog
        {
            Title = "Wybierz katalog, w którym powstanie _out",
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != true)
            return;

        string sourceRoot = selectedDirectory;
        isCopying = true;
        conversionCancellation = new CancellationTokenSource();
        CancellationToken cancellationToken = conversionCancellation.Token;
        SetConversionUiState(isRunning: true);
        OverallProgressBar.Value = 0;
        OverallStatusText.Text = "Przygotowanie kopiowania…";

        bool wasCancelled = false;
        string? errorMessage = null;
        Mp4CopyResult result = default;
        try
        {
            var progress = new Progress<Mp4CopyProgress>(report =>
            {
                OverallProgressBar.Value = report.Total == 0 ? 0 : report.Completed * 100d / report.Total;
                OverallStatusText.Text = report.Total == 0
                    ? "Tworzenie struktury katalogów…"
                    : $"Kopiowanie {report.Completed + 1} / {report.Total}: {report.FileName}";
            });
            result = await Mp4TreeCopier.CopyAsync(sourceRoot, dialog.FolderName, progress, cancellationToken);
            OverallProgressBar.Value = 100;
        }
        catch (OperationCanceledException)
        {
            wasCancelled = true;
        }
        catch (Exception exception)
        {
            errorMessage = exception.Message;
        }
        finally
        {
            conversionCancellation.Dispose();
            conversionCancellation = null;
            isCopying = false;
            SetConversionUiState(isRunning: false);
            ShowQueueStatus();
        }

        if (wasCancelled)
            OverallStatusText.Text = "Anulowano kopiowanie.";
        else if (errorMessage != null)
            OverallStatusText.Text = errorMessage;
        else if (result.FailedFileCount == 0)
            OverallStatusText.Text = $"Skopiowano {result.CopiedFileCount} plików MP4 do {result.OutputRoot}.";
        else
            OverallStatusText.Text = $"Skopiowano {result.CopiedFileCount} z {result.TotalFileCount} plików MP4 do {result.OutputRoot}. Błędy: {result.FailedFileCount}.";
    }

    private static void ResetFile(MovieFileNode movieFile)
    {
        movieFile.IsIndeterminate = false;
        movieFile.Progress = 0;
        movieFile.Status = "Oczekuje";
    }
}
