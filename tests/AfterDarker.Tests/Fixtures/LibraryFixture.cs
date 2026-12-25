using System.Security.Cryptography;
using System.Text;
using AfterDarker.Runtime;
using static AfterDarker.Tests.Fixtures.NeFixture;

namespace AfterDarker.Tests.Fixtures;

/// <summary>Source-built Win16 pair with real far calls, separate data and an intentionally overlapping local handle.</summary>
internal static class LibraryFixture
{
    public static string Hash(byte[] file) => Convert.ToHexString(SHA256.HashData(file));
    public static GuestLibrary Library(string name = "HELPER", string? dependency = null, bool failStartup = false)
    {
        byte[] bytes = Build(name, dependency, failStartup);
        return new(name, Hash(bytes), bytes);
    }

    public static byte[] Build(string name = "SAVER", string? dependency = "HELPER", bool failStartup = false,
        bool releaseScreenDc = true)
    {
        bool root = name == "SAVER";
        bool mathClient = root && dependency == "WIN87EM";
        bool screenClient = !root && dependency == "USER";
        var file = NeFixture.Create();
        Array.Resize(ref file, 0x800);
        const int code = 0x600, fixups = code + 0x100;
        Word(file, 0xC0, code / 16);
        Word(file, 0xC2, 0x100);
        Word(file, 0xC6, 0x100);
        Word(file, 0x94, 0); // Startup at S1:0000
        Word(file, 0xA0, 0); // No aliases in the nonresident name table
        Array.Clear(file, 0x120, 0x80);
        int at = 0x120;
        Name(name); Emit(0, 0);
        Name(root ? "MODULE" : "BUMP"); Emit(1, 0);
        Name("WEP"); Emit(2, 0);

        Word(file, 0x9E, (ushort)(dependency is null ? 1 : 2));
        at = 0x154;
        Name("KERNEL");
        Word(file, 0xAA, 0xD4);
        Word(file, 0x152, 7);
        if (dependency != null) Name(dependency);
        ushort bump = (ushort)(at - 0x154);
        Name("BUMP");
        at = 0x180;
        Emit(2, 1, 3, 0x40, 0, 3, 0xA0, 0, 0); // Fixed exports #1, #2 with shared-data prologues
        Word(file, 0x86, 9);

        ushort count = 0;
        at = code;
        Emit(0x89, 0x3E, 0, 0); // Save DI (instance) at DS:0.
        Emit(0x1E, 0x6A, 0, 0x51); Call(1, 4); // LocalInit(DS, 0, CX)
        Emit(0x6A, 0, 0x6A, 16); Call(1, 5);   // LocalAlloc(FIXED, 16)
        Emit(0xA3, 2, 0);                      // Save private local handle.
        if (screenClient)
        {
            Emit(0x6A, 0); Call(2, 66); // GetDC(NULL)
            Emit(0xA3, 12, 0);          // Hold the HDC across lifecycle calls.
        }
        if (mathClient)
        {
            // A healthy consumer for testing WIN87EM teardown independently
            // of any screen saver. Register CS:00E0 as the exception callback.
            Emit(0x31, 0xDB); Call(2, 1); // BX=0
            Emit(0xBB, 3, 0, 0x0E, 0x5A, 0xB8, 0xE0, 0); Call(2, 1); // BX=3, DX:AX
            file[code + 0xE0] = 0xCC; // No callback expected.
        }
        if (!root) Emit(0xB4, 0x2C, 0xCD, 0x21); // Only helpers query DOS time.
        Emit(0xB8, failStartup ? (byte)0 : (byte)1, 0, 0xCB);

        at = code + 0x40;
        Prologue();
        if (dependency != null && !mathClient && !screenClient)
        {
            // Pass a pointer to our own data twice. Both calls use caller cleanup.
            Emit(0x1E, 0x68, 8, 0); Call(2, 1); Emit(0x83, 0xC4, 4);
            Emit(0x1E, 0x68, 8, 0); Call(2, bump, named: true); Emit(0x83, 0xC4, 4);
        }
        if (root)
        {
            Emit(0xC7, 6, 4, 0, 1, 0); // Compatibility flag.
            Emit(0x31, 0xC0, 0x1F, 0xCA, 6, 0); // AX=0, restore DS, RETF 6.
        }
        else
        {
            Emit(0x55, 0x89, 0xE5); // PUSH BP, MOV BP,SP. Saved DS precedes the far return.
            Emit(0xC4, 0x5E, 8);    // LES BX,[BP+8]
            Emit(0x8C, 0xDA, 0x26, 0x89, 0x17); // Write our DS through caller's pointer.
            Emit(0xFF, 6, 6, 0, 0xA1, 6, 0, 0x26, 0x89, 0x47, 2); // ++counter, write through ES.
            Emit(0x5D, 0x1F, 0xCB); // Restore BP and caller DS. Plain RETF.
        }
        at = code + 0xA0;
        Prologue();
        if (mathClient) { Emit(0xBB, 2, 0); Call(2, 1); } // BX=2, release before library WEP
        if (screenClient && releaseScreenDc)
        {
            Emit(0x6A, 0, 0xFF, 0x36, 12, 0); Call(2, 68); // ReleaseDC(NULL, [12])
        }
        Emit(0xFF, 0x36, 2, 0); Call(1, 7); // LocalFree([2]) using this image's DS
        Emit(0xB8, 1, 0, 0x1F, 0xCA, 2, 0);
        Word(file, fixups, count);
        return file;

        void Name(string text)
        {
            Emit((byte)text.Length);
            Emit(Encoding.ASCII.GetBytes(text));
        }
        void Prologue() => Emit(0x1E, 0x58, 0x90, 0x1E, 0x8E, 0xD8);
        void Emit(params byte[] bytes)
        {
            bytes.CopyTo(file, at);
            at += bytes.Length;
        }
        void Call(ushort module, ushort target, bool named = false)
        {
            Emit(0x9A);
            int record = fixups + 2 + count++ * 8;
            file[record] = 3;
            file[record + 1] = named ? (byte)2 : (byte)1;
            Word(file, record + 2, (ushort)(at - code));
            Word(file, record + 4, module);
            Word(file, record + 6, target);
            Emit(0xFF, 0xFF, 0, 0);
        }
    }
}
