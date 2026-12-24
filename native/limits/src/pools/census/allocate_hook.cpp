#include "pools/census/allocate_hook.h"

namespace ur {
namespace {
using AllocateFn = void* (*)(void*);
AllocateFn original = nullptr;
AllocateWatch* target = nullptr;

void* detour(void* pool) {
    void* item = original(pool);
    std::uint32_t used = *reinterpret_cast<const std::uint32_t*>(static_cast<const std::uint8_t*>(pool) + 0x20) & 0x3FFFFFFF;
    target->note(pool, used, item == nullptr);
    return item;
}
}

bool installAllocateHook(HookSet& hooks, void* function, AllocateWatch& watch) {
    target = &watch;
    return hooks.add(function, reinterpret_cast<void*>(&detour), reinterpret_cast<void**>(&original));
}
}
