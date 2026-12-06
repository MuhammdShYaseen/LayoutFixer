using System.Diagnostics;
using System.Runtime.InteropServices;
using static LayoutFixer.Native;

namespace LayoutFixer;

/// <summary>
/// Watches the keyboard. When a word ends (Space/Enter) and it was typed in the wrong layout,
/// erases it, types it in the right language and switches the layout.
/// Pause/Break flips the current word (or the last one) by hand — and undoes a wrong auto-fix.
/// </summary>
internal sealed class Watcher : IDisposable
{
    const int HotKey = 0x13;                         // VK_PAUSE — change to any virtual-key code you like
    const int VK_BACK = 0x08, VK_RETURN = 0x0D, VK_SPACE = 0x20, VK_SHIFT = 0x10, VK_CAPITAL = 0x14;
    static readonly IntPtr Tag = new(0x4C46584B);    // marks the input we inject ourselves

    static readonly string[] DefaultExcluded =
        ["devenv", "rider64", "code", "windowsterminal", "cmd", "powershell", "pwsh", "ssms"];

    sealed class LastWord
    {
        public List<Key> Keys = new();
        public Lang Typed, Shown;
        public bool AutoFixed;
    }

    readonly HookProc _keyProc, _mouseProc;          // kept in fields so the GC doesn't collect them
    readonly IntPtr _keyHook, _mouseHook;
    readonly SynchronizationContext _ui;
    readonly HashSet<string> _excludedApps, _ignored;
    readonly string _ignoredPath;
    readonly List<Key> _word = new();
    LastWord? _last;
    IntPtr _window;
    bool _windowExcluded;

    public bool AutoFix { get; set; } = true;

    public Watcher(string dir)
    {
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        _excludedApps = LoadSet(Path.Combine(dir, "exclude.txt"), DefaultExcluded);
        _ignoredPath = Path.Combine(dir, "ignore.txt");
        _ignored = LoadSet(_ignoredPath, []);

        _keyProc = OnKey;
        _mouseProc = OnMouse;
        var module = GetModuleHandle(null);
        _keyHook = SetWindowsHookEx(WH_KEYBOARD_LL, _keyProc, module, 0);
        _mouseHook = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, module, 0);
    }

    public void Dispose()
    {
        UnhookWindowsHookEx(_keyHook);
        UnhookWindowsHookEx(_mouseHook);
    }

    // ───────────── hooks ─────────────

    IntPtr OnKey(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (int)wParam is WM_KEYDOWN or WM_SYSKEYDOWN)
        {
            var k = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            if (HandleKey(k)) return 1;              // swallow the key
        }
        return CallNextHookEx(_keyHook, nCode, wParam, lParam);
    }

    IntPtr OnMouse(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (int)wParam is WM_LBUTTONDOWN or WM_RBUTTONDOWN or WM_MBUTTONDOWN)
            Reset();                                 // caret may have moved
        return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    /// <returns>true to swallow the key.</returns>
    bool HandleKey(KBDLLHOOKSTRUCT k)
    {
        if ((k.flags & LLKHF_INJECTED) != 0)
        {
            if (k.dwExtraInfo != Tag) Reset();      // another program typed something
            return false;
        }

        var window = GetForegroundWindow();
        if (window != _window)
        {
            _window = window;
            _windowExcluded = IsExcluded(window);
            Reset();
        }
        if (_windowExcluded) return false;

        int vk = (int)k.vkCode;
        if (vk is VK_SHIFT or 0xA0 or 0xA1 or VK_CAPITAL) return false;

        if (vk == HotKey) { ManualFlip(); return true; }

        bool modifier = vk is 0x11 or 0x12 or 0x5B or 0x5C or (>= 0xA2 and <= 0xA5);
        if (modifier || Down(0x11) || Down(0x12) || Down(0x5B) || Down(0x5C))
        {
            Reset();                                 // Ctrl/Alt/Win shortcut (incl. Alt+Shift)
            return false;
        }

        if (vk == VK_BACK)
        {
            if (_word.Count > 0) _word.RemoveAt(_word.Count - 1);
            else _last = null;
            return false;
        }

        if (vk is VK_SPACE or VK_RETURN) return EndWord(vk);

        if (KeyMap.IsMapped(vk) && _word.Count < 40)
        {
            _word.Add(new Key(vk, Down(VK_SHIFT), (GetKeyState(VK_CAPITAL) & 1) != 0));
            return false;
        }

        Reset();                                     // digits, arrows, Tab, Esc, Delete, F-keys...
        return false;
    }

    // ───────────── logic ─────────────

    bool EndWord(int vk)
    {
        if (_word.Count == 0) { _last = null; return false; }

        var keys = _word.ToList();
        _word.Clear();
        _last = null;

        if (CurrentLang() is not { } lang) return false;
        var other = Other(lang);
        var typed = KeyMap.Render(keys, lang);
        var fixedText = KeyMap.Render(keys, other);

        bool flip = AutoFix
                    && !_ignored.Contains(Words.Core(typed).ToLowerInvariant())
                    && Words.ShouldFlip(typed, lang, fixedText, other);

        if (vk == VK_SPACE)
            _last = new LastWord { Keys = keys, Typed = lang, Shown = flip ? other : lang, AutoFixed = flip };

        if (!flip) return false;

        _ui.Post(_ =>
        {
            Replace(typed.Length, fixedText, vk);    // the swallowed Space/Enter is sent after the word
            SwitchTo(other);
        }, null);
        return true;
    }

    void ManualFlip()
    {
        if (_word.Count > 0)                         // word still being typed
        {
            if (CurrentLang() is not { } lang) return;
            var other = Other(lang);
            var typed = KeyMap.Render(_word, lang);
            var fixedText = KeyMap.Render(_word, other);
            _ui.Post(_ => { Replace(typed.Length, fixedText); SwitchTo(other); }, null);
        }
        else if (_last is { } last)                  // last word + its space
        {
            var shown = KeyMap.Render(last.Keys, last.Shown);
            var target = Other(last.Shown);
            var text = KeyMap.Render(last.Keys, target) + " ";
            if (last.AutoFixed) Learn(KeyMap.Render(last.Keys, last.Typed));   // undo of a wrong auto-fix
            last.Shown = target;
            last.AutoFixed = false;
            _ui.Post(_ => { Replace(shown.Length + 1, text); SwitchTo(target); }, null);
        }
    }

    /// <summary>Never auto-flip this word again.</summary>
    void Learn(string typed)
    {
        var w = Words.Core(typed).ToLowerInvariant();
        if (w.Length > 0 && _ignored.Add(w))
            File.AppendAllText(_ignoredPath, w + Environment.NewLine);
    }

    void Reset()
    {
        _word.Clear();
        _last = null;
    }

    // ───────────── helpers ─────────────

    static Lang Other(Lang lang) => lang == Lang.English ? Lang.Arabic : Lang.English;

    static bool Down(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    /// <summary>
    /// The window that actually receives the typing. In WebView2/Electron/UWP apps (e.g. WhatsApp)
    /// it lives on another thread than the top-level window, and only that thread's layout changes.
    /// </summary>
    static IntPtr FocusWindow()
    {
        var info = new GUITHREADINFO { cbSize = Marshal.SizeOf<GUITHREADINFO>() };
        if (GetGUIThreadInfo(0, ref info) && info.hwndFocus != IntPtr.Zero) return info.hwndFocus;
        return GetForegroundWindow();
    }

    static Lang? CurrentLang()
    {
        var hkl = GetKeyboardLayout(GetWindowThreadProcessId(FocusWindow(), out _));
        return (hkl.ToInt64() & 0x3FF) switch
        {
            0x09 => Lang.English,
            0x01 => Lang.Arabic,
            _ => null
        };
    }

    static void SwitchTo(Lang lang)
    {
        int primary = lang == Lang.English ? 0x09 : 0x01;
        var layouts = new IntPtr[GetKeyboardLayoutList(0, null)];
        GetKeyboardLayoutList(layouts.Length, layouts);
        var hkl = layouts.FirstOrDefault(h => (h.ToInt64() & 0x3FF) == primary);
        if (hkl != IntPtr.Zero)
            PostMessage(FocusWindow(), WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, hkl);
    }

    /// <summary>Sends <paramref name="erase"/> backspaces, then the text, then an optional key.</summary>
    static void Replace(int erase, string text, int trailingVk = 0)
    {
        var inputs = new List<INPUT>();
        for (int i = 0; i < erase; i++) AddKey(inputs, VK_BACK);
        foreach (char ch in text)
        {
            inputs.Add(Make(0, ch, KEYEVENTF_UNICODE));
            inputs.Add(Make(0, ch, KEYEVENTF_UNICODE | KEYEVENTF_KEYUP));
        }
        if (trailingVk != 0) AddKey(inputs, trailingVk);
        SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<INPUT>());
    }

    static void AddKey(List<INPUT> inputs, int vk)
    {
        inputs.Add(Make((ushort)vk, 0, 0));
        inputs.Add(Make((ushort)vk, 0, KEYEVENTF_KEYUP));
    }

    static INPUT Make(ushort vk, ushort scan, uint flags) => new()
    {
        type = INPUT_KEYBOARD,
        u = new InputUnion { ki = new KEYBDINPUT { wVk = vk, wScan = scan, dwFlags = flags, dwExtraInfo = Tag } }
    };

    bool IsExcluded(IntPtr window)
    {
        try
        {
            GetWindowThreadProcessId(window, out uint pid);
            return _excludedApps.Contains(Process.GetProcessById((int)pid).ProcessName);
        }
        catch
        {
            return false;
        }
    }

    static HashSet<string> LoadSet(string path, string[] defaults)
    {
        if (!File.Exists(path)) File.WriteAllLines(path, defaults);
        return File.ReadAllLines(path)
                   .Select(l => l.Trim())
                   .Where(l => l.Length > 0)
                   .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}