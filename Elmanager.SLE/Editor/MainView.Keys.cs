using System;
using Avalonia.Input;
using Avalonia.Interactivity;
using Elmanager.LevelEditor;
using Elmanager.LevelEditor.Input;
using Elmanager.SLE.Platform;
using Elmanager.SLE.Shortcuts;

namespace Elmanager.SLE.Editor;

public partial class MainView
{
    private readonly AvaloniaKeyboardState _keyboardState = new();

    IKeyboardState ILevelEditor.KeyboardState => _keyboardState;

    private void OnLostFocus(object? sender, RoutedEventArgs e)
    {
        if (IsKeyboardFocusWithin)
        {
            return;
        }

        _keyboardState.Clear();
        if (_playController.PlayingOrPaused)
        {
            _playController.UpdateInputKeys(_keyboardState);
        }
    }

    private void OnPlayingKeyUp(object? sender, KeyEventArgs e)
    {
        if (RootDialogHost.IsOpen)
        {
            return;
        }

        _keyboardState.OnKeyUp(e.Key);
        if (!_playController.PlayingOrPaused)
        {
            return;
        }

        _playController.UpdateInputKeys(_keyboardState);
    }

    private void OnPlayingKeyDown(object? sender, KeyEventArgs e)
    {
        if (RootDialogHost.IsOpen)
        {
            return;
        }

        _keyboardState.OnKeyDown(e.Key);
        if (!_playController.PlayingOrPaused)
        {
            return;
        }

        _playController.UpdateInputKeys(_keyboardState);

        if (FindFocusSensitiveCommand(e.Key, e.KeyModifiers) is
        { } command and (EditorCommand.PlayPause or EditorCommand.StopPlaying))
        {
            ExecuteCommand(command);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            ExitFullscreen();
            OnStopClick(sender, new RoutedEventArgs());
            e.Handled = true;
        }
        else if (_playController.Playing && _playController.Settings.DisableShortcuts)
        {
            e.Handled = true;
        }
    }

    private void OnKeyUp(object? sender, KeyEventArgs e)
    {
        if (RootDialogHost.IsOpen)
        {
            return;
        }

        if (!_playController.PlayingOrPaused)
        {
            _keyboardState.OnKeyUp(e.Key);
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (RootDialogHost.IsOpen)
        {
            return;
        }

        if (!_playController.PlayingOrPaused)
        {
            _keyboardState.OnKeyDown(e.Key);
        }

        if (e.Handled)
        {
            return;
        }

        if (!IsEditingTextWith(e.Key, e.KeyModifiers))
        {
            if (FindFocusSensitiveCommand(e.Key, e.KeyModifiers) is { } command && CanExecuteShortcut(command))
            {
                ExecuteCommand(command);
                e.Handled = true;
                return;
            }

            if (_shortcuts.FindToolAction(_currentTool.GetType(), e.Key, e.KeyModifiers) is { } action)
            {
                ActivateHoveredView();
                SetPendingModification(_currentTool.PerformAction(action));
                UpdateToolHelp();
            }
        }

        RedrawScene();
    }
}
