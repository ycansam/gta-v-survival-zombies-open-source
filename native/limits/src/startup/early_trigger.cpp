#include "startup/early_trigger.h"
#include <windows.h>
#include <atomic>

namespace ur {
namespace {
using TimeFn = void(WINAPI*)(LPFILETIME);
TimeFn original = nullptr;
bool (*callback)(unsigned) = nullptr;
std::uint8_t *low = nullptr, *high = nullptr;
std::atomic<bool> done{false}, busy{false};
std::atomic<unsigned> attempts{0};

void WINAPI detour(LPFILETIME time) {
    original(time);
    if (done.load(std::memory_order_relaxed)) return;
    auto from = static_cast<std::uint8_t*>(__builtin_return_address(0));
    if (from < low || from >= high || busy.exchange(true)) return;
    if (!done && callback(++attempts)) done = true;
    busy = false;
}
}

bool installEarlyTrigger(HookSet& hooks, void* gameModule, bool (*run)(unsigned)) {
    auto base = static_cast<std::uint8_t*>(gameModule);
    auto nt = reinterpret_cast<IMAGE_NT_HEADERS*>(base + reinterpret_cast<IMAGE_DOS_HEADER*>(base)->e_lfanew);
    low = base;
    high = base + nt->OptionalHeader.SizeOfImage;
    callback = run;
    void* target = reinterpret_cast<void*>(GetProcAddress(GetModuleHandleW(L"kernel32.dll"), "GetSystemTimeAsFileTime"));
    return target && hooks.add(target, reinterpret_cast<void*>(&detour), reinterpret_cast<void**>(&original));
}
}
