using SharpHook.Data;

namespace PCBridge.Client.Utils;

public static class KeyboardUtility
{
    public static bool IsModifierKey(KeyCode keyCode)
    {
        return keyCode == KeyCode.VcLeftControl || keyCode == KeyCode.VcRightControl ||
               keyCode == KeyCode.VcLeftShift || keyCode == KeyCode.VcRightShift ||
               keyCode == KeyCode.VcLeftAlt || keyCode == KeyCode.VcRightAlt ||
               keyCode == KeyCode.VcLeftMeta || keyCode == KeyCode.VcRightMeta;
    }
}
