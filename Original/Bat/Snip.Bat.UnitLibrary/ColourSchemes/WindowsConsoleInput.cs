using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Bat.ColourSchemes;

/// <summary>Types characters into the real Windows console.</summary>
[ExcludeFromCodeCoverage(Justification = "Calls the real console functions, which need a console.")]
internal static class WindowsConsoleInput
{
    private const char Interrupt = '\u0003';
    private const uint ControlCEvent = 0;
    private const ushort KeyEvent = 1;
    private const uint GenericReadWrite = 0xC0000000;
    private const uint ShareReadWrite = 0x3;
    private const uint OpenExisting = 3;

    /// <summary>Adds each character to the console's input as its key going down and up; Ctrl+C interrupts, as it does when typed.</summary>
    /// <param name="characters">The characters.</param>
    public static void Type(string characters)
    {
        using SafeFileHandle input = CreateFile("CONIN$", GenericReadWrite, ShareReadWrite, 0, OpenExisting, 0, 0);
        if (!input.IsInvalid)
        {
            InputRecord[] keys = [.. characters.Where(character => character != Interrupt).SelectMany(KeyDownAndUp)];
            _ = WriteConsoleInput(input, keys, (uint)keys.Length, out _);
        }

        if (characters.Contains(Interrupt, StringComparison.Ordinal))
        {
            _ = GenerateConsoleCtrlEvent(ControlCEvent, 0);
        }
    }

    private static InputRecord[] KeyDownAndUp(char character)
    {
        // The key in the low byte, Shift, Ctrl and Alt in the high byte's bits; -1 when no key types the character.
        short key = VkKeyScan(character);
        ushort virtualKey = key == -1 ? (ushort)0 : (ushort)(key & 0xFF);
        InputRecord down = new()
        {
            EventType = KeyEvent,
            KeyDown = 1,
            RepeatCount = 1,
            VirtualKey = virtualKey,
            ScanCode = (ushort)MapVirtualKey(virtualKey, 0),
            Character = character,
            ControlKeys = key == -1 ? 0 : ControlKeyState(key >> 8),
        };
        return [down, down with { KeyDown = 0 }];
    }

    private static uint ControlKeyState(int shiftState) =>
        ((shiftState & 1) != 0 ? 0x10u : 0) | ((shiftState & 2) != 0 ? 0x8u : 0) | ((shiftState & 4) != 0 ? 0x1u : 0);

    [DllImport("kernel32", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32", EntryPoint = "WriteConsoleInputW", ExactSpelling = true)]
    private static extern int WriteConsoleInput(SafeFileHandle handle, [In] InputRecord[] records, uint length, out uint written);

    [DllImport("kernel32", ExactSpelling = true)]
    private static extern int GenerateConsoleCtrlEvent(uint controlEvent, uint processGroup);

    [DllImport("user32", EntryPoint = "VkKeyScanW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern short VkKeyScan(char character);

    [DllImport("user32", EntryPoint = "MapVirtualKeyW", ExactSpelling = true)]
    private static extern uint MapVirtualKey(uint code, uint mapType);

    /// <summary><c>INPUT_RECORD</c> holding a <c>KEY_EVENT_RECORD</c>.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 20)]
    private struct InputRecord
    {
        [FieldOffset(0)]
        public ushort EventType;

        [FieldOffset(4)]
        public int KeyDown;

        [FieldOffset(8)]
        public ushort RepeatCount;

        [FieldOffset(10)]
        public ushort VirtualKey;

        [FieldOffset(12)]
        public ushort ScanCode;

        [FieldOffset(14)]
        public ushort Character;

        [FieldOffset(16)]
        public uint ControlKeys;
    }
}
