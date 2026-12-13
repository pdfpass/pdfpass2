using System.Collections.Generic;
using PDFPass2.Main;
using Xunit;

namespace PDFPass2.Avalonia.Tests;

public sealed class MainViewModelTests
{
    [Fact]
    public void ContractUpdatesObservableStateWithoutChangingOtherFields()
    {
        var model = new MainViewModel();
        IMainView view = model;
        var changes = new List<string?>();
        model.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        Assert.Equal(20, view.WatermarkOpacityPercent);
        Assert.Null(view.OwnerPassword);
        Assert.False(model.IsBusy);
        Assert.False(model.IsInputLocked);

        view.InputFile = " input.pdf ";
        view.OutputFile = " output.pdf ";
        view.UserPassword = "fixture user";
        view.OwnerPassword = "fixture owner";
        view.WatermarkEnabled = true;
        model.WatermarkOpacityPercent = 35;
        view.WatermarkText = "fixture watermark";
        view.LockOnStart = true;
        view.SetStatus("Fixture status");
        view.UpdateView(true);

        Assert.Equal(" input.pdf ", model.InputFile);
        Assert.Equal(" output.pdf ", model.OutputFile);
        Assert.Equal("fixture user", model.UserPassword);
        Assert.Equal("fixture owner", model.OwnerPassword);
        Assert.True(model.WatermarkEnabled);
        Assert.Equal(35, view.WatermarkOpacityPercent);
        Assert.Equal("fixture watermark", model.WatermarkText);
        Assert.True(model.LockOnStart);
        Assert.Equal("Fixture status", model.Status);
        Assert.True(model.IsInputLocked);
        Assert.False(model.IsBusy);

        view.UpdateView(false);
        view.UpdateView(false);
        view.OwnerPassword = null;
        view.OwnerPassword = null;
        Assert.False(model.IsInputLocked);
        Assert.Null(model.OwnerPassword);
        Assert.Equal(
            [
                nameof(model.InputFile), nameof(model.OutputFile), nameof(model.UserPassword),
                nameof(model.OwnerPassword), nameof(model.WatermarkEnabled), nameof(model.WatermarkOpacityPercent),
                nameof(model.WatermarkText), nameof(model.LockOnStart), nameof(model.Status),
                nameof(model.IsInputLocked), nameof(model.IsInputLocked), nameof(model.OwnerPassword)
            ],
            changes);
    }

    [Fact]
    public void SameValueBindingEchoDoesNotReenterNotification()
    {
        var model = new MainViewModel();
        IMainView view = model;
        var notifications = 0;
        model.PropertyChanged += (_, e) =>
        {
            Assert.Equal(nameof(model.InputFile), e.PropertyName);
            Assert.Equal(1, ++notifications);
            Assert.Equal("input.pdf", model.InputFile);
            model.InputFile = "input.pdf";
        };

        view.InputFile = "input.pdf";
        view.InputFile = "input.pdf";

        Assert.Equal(1, notifications);
    }

    [Fact]
    public void BusyStateSuppressesCloseButAllowsPresenterUpdates()
    {
        var model = new MainViewModel();
        IMainView view = model;
        var busyChanges = new List<bool>();
        var requests = 0;
        model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(model.IsBusy))
                busyChanges.Add(model.IsBusy);
        };
        model.CloseRequested += (_, _) => requests++;

        view.SetBusy(true);
        view.SetBusy(true);
        view.Close();
        view.OutputFile = "output.pdf";
        view.SetStatus("Working");

        Assert.True(model.IsBusy);
        Assert.Equal(0, requests);
        Assert.Equal("output.pdf", model.OutputFile);
        Assert.Equal("Working", model.Status);

        view.SetBusy(false);
        view.SetBusy(false);
        Assert.False(model.IsBusy);
        Assert.Equal(0, requests);
        view.Close();
        Assert.Equal(1, requests);
        Assert.Equal([true, false], busyChanges);
    }

    [Fact]
    public void CloseIgnoresNestedRequestsAndAllowsALaterAttempt()
    {
        var model = new MainViewModel();
        var requests = 0;
        model.CloseRequested += (_, _) =>
        {
            // Limit the echo so a regression fails the assertion rather than overflowing the stack.
            if (++requests == 1)
                model.Close();
        };

        model.Close();
        Assert.Equal(1, requests);
        model.Close();
        Assert.Equal(2, requests);
    }
}
