#include "hooking/near_stub.h"
#include <windows.h>
#include <cstring>

namespace ur {
std::uint8_t* makeNearJump(const std::uint8_t* anchor, const void* destination) {
    constexpr std::uintptr_t Step = 0x10000, Reach = 0x70000000;
    std::uintptr_t origin = reinterpret_cast<std::uintptr_t>(anchor) & ~(Step - 1);
    for (std::uintptr_t distance = Step; distance < Reach && distance < origin; distance += Step) {
        void* page = VirtualAlloc(reinterpret_cast<void*>(origin - distance), Step, MEM_RESERVE | MEM_COMMIT, PAGE_READWRITE);
        if (!page) continue;
        auto code = static_cast<std::uint8_t*>(page);
        const std::uint8_t jump[6] = {0xFF, 0x25, 0, 0, 0, 0};
        std::memcpy(code, jump, sizeof jump);
        std::memcpy(code + sizeof jump, &destination, sizeof destination);
        DWORD old = 0;
        VirtualProtect(page, Step, PAGE_EXECUTE_READ, &old);
        return code;
    }
    return nullptr;
}
}
