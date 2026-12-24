#include "hooking/call_redirect.h"
#include "hooking/near_stub.h"
#include "pools/resize/size_hook.h"

namespace ur {
namespace {
using SizeFn = std::int64_t (*)(void*, std::uint32_t, int);
SizeFn original = nullptr;
SizeTable* sizes = nullptr;

std::int64_t detour(void* configManager, std::uint32_t hash, int defaultSize) {
    return sizes->decide(hash, original(configManager, hash, defaultSize));
}
}

bool installSizeHook(const SizeSites& sites, SizeTable& table, ILog& log) {
    if (!sites.function) return false;
    original = reinterpret_cast<SizeFn>(sites.function);
    sizes = &table;
    std::uint8_t* stub = makeNearJump(sites.function, reinterpret_cast<const void*>(&detour));
    if (!stub) {
        log.line("sin memoria cerca del ejecutable para el salto");
        return false;
    }
    std::size_t done = redirectCalls(sites.calls, stub);
    log.line("llamadas redirigidas: %zu de %zu", done, sites.calls.size());
    return done > 0;
}
}
