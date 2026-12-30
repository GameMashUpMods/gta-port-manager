// A made-up port for the test: a character with a switch, who takes a while to come and to go, as the real ones do.
#include <windows.h>
#include "../port_menu.h"
#include "main.h"
static volatile LONG keys[256]; static bool on, open; static int refuse; static long* count;
static void OnKey(DWORD k, WORD, BYTE, BOOL, BOOL, BOOL b, BOOL up) { if (!up && !b && k < 256) keys[k] = 1; }
static void Show(bool o) { open = o; }
static void Main() {
    port::mine = {PORT_ID, PORT_NAME, PORT_COLOUR}; char v[16]; GetEnvironmentVariableA("PORT_COUNT", v, 16); count = reinterpret_cast<long*>(_strtoui64(v, nullptr, 16));  // count: of characters who are on
    for (;; scriptWait(0)) {
        switch (port::Tick(on)) {
        case port::On: (*count)++; for (int i = 0; i < 20; i++) scriptWait(0); on = true; Show(false); break;
        case port::Off: if (refuse-- > 0) break; for (int i = 0; i < 20; i++) scriptWait(0); on = false; (*count)--; break; default: break;
        }
        port::Page(open, Show); bool k[256]; for (int i = 0; i < 256; i++) k[i] = InterlockedExchange(&keys[i], 0) != 0;
        if (k[VK_F10] && !port::Shared()) Show(!open); if (open && k[VK_RETURN]) port::Want(!on); if (open && k[VK_BACK]) Show(false), port::Return();
    }
}
extern "C" __declspec(dllexport) int Test(int what, int value) { if (what == 1) refuse = value; return what == 0 ? on : what == 2 ? open : 0; }
BOOL APIENTRY DllMain(HMODULE h, DWORD r, LPVOID) { if (r == DLL_PROCESS_ATTACH) scriptRegister(h, Main), keyboardHandlerRegister(OnKey); return TRUE; }
