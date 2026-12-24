#include "pools/resize/size_hook.h"
#include "scanning/signatures.h"
#include <algorithm>
#include <cstring>

namespace ur {
namespace {
// La original ("xor r11d,r11d / mov r10d,edx") o el salto "mov rax,imm64 / push rax / ret" de ScriptHookV.
bool knownEntry(const std::uint8_t* f) {
    const std::uint8_t game[] = {0x45, 0x33, 0xDB, 0x44, 0x8B, 0xD2};
    return std::memcmp(f, game, sizeof game) == 0 || (f[0] == 0x48 && f[1] == 0xB8 && f[10] == 0x50 && f[11] == 0xC3);
}
constexpr std::size_t MinCalls = 150, MaxCalls = 500;
}

SizeSites findSizeSites(const std::vector<Region>& code, ILog& log) {
    std::size_t count = 0;
    std::uint8_t* match = findUnique(code, signatures::PoolSizeCall, &count);
    log.line("patron tamano de pool: %zu coincidencias", count);
    if (!match) return {};
    std::uint8_t* function = followRel32(match + 1);
    bool inside = std::any_of(code.begin(), code.end(),
                              [&](const Region& r) { return function >= r.begin && function + 16 <= r.begin + r.size; });
    if (!inside || !knownEntry(function)) {
        log.line("la funcion de tamano no tiene la entrada esperada");
        return {};
    }
    std::vector<std::uint8_t*> calls = findCalls(code, function);
    log.line("llamadas a la funcion de tamano: %zu", calls.size());
    if (calls.size() < MinCalls || calls.size() > MaxCalls) return {};
    calls.erase(std::remove(calls.begin(), calls.end(), match), calls.end());
    return {function, std::move(calls)};
}
}
