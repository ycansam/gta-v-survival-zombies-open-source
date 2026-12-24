#include "pools/pool_view.h"

namespace ur {
namespace {
constexpr std::uint32_t MaxCapacity = 1000000, MaxItem = 1 << 20;

bool plausible(const PoolState& s) {
    return s.capacity >= 1 && s.capacity <= MaxCapacity && s.used <= s.capacity;
}
}

std::optional<PoolState> readBasePool(const IMemory& memory, const void* pool) {
    auto base = static_cast<const std::uint8_t*>(pool);
    std::uint8_t header[0x24];
    if (!memory.read(base, header, sizeof header)) return std::nullopt;
    PoolState s;
    s.capacity = *reinterpret_cast<const std::uint32_t*>(header + 0x10);
    s.itemSize = *reinterpret_cast<const std::uint32_t*>(header + 0x14);
    s.used = *reinterpret_cast<const std::uint32_t*>(header + 0x20) & 0x3FFFFFFF;
    if (!plausible(s) || s.itemSize < 1 || s.itemSize > MaxItem) return std::nullopt;
    return s;
}

std::optional<PoolState> readAllocatorPool(const IMemory& memory, const void* pool) {
    auto base = static_cast<const std::uint8_t*>(pool);
    PoolState s;
    if (!base || !memory.get(base + 0x08, s.capacity) || !memory.get(base + 0x60, s.used) || !plausible(s))
        return std::nullopt;
    return s;
}
}
