namespace StreamDeck2Tizen.Core;

public static class RemoteKeys
{
    public const string Power = "KEY_POWER";

    public static IReadOnlyList<(string Code, string Label)> Catalog { get; } =
    [
        ("KEY_VOLUP", "Volume Up"),
        ("KEY_VOLDOWN", "Volume Down"),
        ("KEY_MUTE", "Mute"),
        (Power, "Power"),
        ("KEY_HOME", "Home"),
        ("KEY_RETURN", "Back"),
        ("KEY_SOURCE", "Source"),
        ("KEY_MENU", "Menu"),
        ("KEY_UP", "Up"),
        ("KEY_DOWN", "Down"),
        ("KEY_LEFT", "Left"),
        ("KEY_RIGHT", "Right"),
        ("KEY_ENTER", "Enter"),
        ("KEY_PLAY", "Play"),
        ("KEY_PAUSE", "Pause"),
        ("KEY_STOP", "Stop"),
        ("KEY_FF", "Fast Forward"),
        ("KEY_REWIND", "Rewind"),
        ("KEY_CHUP", "Channel Up"),
        ("KEY_CHDOWN", "Channel Down"),
        ("KEY_HDMI1", "HDMI 1"),
        ("KEY_HDMI2", "HDMI 2"),
        ("KEY_HDMI3", "HDMI 3"),
        ("KEY_HDMI4", "HDMI 4"),
    ];
}
