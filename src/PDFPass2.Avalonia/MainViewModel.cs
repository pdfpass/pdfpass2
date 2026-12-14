using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using PDFPass2.Main;

namespace PDFPass2.Avalonia;

/// <summary>In-memory view state owned by the main window and updated on its UI thread.</summary>
public sealed class MainViewModel : IMainView, INotifyPropertyChanged
{
    private string _inputFile = "";
    private string _outputFile = "";
    private string _userPassword = "";
    private string? _ownerPassword;
    private bool _watermarkEnabled;
    private int _watermarkOpacityPercent = 20;
    private string _watermarkText = "";
    private bool _lockOnStart;
    private string _status = "";
    private bool _isBusy;
    private bool _isHostBusy;
    private bool _isInputLocked;
    private bool _raisingCloseRequest;

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? CloseRequested;

    public string InputFile
    {
        get => _inputFile;
        set => SetField(ref _inputFile, value);
    }

    public string OutputFile
    {
        get => _outputFile;
        set => SetField(ref _outputFile, value);
    }

    public string UserPassword
    {
        get => _userPassword;
        set => SetField(ref _userPassword, value);
    }

    public string? OwnerPassword
    {
        get => _ownerPassword;
        set => SetField(ref _ownerPassword, value);
    }

    public bool WatermarkEnabled
    {
        get => _watermarkEnabled;
        set => SetField(ref _watermarkEnabled, value);
    }

    public int WatermarkOpacityPercent
    {
        get => _watermarkOpacityPercent;
        set => SetField(ref _watermarkOpacityPercent, value);
    }

    public string WatermarkText
    {
        get => _watermarkText;
        set => SetField(ref _watermarkText, value);
    }

    public bool LockOnStart
    {
        get => _lockOnStart;
        set => SetField(ref _lockOnStart, value);
    }

    public string Status => _status;
    public bool IsBusy => _isBusy || _isHostBusy;
    public bool IsInputLocked => _isInputLocked;

    public void SetStatus(string message) => SetField(ref _status, message, nameof(Status));
    public void SetBusy(bool isBusy) => SetBusyFlag(ref _isBusy, isBusy);
    internal void SetHostBusy(bool isBusy) => SetBusyFlag(ref _isHostBusy, isBusy);

    private void SetBusyFlag(ref bool flag, bool value)
    {
        var wasBusy = IsBusy;
        flag = value;
        if (IsBusy != wasBusy)
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBusy)));
    }
    public void UpdateView(bool isInputLocked) => SetField(ref _isInputLocked, isInputLocked, nameof(IsInputLocked));

    public void Close()
    {
        if (IsBusy || _raisingCloseRequest)
            return;

        _raisingCloseRequest = true;
        try
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            _raisingCloseRequest = false;
        }
    }

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
