using SharpHook;
using SharpHook.Data;
using SharpHook.Reactive;
using static PCBridge.Client.Utils.KeyboardUtility;

namespace PCBridge.Client.Services;

[Flags]
public enum ModifierKeys
{
    None = 0,
    Ctrl = 1,
    Shift = 2,
    Alt = 4,
    Win = 8
}

// Record representing a keyboard combo (modifier keys + activation key)
public record struct KeyboardCombo(ModifierKeys Modifiers, KeyCode Key);

// Record representing a keyboard chord (sequence of combos)
public record struct KeyboardChord(KeyboardCombo First, KeyboardCombo Second);

public class KeyboardComboListenerService : BackgroundService
{
    private readonly SimpleReactiveGlobalHook _hook = new SimpleReactiveGlobalHook();
    private readonly Dictionary<KeyCode, bool> _activeKeys = new();
    
    // Dictionary to store combos and their callbacks
    private readonly Dictionary<KeyboardCombo, Action> _combos = new();
    
    // Dictionary to store chords and their callbacks
    private readonly Dictionary<KeyboardChord, Action> _chords = new();
    
    // Track chord sequence detection
    private KeyboardCombo? _firstPartOfChord = null;
    private DateTime _lastKeyPressTime = DateTime.MinValue;
    private readonly TimeSpan _chordTimeout = TimeSpan.FromMilliseconds(10000);
    private readonly ILogger _logger;

    public KeyboardComboListenerService(ILogger<KeyboardComboListenerService> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        SetupKeyboardHook();
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private void SetupKeyboardHook()
    {
        _hook.KeyPressed.Subscribe(OnKeyPressed);
        _hook.KeyReleased.Subscribe(OnKeyReleased);
        _hook.RunAsync();
    }

    private void OnKeyPressed(KeyboardHookEventArgs e)
    {
        _activeKeys[e.Data.KeyCode] = true;

        bool needToCheckForCombo = !CheckForChords(e.Data.KeyCode);

        if (needToCheckForCombo)
        {
            CheckForCombos(e.Data.KeyCode);
        }
    }

    private void OnKeyReleased(KeyboardHookEventArgs e)
    {
        _activeKeys[e.Data.KeyCode] = false;
    }

    private void CheckForCombos(KeyCode activationKey)
    {
        if (IsModifierKey(activationKey))
        {
            return;
        }

        var currentModifiers = GetCurrentModifiers();

        KeyboardCombo comboToMatch = new(currentModifiers, activationKey);

        if (_combos.TryGetValue(comboToMatch, out Action? action))
        {
            action.Invoke();
        }
    }

    private bool CheckForChords(KeyCode activationKey)
    {
        if (IsModifierKey(activationKey))
        {
            return false;
        }

        var now = DateTime.Now;
        var currentModifiers = GetCurrentModifiers();

        // Check if the chord timeout has elapsed
        if (now - _lastKeyPressTime > _chordTimeout)
        {
            _firstPartOfChord = null;
            _logger.LogInformation("Chord timeout exceeded, resetting first part of chord.");
        }

        KeyboardCombo currentCombo = new KeyboardCombo(currentModifiers, activationKey);

        // If we've already detected the first part of a chord
        if (_firstPartOfChord is not null)
        {

            KeyboardChord keyboardChord = new KeyboardChord(_firstPartOfChord.Value, currentCombo);

            if (_chords.TryGetValue(keyboardChord, out Action? action))
            {
                action.Invoke();
                _firstPartOfChord = null; // Reset after executing the chord
                return true;
            }
        }
        else
        {
            // Check if the current key combo matches the first part of any chord
            foreach (var chord in _chords.Keys)
            {
                if (currentCombo.Equals(chord.First))
                {
                    _logger.LogInformation("Detected first part of chord: {Chord}", chord.First);
                    _firstPartOfChord = chord.First;
                    _lastKeyPressTime = now;
                    return true;
                }
            }
        }

        return false;
    }

    private ModifierKeys GetCurrentModifiers()
    {
        ModifierKeys modifiers = ModifierKeys.None;
        
        if (IsKeyPressed(KeyCode.VcLeftControl) || IsKeyPressed(KeyCode.VcRightControl))
            modifiers |= ModifierKeys.Ctrl;
        
        if (IsKeyPressed(KeyCode.VcLeftShift) || IsKeyPressed(KeyCode.VcRightShift))
            modifiers |= ModifierKeys.Shift;
            
        if (IsKeyPressed(KeyCode.VcLeftAlt) || IsKeyPressed(KeyCode.VcRightAlt))
            modifiers |= ModifierKeys.Alt;
            
        if (IsKeyPressed(KeyCode.VcLeftMeta) || IsKeyPressed(KeyCode.VcRightMeta))
            modifiers |= ModifierKeys.Win;
            
        return modifiers;
    }

    private bool IsKeyPressed(KeyCode keyCode)
    {
        return _activeKeys.TryGetValue(keyCode, out bool isPressed) && isPressed;
    }

    public void RegisterCombo(KeyboardCombo combo, Action callback)
    {
        _combos[combo] = callback;
    }

    public bool UnregisterCombo(KeyboardCombo combo)
    {
        return _combos.Remove(combo);
    }

    public void RegisterChord(KeyboardChord chord, Action callback)
    {
        _chords[chord] = callback;
    }

    public bool UnregisterChord(KeyboardChord chord)
    {
        return _chords.Remove(chord);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _hook.Dispose();

        return base.StopAsync(cancellationToken);
    }

    /// <summary>
    /// </summary>
    /// <param name="combo"></param>
    /// <returns>true if the combo is the first part of a registered chord or it is a registered combo</returns>
    public bool IsComboRegistered(KeyboardCombo combo)
    {
        foreach (var chord in _chords.Keys)
        {
            if (chord.First.Equals(combo))
            {
                return true;
            }
        }

        return _combos.ContainsKey(combo);
    }

    public bool IsChordRegistered(KeyboardChord chord)
    {
        return _chords.ContainsKey(chord);
    }
}