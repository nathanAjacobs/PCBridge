using SharpHook.Data;

namespace PCBridge.Client.Services;

public readonly record struct RegisteredShortcut
{
    public KeyboardCombo? Combo { get; private init; }
    public KeyboardChord? Chord { get; private init; }

    public RegisteredShortcut(KeyboardCombo value)
    {
        Combo = value;
    }

    public RegisteredShortcut(KeyboardChord value)
    {
        Chord = value;
    }
}

public class MessageRouterService : BackgroundService
{
    private readonly KeyboardComboListenerService _listenerService;
    private readonly KeyboardComboSimulatorService _simulatorService;
    private readonly MessageConnection _messageConnection;
    private readonly ILogger _logger;

    private readonly Dictionary<RegisteredShortcut, List<string>> _registeredSendMessagesLookup = [];

    public void AddMessageToRegisteredShortcut(RegisteredShortcut shortcut, string message)
    {
        if (shortcut.Combo is not null)
        {
            List<string> messages;

            if (_registeredSendMessagesLookup.TryGetValue(shortcut, out List<string>? tempMessages))
            {
                messages = tempMessages;
            }
            else
            {
                messages = [];
                _registeredSendMessagesLookup[shortcut] = messages;
            }

            messages.Add(message);
            _logger.LogInformation("Added message to shortcut: {Shortcut}, Message: {Message}", shortcut, message);

            if (!_listenerService.IsComboRegistered(shortcut.Combo.Value))
            {
                _listenerService.RegisterCombo(shortcut.Combo.Value, () =>
                {
                    _logger.LogInformation("Combo {Combo} triggered", shortcut.Combo);
                    if (_registeredSendMessagesLookup.TryGetValue(shortcut, out List<string>? messages))
                    {
                        foreach (var msg in messages)
                        {
                            _messageConnection.BroadcastMessage(msg);
                            _logger.LogInformation("Sent message: {Message}", msg);
                        }
                    }
                });
            }
        }
        else if (shortcut.Chord is not null)
        {
            if (_listenerService.IsChordRegistered(shortcut.Chord.Value))
            {
                _logger.LogWarning("Chord {Chord} is already registered.", shortcut.Chord);
                return;
            }
        }
        else
        {
            throw new ArgumentException("Shortcut must be either a Combo or a Chord.");
        }

        _registeredSendMessagesLookup[shortcut] ??= [];
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    public MessageRouterService(KeyboardComboListenerService listenerService, KeyboardComboSimulatorService simulatorService, MessageConnection messageConnection, ILogger<MessageRouterService> logger)
    {
        _listenerService = listenerService;
        _simulatorService = simulatorService;
        _messageConnection = messageConnection;
        _logger = logger;

        _logger.LogInformation("MessageRouterService initialized");
        Random rnd = new(DateTime.Now.Millisecond);
        KeyCode keyCode = rnd.Next() % 2 == 0 ? KeyCode.VcA : KeyCode.VcB;
        AddMessageToRegisteredShortcut(new RegisteredShortcut(new KeyboardCombo(ModifierKeys.Ctrl, keyCode)), $"Ctrl+{keyCode} triggered");
        //_listenerService.RegisterCombo(new KeyboardCombo(ModifierKeys.Ctrl, KeyCode.VcA), () =>
        //{
        //    _logger.LogInformation("Ctrl+A shortcut triggered");
        //});

        //_listenerService.RegisterChord(new KeyboardChord(
        //    new KeyboardCombo(ModifierKeys.Ctrl, KeyCode.VcB),
        //    new KeyboardCombo(ModifierKeys.None, KeyCode.VcC)),
        //    () =>
        //    {
        //        _logger.LogInformation("Ctrl+A followed by Ctrl+C chord triggered");
        //    });
    }
}
