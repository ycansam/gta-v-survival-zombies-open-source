#include "pools/global_pools.h"
#include "scanning/signatures.h"

namespace ur {
void GlobalPools::locate(const std::vector<Region>& code, ILog& log) {
    struct Entry { const char* name; const char* pattern; int rel32; bool allocator; };
    const Entry entries[] = {
        {"Peds", signatures::PedPool, 3, false},
        {"Object", signatures::ObjectPool, 3, false},
        {"Vehicles", signatures::VehiclePool, 3, true},
        {"fwScriptGuid", signatures::ScriptGuidPool, 3, false},
        {"Building", signatures::BuildingPool, 47, false},
        {"AnimatedBuilding", signatures::BuildingPool, 15, false},
    };
    pools_.clear();
    for (const Entry& e : entries) {
        std::size_t count = 0;
        std::uint8_t* match = findUnique(code, e.pattern, &count);
        log.line("patron pool %s: %zu coincidencias", e.name, count);
        if (match) pools_.push_back({e.name, followRel32(match + e.rel32), e.allocator});
    }
}

const void* GlobalPools::address(const IMemory& memory, const GlobalPool& pool) const {
    void* p = nullptr;
    if (!memory.get(pool.slot, p) || !p) return nullptr;
    if (pool.allocator && !memory.get(p, p)) return nullptr;
    return p;
}
}
