// DisplayLocation.cs
// Client-side HUD overlay for 7 Days to Die.
// Saves settings to: config.xml (in the SAME mod folder as this DLL).
//
// Console:
//   dl                    -> prints current settings + usage
//   dl show               -> prints current settings
//   dl set displayxy on|off
//   dl set displayheight on|off
//   dl set movex <int>
//   dl set movey <int>
//   dl set fontcolor #RRGGBB|#RRGGBBAA
//   dl set fontsize <1-40
//
// NOTE: Save/Load are automatic.
// - Loads from config.xml at startup (creates it if missing).
// - Saves immediately after any "dl set" change.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using UnityEngine;

public class DisplayLocationMod : IModApi
{
    public void InitMod(Mod modInstance)
    {
        // No UI on dedicated servers
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            return;

        DLConfig.Initialize(modInstance.Path);

        var go = new GameObject("DisplayLocation_Controller");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<DisplayLocation>();

        DLLog.Info("[DisplayLocation] Loaded. Type 'dl' in console.");
        DLLog.Info("[DisplayLocation] Config: " + DLConfig.ConfigPath);
    }
}

internal static class DLLog
{
    public static void Info(string msg)
    {
        try { SdtdConsole.Instance?.Output(msg); } catch { }
        try { Debug.Log(msg); } catch { }
    }
}

internal sealed class DLSettings
{
    public bool displayXY = true;
    public bool displayHeight = true;

    // Offsets in "1080p pixels" (scaled by screen height)
    public int moveX = 0;
    public int moveY = 34; // default pushed down to avoid overlap

    // "#RRGGBB" or "#RRGGBBAA"
    public string fontColor = "#FFFFFF";
    public int fontSize = 18; // 1-40

    public int revision = 0;

    public void Clamp()
    {
        fontSize = Mathf.Clamp(fontSize, 1, 40);
        if (string.IsNullOrEmpty(fontColor)) fontColor = "#FFFFFF";
    }

    public void Bump() => revision++;
}

internal static class DLConfig
{
    public static DLSettings Current { get; private set; } = new DLSettings();
    public static string ConfigPath { get; private set; } = "";

    private static readonly object _lock = new object();

    public static void Initialize(string modFolder)
    {
        ConfigPath = Path.Combine(modFolder, "config.xml");
        LoadOrCreate();
    }

    public static void Apply(Action<DLSettings> mutator)
    {
        lock (_lock)
        {
            mutator(Current);
            Current.Clamp();
            Current.Bump();
            Save(); // automatic
        }
    }

    private static void LoadOrCreate()
    {
        lock (_lock)
        {
            var s = new DLSettings();

            try
            {
                if (File.Exists(ConfigPath))
                {
                    var doc = new XmlDocument();
                    doc.Load(ConfigPath);

                    var root = doc.SelectSingleNode("/DisplayLocation");
                    if (root != null)
                    {
                        s.displayXY = ReadBool(root, "displayXY", s.displayXY);
                        s.displayHeight = ReadBool(root, "displayHeight", s.displayHeight);
                        s.moveX = ReadInt(root, "moveX", s.moveX);
                        s.moveY = ReadInt(root, "moveY", s.moveY);
                        s.fontColor = ReadString(root, "fontColor", s.fontColor);
                        s.fontSize = ReadInt(root, "fontSize", s.fontSize);

                        // validate color if present
                        if (!DisplayLocation.TryParseHexColor(s.fontColor, out _))
                            s.fontColor = "#FFFFFF";
                    }

                    s.Clamp();
                    s.Bump();
                    Current = s;
                    return;
                }
            }
            catch (Exception e)
            {
                DLLog.Info("[DisplayLocation] config.xml read failed: " + e.Message);
            }

            // Create default config.xml if missing/failed
            s.Clamp();
            s.Bump();
            Current = s;
            Save();
        }
    }

    private static void Save()
    {
        lock (_lock)
        {
            try
            {
                Current.Clamp();

                var settings = new XmlWriterSettings
                {
                    Indent = true,
                    OmitXmlDeclaration = false
                };

                using (var writer = XmlWriter.Create(ConfigPath, settings))
                {
                    writer.WriteStartDocument();
                    writer.WriteStartElement("DisplayLocation");

                    WriteElem(writer, "displayXY", Current.displayXY ? "true" : "false");
                    WriteElem(writer, "displayHeight", Current.displayHeight ? "true" : "false");
                    WriteElem(writer, "moveX", Current.moveX.ToString(CultureInfo.InvariantCulture));
                    WriteElem(writer, "moveY", Current.moveY.ToString(CultureInfo.InvariantCulture));
                    WriteElem(writer, "fontColor", Current.fontColor);
                    WriteElem(writer, "fontSize", Current.fontSize.ToString(CultureInfo.InvariantCulture));

                    writer.WriteEndElement(); // DisplayLocation
                    writer.WriteEndDocument();
                }
            }
            catch (Exception e)
            {
                DLLog.Info("[DisplayLocation] config.xml save failed: " + e.Message);
            }
        }
    }

    private static void WriteElem(XmlWriter w, string name, string value)
    {
        w.WriteStartElement(name);
        w.WriteString(value ?? "");
        w.WriteEndElement();
    }

    private static string ReadString(XmlNode root, string name, string def)
    {
        var n = root.SelectSingleNode(name);
        if (n == null) return def;
        var v = (n.InnerText ?? "").Trim();
        return v.Length == 0 ? def : v;
    }

    private static int ReadInt(XmlNode root, string name, int def)
    {
        var s = ReadString(root, name, null);
        if (s == null) return def;
        return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : def;
    }

    private static bool ReadBool(XmlNode root, string name, bool def)
    {
        var s = ReadString(root, name, null);
        if (s == null) return def;
        s = s.Trim().ToLowerInvariant();

        if (s == "true" || s == "1" || s == "on") return true;
        if (s == "false" || s == "0" || s == "off") return false;
        return def;
    }

    public static bool TryParseOnOff(string s, out bool value)
    {
        s = (s ?? "").Trim().ToLowerInvariant();
        if (s == "on" || s == "true" || s == "1") { value = true; return true; }
        if (s == "off" || s == "false" || s == "0") { value = false; return true; }
        value = false;
        return false;
    }
}

/// <summary>
/// Console command: dl
/// Your build expects lowercase abstract methods: getCommands/getDescription/getHelp
/// </summary>
public class ConsoleCmdDL : ConsoleCmdAbstract
{
    public override string[] getCommands() => new[] { "dl" };

    public override string getDescription() =>
        "DisplayLocation HUD overlay settings. 'dl' shows current settings.";

    public override string getHelp() =>
        "dl\n" +
        "dl show\n" +
        "dl set displayxy on|off\n" +
        "dl set displayheight on|off\n" +
        "dl set movex <int>\n" +
        "dl set movey <int>\n" +
        "dl set fontcolor #RRGGBB|#RRGGBBAA\n" +
        "dl set fontsize <1-40\n" +
        "\nChanges save automatically to config.xml.";

    public override void Execute(List<string> _params, CommandSenderInfo _senderInfo)
    {
        try
        {
            if (_params == null || _params.Count == 0)
            {
                PrintStatus();
                SdtdConsole.Instance.Output(getHelp());
                return;
            }

            var p0 = _params[0].ToLowerInvariant();

            if (p0 == "show")
            {
                PrintStatus();
                return;
            }

            if (p0 == "set")
            {
                if (_params.Count < 3)
                {
                    SdtdConsole.Instance.Output("[DisplayLocation] Usage: dl set <key> <value>");
                    return;
                }

                var key = _params[1].ToLowerInvariant();
                var val = _params[2];

                switch (key)
                {
                    case "displayxy":
                        if (!DLConfig.TryParseOnOff(val, out var dxy))
                        {
                            SdtdConsole.Instance.Output("[DisplayLocation] displayXY must be on/off");
                            return;
                        }
                        DLConfig.Apply(c => c.displayXY = dxy);
                        SdtdConsole.Instance.Output($"[DisplayLocation] displayXY = {(dxy ? "on" : "off")} (saved)");
                        return;

                    case "displayheight":
                        if (!DLConfig.TryParseOnOff(val, out var dh))
                        {
                            SdtdConsole.Instance.Output("[DisplayLocation] displayHeight must be on/off");
                            return;
                        }
                        DLConfig.Apply(c => c.displayHeight = dh);
                        SdtdConsole.Instance.Output($"[DisplayLocation] displayHeight = {(dh ? "on" : "off")} (saved)");
                        return;

                    case "movex":
                        if (!int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out var mx))
                        {
                            SdtdConsole.Instance.Output("[DisplayLocation] moveX must be an integer");
                            return;
                        }
                        DLConfig.Apply(c => c.moveX = mx);
                        SdtdConsole.Instance.Output($"[DisplayLocation] moveX = {mx} (saved)");
                        return;

                    case "movey":
                        if (!int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out var my))
                        {
                            SdtdConsole.Instance.Output("[DisplayLocation] moveY must be an integer");
                            return;
                        }
                        DLConfig.Apply(c => c.moveY = my);
                        SdtdConsole.Instance.Output($"[DisplayLocation] moveY = {my} (saved)");
                        return;

                    case "fontcolor":
                        if (!DisplayLocation.TryParseHexColor(val, out _))
                        {
                            SdtdConsole.Instance.Output("[DisplayLocation] fontColor must be #RRGGBB or #RRGGBBAA");
                            return;
                        }
                        DLConfig.Apply(c => c.fontColor = val);
                        SdtdConsole.Instance.Output($"[DisplayLocation] fontColor = {val} (saved)");
                        return;

                    case "fontsize":
                        if (!int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out var fs))
                        {
                            SdtdConsole.Instance.Output("[DisplayLocation] fontSize must be 1-40");
                            return;
                        }
                        fs = Mathf.Clamp(fs, 1, 40);
                        DLConfig.Apply(c => c.fontSize = fs);
                        SdtdConsole.Instance.Output($"[DisplayLocation] fontSize = {fs} (saved)");
                        return;

                    default:
                        SdtdConsole.Instance.Output("[DisplayLocation] Unknown key: " + key);
                        return;
                }
            }

            SdtdConsole.Instance.Output("[DisplayLocation] Unknown command. Type 'dl' for help.");
        }
        catch (Exception e)
        {
            try { SdtdConsole.Instance.Output("[DisplayLocation] Error: " + e.Message); } catch { }
        }
    }

    private static void PrintStatus()
    {
        var c = DLConfig.Current;
        SdtdConsole.Instance.Output(
            "[DisplayLocation] Current settings:\n" +
            $"  displayXY: {c.displayXY}\n" +
            $"  displayHeight: {c.displayHeight}\n" +
            $"  moveX: {c.moveX}\n" +
            $"  moveY: {c.moveY}\n" +
            $"  fontColor: {c.fontColor}\n" +
            $"  fontSize: {c.fontSize}\n" +
            $"  config: {DLConfig.ConfigPath}"
        );
    }
}

public class DisplayLocation : MonoBehaviour
{
    // Base placement under the compass/HUD (scaled by resolution)
    private const float BaseTopPaddingPx = 62f;

    private GUIStyle _style;
    private GUIStyle _shadowStyle;

    private int _lastW = -1;
    private int _lastH = -1;
    private int _lastRevision = -1;

    private string _text = "";
    private bool _enabledToDraw;

    private void Update()
    {
        try
        {
            var cfg = DLConfig.Current;

            _enabledToDraw = (cfg.displayXY || cfg.displayHeight);
            if (!_enabledToDraw)
            {
                _text = "";
                return;
            }

            var world = GameManager.Instance?.World;
            if (world == null)
            {
                _text = "";
                return;
            }

            EntityPlayerLocal player = world.GetPrimaryPlayer() as EntityPlayerLocal;

            if (player == null && world.Players?.list != null)
            {
                foreach (var p in world.Players.list)
                {
                    if (p is EntityPlayerLocal local)
                    {
                        player = local;
                        break;
                    }
                }
            }

            if (player == null)
            {
                _text = "";
                return;
            }

            if (ShouldHideForUI(player))
            {
                _text = "";
                return;
            }

            _text = FormatCoords(player.position, cfg.displayXY, cfg.displayHeight);
        }
        catch
        {
            _text = "";
        }
    }

    private void EnsureStyles()
    {
        var cfg = DLConfig.Current;

        bool rebuild =
            _style == null || _shadowStyle == null ||
            _lastW != Screen.width || _lastH != Screen.height ||
            _lastRevision != cfg.revision;

        if (!rebuild) return;

        _lastW = Screen.width;
        _lastH = Screen.height;
        _lastRevision = cfg.revision;

        int fontSize = Mathf.Clamp(cfg.fontSize, 1, 40);

        _style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperCenter,
            fontStyle = FontStyle.Bold,
            richText = false,
            fontSize = fontSize
        };

        if (!TryParseHexColor(cfg.fontColor, out var col))
            col = Color.white;

        _style.normal.textColor = col;

        _shadowStyle = new GUIStyle(_style);
        _shadowStyle.normal.textColor = Color.black;
    }

    private void OnGUI()
    {
        if (!_enabledToDraw || string.IsNullOrEmpty(_text))
            return;

        EnsureStyles();

        var cfg = DLConfig.Current;

        float scale = Screen.height / 1080f;

        float xOffset = cfg.moveX * scale;
        float y = (BaseTopPaddingPx * scale) + (cfg.moveY * scale);
        float height = (_style.fontSize + 10) * scale;

        var rect = new Rect(xOffset, y, Screen.width, height);

        const float outline = 1.5f;
        GUI.Label(new Rect(rect.x + outline, rect.y, rect.width, rect.height), _text, _shadowStyle);
        GUI.Label(new Rect(rect.x - outline, rect.y, rect.width, rect.height), _text, _shadowStyle);
        GUI.Label(new Rect(rect.x, rect.y + outline, rect.width, rect.height), _text, _shadowStyle);
        GUI.Label(new Rect(rect.x, rect.y - outline, rect.width, rect.height), _text, _shadowStyle);

        GUI.Label(rect, _text, _style);
    }

    private static string FormatCoords(Vector3 pos, bool showXY, bool showH)
    {
        int x = Mathf.RoundToInt(pos.x); // E/W
        int z = Mathf.RoundToInt(pos.z); // N/S
        int h = Mathf.RoundToInt(pos.y);

        string ns = (z >= 0) ? "N" : "S";
        string ew = (x >= 0) ? "E" : "W";

        int nsVal = Mathf.Abs(z);
        int ewVal = Mathf.Abs(x);

        if (showXY && showH) return $"{ns}: {nsVal}  {ew}: {ewVal}  H: {h}";
        if (showXY) return $"{ns}: {nsVal}  {ew}: {ewVal}";
        if (showH) return $"H: {h}";
        return "";
    }

    private static bool ShouldHideForUI(EntityPlayerLocal player)
    {
        try
        {
            var ui = LocalPlayerUI.GetUIForPlayer(player);
            var wm = ui?.windowManager;
            if (wm != null && (wm.IsModalWindowOpen() || wm.IsCursorWindowOpen()))
                return true;

            if (LocalPlayerUI.AnyModalWindowOpen())
                return true;

            var gm = GameManager.Instance;
            if (gm?.m_GUIConsole != null && gm.m_GUIConsole.isShowing)
                return true;
        }
        catch
        {
            return true;
        }

        return false;
    }

    public static bool TryParseHexColor(string input, out Color color)
    {
        color = Color.white;
        if (string.IsNullOrEmpty(input)) return false;

        string s = input.Trim();
        if (s.StartsWith("#")) s = s.Substring(1);

        if (s.Length != 6 && s.Length != 8) return false;

        if (!uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hex))
            return false;

        if (s.Length == 6)
        {
            float r = ((hex >> 16) & 0xFF) / 255f;
            float g = ((hex >> 8) & 0xFF) / 255f;
            float b = (hex & 0xFF) / 255f;
            color = new Color(r, g, b, 1f);
            return true;
        }
        else
        {
            float r = ((hex >> 24) & 0xFF) / 255f;
            float g = ((hex >> 16) & 0xFF) / 255f;
            float b = ((hex >> 8) & 0xFF) / 255f;
            float a = (hex & 0xFF) / 255f;
            color = new Color(r, g, b, a);
            return true;
        }
    }
}
