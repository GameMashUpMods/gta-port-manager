// A stand-in for Script Hook V, for tests without the game: plugins run on fibers, one frame at a time, and what they draw is kept as a list.
#include <windows.h>
#include <algorithm>
#include <map>
#include <string>
#include <vector>
#define EXPORT __declspec(dllexport)
enum eGameVersion : int { V = 102 };
typedef void (*KeyboardHandler)(DWORD, WORD, BYTE, BOOL, BOOL, BOOL, BOOL); typedef void (*PresentCallback)(void*);
struct Draw { float x, y, w, h, size; int r, g, b, a, side; char text[200]; };
struct Script { HMODULE h; void (*run)(); void* fiber; };
static std::vector<Script> scripts; static std::vector<KeyboardHandler> hands; static std::vector<Draw> draws; static void* host; static UINT64 hash, arg[32], ret[4]; static int n; static Draw pen; static std::string words;
static std::map<UINT64, UINT64> says; static std::map<int, int> pad;
static float F(int i) { return *reinterpret_cast<float*>(&arg[i]); } static int I(int i) { return int(arg[i]); }
EXPORT void scriptRegister(HMODULE h, void (*f)()) { scripts.push_back({h, f, nullptr}); } EXPORT void scriptRegisterAdditionalThread(HMODULE, void (*)()) {} EXPORT void scriptUnregister(HMODULE) {} EXPORT void scriptUnregister(void (*)()) {}
EXPORT void scriptWait(DWORD) { SwitchToFiber(host); }
EXPORT void keyboardHandlerRegister(KeyboardHandler f) { hands.push_back(f); } EXPORT void keyboardHandlerUnregister(KeyboardHandler) {} EXPORT void presentCallbackRegister(PresentCallback) {} EXPORT void presentCallbackUnregister(PresentCallback) {}
EXPORT int createTexture(const char*) { return 0; } EXPORT void drawTexture(int, int, int, int, float, float, float, float, float, float, float, float, float, float, float, float) {}
EXPORT eGameVersion getGameVersion() { return V; } EXPORT UINT64* getGlobalPtr(int) { return ret; } EXPORT BYTE* getScriptHandleBaseAddress(int) { return nullptr; }
EXPORT int worldGetAllVehicles(int*, int) { return 0; } EXPORT int worldGetAllPeds(int*, int) { return 0; } EXPORT int worldGetAllObjects(int*, int) { return 0; } EXPORT int worldGetAllPickups(int*, int) { return 0; }
EXPORT void nativeInit(UINT64 h) { hash = h; n = 0; } EXPORT void nativePush64(UINT64 v) { if (n < 32) arg[n++] = v; }
EXPORT UINT64* nativeCall() {
    memset(ret, 0, sizeof ret); auto f = [](float v) { *reinterpret_cast<float*>(ret) = v; };
    switch (hash) {
    case 0x3A618A217E5154F0: { Draw d{F(0) - F(2) / 2, F(1) - F(3) / 2, F(2), F(3), 0, I(4), I(5), I(6), I(7), 0, ""}; draws.push_back(d); break; }
    case 0x07C837F9A01C34C9: pen.size = F(1); break; case 0xBE6B23FFA53FB442: pen.r = I(0), pen.g = I(1), pen.b = I(2), pen.a = I(3); break; case 0x4E096588B13FFECA: pen.side = I(0); break;
    case 0x63145D9C883A1A70: pen.w = F(1); break; case 0x6C188BE134E074AA: words = reinterpret_cast<const char*>(arg[0]); break;
    case 0xCD015E5BB0D96A57: { Draw d = pen; d.x = pen.side == 2 ? pen.w : F(0); d.y = F(1); strncpy_s(d.text, words.c_str(), _TRUNCATE); draws.push_back(d); break; }
    case 0x15C40837039FFAF7: f(.016f); break; case 0xE2587F8CBBD87B1D: ret[0] = pad[I(1)] > 0; break; case 0x91AEF906BCA88877: ret[0] = pad[I(1)] == 1; break;
    case 0x9CD27B0045628463: ret[0] = GetTickCount(); break;  // the game's clock
    default: { auto i = says.find(hash); if (i != says.end()) ret[0] = i->second; }
    }
    return ret;
}
extern "C" {
EXPORT void Says(UINT64 h, UINT64 v) { says[h] = v; }
EXPORT void Pad(int control, int down) { pad[control] = down; }  // 1: this moment, 2: held
EXPORT void KeyDown(DWORD vk) { for (auto f : hands) f(vk, 1, 0, 0, 0, 0, 0); for (auto f : hands) f(vk, 1, 0, 0, 0, 1, 1); }
EXPORT void Frame() {
    if (!host) host = ConvertThreadToFiber(nullptr); draws.clear();
    for (size_t i = 0; i < scripts.size(); i++) { Script& s = scripts[i]; if (!s.fiber) s.fiber = CreateFiber(1 << 20, [](void* p) { reinterpret_cast<void (*)()>(p)(); for (;;) SwitchToFiber(host); }, reinterpret_cast<void*>(s.run)); SwitchToFiber(s.fiber); }
    for (auto& p : pad) if (p.second == 1) p.second = 2;
}
EXPORT int Draws(Draw* to, int most) { int c = std::min(most, int(draws.size())); if (c) memcpy(to, draws.data(), c * sizeof *to); return c; }
}
