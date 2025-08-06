using SharpHook;
using SharpHook.Data;

namespace PCBridge.Client.Services;

public class KeyboardComboSimulatorService
{
    private void SimulateKeys(IList<KeyCode> combo)
    {
        var simulator = new EventSimulator();

        foreach (KeyCode key in combo)
        {
            simulator.SimulateKeyPress(key);
        }
    }

    //private KeyCode ParseKeyCode(string keyName)
    //{
    //    return Enum.Parse<KeyCode>($"Vc{keyName}");
    //}
}
