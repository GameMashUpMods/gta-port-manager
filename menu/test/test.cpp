// The shared menu and the link, tried with the stand-in for Script Hook V and made-up ports.   test.exe          all checks
//                                                                                              test.exe <plugin.asi>   F10 without the shared menu     test.exe <picture.png> <plugin.asi>...   real plugins: a picture of the main page and of each one's own page
#include <windows.h>
#include <objidl.h>
#include <algorithm>
namespace Gdiplus { using std::max; using std::min; }
#include <gdiplus.h>
#include <cstdio>
#include <functional>
#include <string>
#include <vector>
#pragma comment(lib, "gdiplus.lib")
#pragma comment(lib, "ole32.lib")
struct Draw { float x, y, w, h, size; int r, g, b, a, side; char text[200]; };
struct Link { const char *id, *name; unsigned char colour[4]; long on, ask, view, quiet; const char* note; long size; };
static HMODULE hook; template <class T> static T Of(HMODULE h, const char* n) { auto f = reinterpret_cast<T>(GetProcAddress(h, n)); if (!f) { printf("missing %s\n", n); exit(1); } return f; }
static void (*Says)(UINT64, UINT64); static void (*Pad)(int, int); static void (*Key)(DWORD); static void (*Frame)(); static int (*Draws)(Draw*, int); static int checks;
static std::vector<Draw> Seen() { std::vector<Draw> d(2000); d.resize(Draws(d.data(), 2000)); return d; }
static bool Reads(const char* t) { for (auto& d : Seen()) if (d.text[0] && strstr(d.text, t)) return true; return false; }
static void Run(int ms, const std::function<void()>& each = [] {}) { for (const ULONGLONG t = GetTickCount64(); GetTickCount64() - t < ULONGLONG(ms);) { Frame(); each(); Sleep(1); } }
static bool Until(int ms, const std::function<bool()>& ok, const std::function<void()>& each = [] {}) { for (const ULONGLONG t = GetTickCount64(); GetTickCount64() - t < ULONGLONG(ms);) { Frame(); each(); if (ok()) return true; Sleep(1); } return false; }
static void True(bool ok, const char* what) { checks++; if (!ok) { printf("FAILED: %s\n", what); for (auto& d : Seen()) if (d.text[0]) printf("   on the screen: %s\n", d.text); exit(1); } }
static HMODULE Load(const std::string& f) { HMODULE h = LoadLibraryA(f.c_str()); if (!h) { printf("cannot load %s (%lu)\n", f.c_str(), GetLastError()); exit(1); } return h; }
static void Picture(const wchar_t* file) {
    using namespace Gdiplus; const int W = 1920, H = 1080; Bitmap b(W, H); Graphics g(&b); g.SetTextRenderingHint(TextRenderingHintAntiAlias); g.Clear(Color(255, 74, 92, 110)); FontFamily family(L"Bahnschrift Condensed"); 
    for (auto& d : Seen()) {
        if (!d.text[0]) { SolidBrush s(Color(BYTE(d.a), BYTE(d.r), BYTE(d.g), BYTE(d.b))); g.FillRectangle(&s, d.x * W, d.y * H, d.w * W, d.h * H); continue; }
        wchar_t t[200]; MultiByteToWideChar(CP_UTF8, 0, d.text, -1, t, 200); Font f(&family, d.size * 52, FontStyleRegular, UnitPixel); SolidBrush s(Color(BYTE(d.a), BYTE(d.r), BYTE(d.g), BYTE(d.b))); StringFormat m; m.SetAlignment(d.side == 2 ? StringAlignmentFar : d.side == 0 ? StringAlignmentCenter : StringAlignmentNear); g.DrawString(t, -1, &f, PointF(d.x * W, d.y * H), &m, &s);
    }
    CLSID png; CLSIDFromString(L"{557CF406-1A04-11D3-9A73-0000F81EF32E}", &png); Bitmap* cut = b.Clone(Rect(W * 72 / 100, 0, W * 28 / 100, H * 9 / 10), PixelFormat32bppARGB); cut->Save(file, &png); delete cut;
}
int wmain(int argc, wchar_t** argv) {
    setvbuf(stdout, nullptr, _IONBF, 0); hook = Load("ScriptHookV.dll"); Says = Of<void (*)(UINT64, UINT64)>(hook, "Says"); Pad = Of<void (*)(int, int)>(hook, "Pad"); Key = Of<void (*)(DWORD)>(hook, "KeyDown"); Frame = Of<void (*)()>(hook, "Frame"); Draws = Of<int (*)(Draw*, int)>(hook, "Draws");
    Says(0xA571D46727E2B718, 1); Says(0x49C32D60007AFA47, 1); Says(0x5E9564D8246B909A, 1); Says(0xF1307EF624A80D87, 0x3FE38E39);  // keyboard, in control, playing, a 16:9 screen
    ULONG_PTR token; Gdiplus::GdiplusStartupInput in; Gdiplus::GdiplusStartup(&token, &in, nullptr);
    if (argc == 2) {  // one real plugin without the shared menu, as when it was installed by an old Port Manager: F10 is still its key
        LoadLibraryW(argv[1]); Run(9000); const bool shut = Seen().empty(); Key(VK_F10); Run(600); True(Seen().empty() != shut, "F10 works alone"); Key(VK_F10); Run(600); True(Seen().empty() == shut, "and again"); printf("alone: ok, F10 opens %ls\n", argv[1]); return 0;
    }
    if (argc > 1) {
        Load("PortMenu.asi"); std::vector<Link*> all; for (int i = 2; i < argc; i++) { HMODULE h = LoadLibraryW(argv[i]); if (!h) { printf("cannot load %ls (%lu)\n", argv[i], GetLastError()); return 1; } all.push_back(Of<Link* (*)()>(h, "PortMenuLink")()); }
        True(Until(20000, [] { return Reads("PORT MODS"); }), "the shared menu shows itself"); for (auto* l : all) True(Reads(l->name), l->name); Run(500); Picture((std::wstring(argv[1]) + L"_main.png").c_str());
        for (size_t i = 0; i < all.size(); i++) {
            int row = 0; for (auto* l : all) row += _stricmp(l->name, all[i]->name) < 0; for (int j = 0; j < row; j++) Key(VK_DOWN), Run(30); Key(VK_RETURN); True(Until(3000, [&] { return !Reads("PORT MODS"); }), "its own page opens"); Run(600);
            True(!all[i]->ask && !all[i]->on, "opening the page switched nothing"); Picture((std::wstring(argv[1]) + L"_" + std::to_wstring(i + 1) + L".png").c_str()); True(!Seen().empty(), "its own page draws");
            Key(VK_BACK); True(Until(3000, [] { return Reads("PORT MODS"); }), "Back leads to the main page"); Run(300); for (int j = 0; j < row; j++) Key(VK_UP), Run(30);
            Key(VK_RETURN); Run(600); Key(VK_F10); True(Until(3000, [] { return Seen().empty(); }), "F10 shuts its page"); Run(300); True(Seen().empty(), "and it stays shut"); Key(VK_F10); True(Until(3000, [] { return Reads("PORT MODS"); }), "F10 opens the main page"); Run(300);
        }
        printf("%d checks passed with the real plugins\n", checks); return 0;
    }
    static long count; char v[32]; sprintf_s(v, "%llx", reinterpret_cast<unsigned long long>(&count)); SetEnvironmentVariableA("PORT_COUNT", v); const bool alone = GetEnvironmentVariableA("ALONE", nullptr, 0) != 0;
    if (!alone) Load("PortMenu.asi"); HMODULE a = Load("port_a.asi"), b = Load("port_b.asi"), c = Load("port_c.asi"); auto A = Of<int (*)(int, int)>(a, "Test"), B = Of<int (*)(int, int)>(b, "Test"), C = Of<int (*)(int, int)>(c, "Test"); Link *la = Of<Link* (*)()>(a, "PortMenuLink")(), *lb = Of<Link* (*)()>(b, "PortMenuLink")();
    auto never = [] { True(count <= 1, "never two at once"); };
    if (GetEnvironmentVariableA("STUCK", nullptr, 0)) {
        A(1, 1000); Run(100); la->ask = 1; True(Until(3000, [&] { return A(0, 0); }), "one is on"); lb->ask = 1; Run(31500, never); True(A(0, 0) && !B(0, 0) && lb->ask == 0 && lb->note && *lb->note, "one who never leaves stays, and the menu says so"); puts("stuck: ok"); return 0;
    }
    if (alone) {  // without the shared menu each still has its own F10, and there is still never more than one
        Key(VK_F10); Run(100); True(A(2, 0) && B(2, 0), "each opens its own menu"); Key(VK_RETURN); Run(3000, never); True(A(0, 0) + B(0, 0) + C(0, 0) == 1, "one of the three is on, though all were asked at once"); puts("alone: ok"); return 0;
    }
    True(Until(6000, [] { return Reads("PORT MODS"); }) && Reads("Alpha") && Reads("Beta") && Reads("Gamma"), "the menu shows itself once, with every port"); Run(300); True(la->quiet && lb->quiet, "the characters stand by"); Key(VK_BACK); Run(400); True(Seen().empty() && !la->quiet, "Back shuts it");
    Run(200); True(Seen().empty(), "it does not come back by itself"); Key(VK_F10); Run(400); Key(VK_RETURN); Run(400); True(A(2, 0) && !A(0, 0) && Seen().empty(), "Enter opens the port's own page, and nothing is switched by the same press");
    Key(VK_BACK); Run(400); True(!A(2, 0) && Reads("PORT MODS"), "Back goes to the main page and no further"); Key(VK_RETURN); Run(400); Key(VK_RETURN); True(Until(3000, [&] { return A(0, 0); }, never), "it comes on"); Run(300, never); True(Seen().empty() && !A(2, 0), "and the menus are shut");
    Key(VK_F10); Run(400); True(Reads("On"), "the main page says who is on"); Key(VK_DOWN); Run(50); Key(VK_RETURN); Run(400); True(B(2, 0), "the second one's page"); Key(VK_RETURN); ULONGLONG gone = 0; True(Until(5000, [&] { if (!gone && !count) gone = GetTickCount64(); return B(0, 0); }, never) && !A(0, 0), "the first goes, then the second comes");
    True(gone && GetTickCount64() - gone >= 500, "GTA's own player stands in between");
    B(1, 2); Key(VK_F10); Run(400); Key(VK_RETURN); Run(400); Key(VK_RETURN); True(Until(8000, [&] { return A(0, 0); }, never) && !B(0, 0), "one who cannot leave at once is asked again");
    Key(VK_F10); Run(400); Key(VK_RETURN); Run(400); Key(VK_RETURN); True(Until(3000, [&] { return !A(0, 0); }) && count == 0, "off again"); Key(VK_F10); Run(500); if (!Seen().empty()) { Key(VK_F10); Run(400); } True(Seen().empty() && !A(2, 0), "F10 shuts whatever is open");
    Says(0xA571D46727E2B718, 0); Pad(205, 2); Pad(206, 2); True(Until(3000, [] { return Reads("PORT MODS"); }), "LB and RB held open it"); Pad(205, 0); Pad(206, 0); Run(300); Pad(187, 1); Run(50); Pad(187, 0); Pad(187, 1); Run(50); Pad(187, 0); Pad(201, 1); Run(400); Pad(201, 0); True(C(2, 0), "d-pad and A"); 
    Says(0xA571D46727E2B718, 1); Key(VK_BACK); Run(400); Says(0x9DE624D2FC4B603F, 1); Run(300); True(Seen().empty(), "nothing in GTA Online"); Key(VK_F10); Run(300); True(Seen().empty(), "not by F10 either"); printf("%d checks passed\n", checks); return 0;
}
