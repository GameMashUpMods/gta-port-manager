#pragma once
// The few functions of GTA V the menu needs. Names and numbers: the open list alloc8or/gta5-nativedb-data.
#include "types.h"
#include "nativeCaller.h"
namespace DLC {
    inline BOOL GET_IS_LOADING_SCREEN_ACTIVE() { return invoke<BOOL>(0x10D0A8F259E93EC9ULL); }
}
namespace GRAPHICS {
    inline void DRAW_RECT(float x, float y, float width, float height, int r, int g, int b, int a, BOOL p8) { invoke<Void>(0x3A618A217E5154F0ULL, x, y, width, height, r, g, b, a, p8); }
}
namespace HUD {
    inline void BEGIN_TEXT_COMMAND_DISPLAY_TEXT(const char* text) { invoke<Void>(0x25FBB336DF1804CBULL, text); }
    inline void END_TEXT_COMMAND_DISPLAY_TEXT(float x, float y, int p2) { invoke<Void>(0xCD015E5BB0D96A57ULL, x, y, p2); }
    inline void ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME(const char* text) { invoke<Void>(0x6C188BE134E074AAULL, text); }
    inline void SET_TEXT_SCALE(float scale, float size) { invoke<Void>(0x07C837F9A01C34C9ULL, scale, size); }
    inline void SET_TEXT_COLOUR(int red, int green, int blue, int alpha) { invoke<Void>(0xBE6B23FFA53FB442ULL, red, green, blue, alpha); }
    inline void SET_TEXT_JUSTIFICATION(int justifyType) { invoke<Void>(0x4E096588B13FFECAULL, justifyType); }
    inline void SET_TEXT_WRAP(float start, float end) { invoke<Void>(0x63145D9C883A1A70ULL, start, end); }
    inline void SET_TEXT_FONT(int fontType) { invoke<Void>(0x66E0276CC5F6B9DAULL, fontType); }
}
namespace MISC {
    inline float GET_FRAME_TIME() { return invoke<float>(0x15C40837039FFAF7ULL); }
}
namespace NETWORK {
    inline BOOL NETWORK_IS_SESSION_STARTED() { return invoke<BOOL>(0x9DE624D2FC4B603FULL); }
}
namespace PAD {
    inline BOOL IS_DISABLED_CONTROL_PRESSED(int control, int action) { return invoke<BOOL>(0xE2587F8CBBD87B1DULL, control, action); }
    inline BOOL IS_DISABLED_CONTROL_JUST_PRESSED(int control, int action) { return invoke<BOOL>(0x91AEF906BCA88877ULL, control, action); }
    inline BOOL IS_USING_KEYBOARD_AND_MOUSE(int control) { return invoke<BOOL>(0xA571D46727E2B718ULL, control); }
    inline void DISABLE_CONTROL_ACTION(int control, int action, BOOL disableRelatedActions) { invoke<Void>(0xFE99B66D079CF6BCULL, control, action, disableRelatedActions); }
}
namespace PLAYER {
    inline BOOL IS_PLAYER_PLAYING(Player player) { return invoke<BOOL>(0x5E9564D8246B909AULL, player); }
    inline BOOL IS_PLAYER_CONTROL_ON(Player player) { return invoke<BOOL>(0x49C32D60007AFA47ULL, player); }
    inline Player PLAYER_ID() { return invoke<Player>(0x4F8644AF03D0E0D6ULL); }
}
