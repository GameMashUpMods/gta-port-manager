// PortTest.asi: only for tests in the real game, story mode, never shipped. Watches every port through its link and takes orders from PortTest.cmd in GTA's folder; what it sees goes to PortTest.log.
//   build: build.cmd live   orders: arm, car, out, foes <n>, clear, kill, day, go <x> <y> <z> <heading>, health <n>, wanted <n>, safe 1 (no damage, no police)
#include <cstdio>
#include <cstdarg>
#include <string>
#include <vector>
#include "main.h"
#include <cmath>
#include "natives.h"
#include "../port_menu.h"
namespace MISC = GAMEPLAY; namespace TASK = AI; namespace CLOCK = TIME; namespace CAMERA = CAM;  // the SDK has the old names
static Hash H(const char* s) { return MISC::GET_HASH_KEY(const_cast<char*>(s)); }
static FILE* out; static void Log(const char* f, ...) { SYSTEMTIME t; GetLocalTime(&t); fprintf(out, "[%02d:%02d:%02d.%03d] ", t.wHour, t.wMinute, t.wSecond, t.wMilliseconds); va_list a; va_start(a, f); vfprintf(out, f, a); va_end(a); fputc('\n', out); fflush(out); }
static const char* const kArms[] = {"WEAPON_PISTOL", "WEAPON_COMBATPISTOL", "WEAPON_MICROSMG", "WEAPON_SMG", "WEAPON_ASSAULTRIFLE", "WEAPON_CARBINERIFLE", "WEAPON_PUMPSHOTGUN", "WEAPON_SNIPERRIFLE", "WEAPON_RPG", "WEAPON_GRENADE", "WEAPON_BAT", "WEAPON_KNIFE", "WEAPON_NIGHTSTICK", "WEAPON_STICKYBOMB", "WEAPON_APPISTOL", "WEAPON_MG"};
struct Me { Hash model = 0; int arms = 0, ammo = 0, health = 0, armour = 0; unsigned look = 0; bool operator==(const Me& o) const { return model == o.model && arms == o.arms && ammo == o.ammo && look == o.look; } };
static Me See(Ped p) {
    Me m; m.model = ENTITY::GET_ENTITY_MODEL(p); m.health = ENTITY::GET_ENTITY_HEALTH(p); m.armour = PED::GET_PED_ARMOUR(p);
    for (int i = 0; i < int(std::size(kArms)); i++) { const Hash h = H(kArms[i]); if (WEAPON::HAS_PED_GOT_WEAPON(p, h, FALSE)) m.arms |= 1 << i, m.ammo += WEAPON::GET_AMMO_IN_PED_WEAPON(p, h); }
    for (int c = 0; c < 12; c++) m.look = m.look * 131 + PED::GET_PED_DRAWABLE_VARIATION(p, c) * 17 + PED::GET_PED_TEXTURE_VARIATION(p, c); for (int c = 0; c < 3; c++) m.look = m.look * 131 + PED::GET_PED_PROP_INDEX(p, c) + 1; return m;
}
static bool Model(Hash h) { for (int i = 0; i < 300; i++) { STREAMING::REQUEST_MODEL(h); if (STREAMING::HAS_MODEL_LOADED(h)) return true; WAIT(0); } return false; }
static bool safe; static std::vector<Ped> men; static Vehicle car;
static void Order(const char* w) {
    const Player pl = PLAYER::PLAYER_ID(); const Ped p = PLAYER::PLAYER_PED_ID(); int n = 0; float x, y, z, h; const Vector3 a = ENTITY::GET_ENTITY_COORDS(p, TRUE);
    if (!strcmp(w, "arm")) { for (const char* k : {"WEAPON_PISTOL", "WEAPON_SMG", "WEAPON_CARBINERIFLE", "WEAPON_KNIFE"}) WEAPON::GIVE_WEAPON_TO_PED(p, H(k), 90, FALSE, FALSE); PED::SET_PED_ARMOUR(p, 60); }
    else if (!strcmp(w, "car")) { const Hash m = H("buffalo"); if (Model(m)) { car = VEHICLE::CREATE_VEHICLE(m, a.x, a.y, a.z + .5f, ENTITY::GET_ENTITY_HEADING(p), FALSE, TRUE); PED::SET_PED_INTO_VEHICLE(p, car, -1); STREAMING::SET_MODEL_AS_NO_LONGER_NEEDED(m); } }
    else if (!strcmp(w, "out")) { TASK::CLEAR_PED_TASKS_IMMEDIATELY(p); if (ENTITY::DOES_ENTITY_EXIST(car)) VEHICLE::DELETE_VEHICLE(&car); }
    else if (sscanf_s(w, "foes %d", &n) == 1) { const Hash m = H("g_m_y_lost_01"), g = H("HATES_PLAYER"); if (Model(m)) for (int i = 0; i < n; i++) { const float d = i * 6.283f / n; const Ped q = PED::CREATE_PED(4, m, a.x + 6 * cosf(d), a.y + 6 * sinf(d), a.z, 0, FALSE, FALSE); PED::SET_PED_RELATIONSHIP_GROUP_HASH(q, g); PED::SET_PED_COMBAT_ATTRIBUTES(q, 46, TRUE); TASK::TASK_COMBAT_PED(q, p, 0, 16); men.push_back(q); } }
    else if (!strcmp(w, "clear")) { for (Ped q : men) if (ENTITY::DOES_ENTITY_EXIST(q)) PED::DELETE_PED(&q); men.clear(); PLAYER::CLEAR_PLAYER_WANTED_LEVEL(pl); }
    else if (!strcmp(w, "kill")) { PLAYER::SET_PLAYER_INVINCIBLE(pl, FALSE); ENTITY::SET_ENTITY_INVINCIBLE(p, FALSE); ENTITY::SET_ENTITY_PROOFS(p, FALSE, FALSE, FALSE, FALSE, FALSE, FALSE, FALSE, FALSE); ENTITY::SET_ENTITY_HEALTH(p, 0); }
    else if (!strcmp(w, "day")) { CLOCK::SET_CLOCK_TIME(12, 0, 0); MISC::SET_WEATHER_TYPE_NOW_PERSIST("EXTRASUNNY"); }
    else if (sscanf_s(w, "health %d", &n) == 1) ENTITY::SET_ENTITY_HEALTH(p, n);
    else if (sscanf_s(w, "wanted %d", &n) == 1) { PLAYER::SET_PLAYER_WANTED_LEVEL(pl, n, FALSE); PLAYER::SET_PLAYER_WANTED_LEVEL_NOW(pl, FALSE); }
    else if (sscanf_s(w, "go %f %f %f %f", &x, &y, &z, &h) == 4) { ENTITY::SET_ENTITY_COORDS(p, x, y, z, FALSE, FALSE, FALSE, FALSE); ENTITY::SET_ENTITY_HEADING(p, h); }
    else if (sscanf_s(w, "safe %d", &n) == 1) safe = n != 0;
    Log("order: %s", w);
}
static void Main() {
    if (!out) out = _fsopen("PortTest.log", "w", 0x20); Log("started"); Me own; bool have = false, told = false; std::string last; DWORD off = 0, beat = 0; int frames = 0;
    for (;; WAIT(0)) {
        const Ped p = PLAYER::PLAYER_PED_ID(); int on = 0; std::string s; frames++;
        if (safe && !ENTITY::IS_ENTITY_DEAD(p)) { ENTITY::SET_ENTITY_HEALTH(p, ENTITY::GET_ENTITY_MAX_HEALTH(p)); if (PLAYER::GET_PLAYER_WANTED_LEVEL(PLAYER::PLAYER_ID())) PLAYER::CLEAR_PLAYER_WANTED_LEVEL(PLAYER::PLAYER_ID()); }
        for (port::Link* l : port::All()) { on += l->on != 0; char b[160]; sprintf_s(b, "%s on=%ld ask=%ld page=%ld quiet=%ld%s%s | ", l->id, l->on, l->ask, l->view, l->quiet, l->note && *l->note ? " note=" : "", l->note ? l->note : ""); s += b; }
        const bool dead = ENTITY::IS_ENTITY_DEAD(p), veh = PED::IS_PED_IN_ANY_VEHICLE(p, FALSE), black = CAMERA::IS_SCREEN_FADED_OUT(), ctl = PLAYER::IS_PLAYER_CONTROL_ON(PLAYER::PLAYER_ID()); char b[200];
        sprintf_s(b, "model=%08X%s%s%s%s online=%d", unsigned(ENTITY::GET_ENTITY_MODEL(p)), dead ? " DEAD" : "", veh ? " car" : "", black ? " black" : "", ctl ? "" : " nocontrol", NETWORK::NETWORK_IS_SESSION_STARTED()); s += b;
        if (on > 1) Log("TWO AT ONCE: %s", s.c_str()); if (s != last) { last = s; Log("%s", s.c_str()); }
        if (on || dead || black || !ctl) off = 0, told = false; else if (!off) off = GetTickCount();
        if (off && GetTickCount() - off > 1500 && !told) { told = true; const Me m = See(p); Log("own: model=%08X arms=%04X ammo=%d look=%08X health=%d armour=%d%s", unsigned(m.model), m.arms, m.ammo, m.look, m.health, m.armour, !have ? " FIRST" : m == own ? " SAME" : " DIFFERENT"); own = m; have = true; }
        if (GetTickCount() - beat > 5000) { Log("beat %d frames, all=%d", frames, int(port::All().size())); frames = 0; beat = GetTickCount(); }
        if (FILE* f = _fsopen("PortTest.cmd", "r", 0x20)) { char w[200] = ""; fgets(w, sizeof w, f); fclose(f); w[strcspn(w, "\r\n")] = 0; if (*w && DeleteFileA("PortTest.cmd")) { Order(w); if (!strcmp(w, "arm") || !strncmp(w, "health", 6)) told = false, have = false; } }
    }
}
// it carries a link like every port does (the header brings one), but without an id, so nobody lists it
BOOL APIENTRY DllMain(HMODULE h, DWORD reason, LPVOID) { if (reason == DLL_PROCESS_ATTACH) scriptRegister(h, Main); if (reason == DLL_PROCESS_DETACH) scriptUnregister(h); return TRUE; }
