#include "hooking/patch.h"
#include <windows.h>
#include <cstring>

namespace ur {
bool writeBytes(void* at, const void* bytes, std::size_t count) {
    DWORD old = 0;
    if (!VirtualProtect(at, count, PAGE_EXECUTE_READWRITE, &old)) return false;
    std::memcpy(at, bytes, count);
    VirtualProtect(at, count, old, &old);
    FlushInstructionCache(GetCurrentProcess(), at, count);
    return true;
}

bool apply(const Patch32& patch) {
    std::uint32_t now;
    std::memcpy(&now, patch.at, sizeof now);
    return now == patch.expected && writeBytes(patch.at, &patch.value, sizeof patch.value);
}
}
