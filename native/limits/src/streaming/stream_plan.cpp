#include "scanning/signatures.h"
#include "streaming/memory_patches.h"
#include <algorithm>
#include <cstring>

namespace ur {
namespace {
std::uint32_t read32(const std::uint8_t* at) {
    std::uint32_t v;
    std::memcpy(&v, at, sizeof v);
    return v;
}
constexpr std::uint32_t Reservation = 0x40000000, CacheSlots = 0x50000, CacheTotal = 0x5001B,
                        MoreSlots = 0xA0000, MoreTotal = 0xA001B;
}

std::optional<MemoryPlan> planStreaming(const std::vector<Region>& code, std::uint32_t targetMiB, ILog& log) {
    std::size_t reservations = 0, caches = 0;
    std::uint8_t* reservation = findUnique(code, signatures::StreamReservation, &reservations);
    std::uint8_t* cache = findUnique(code, signatures::ResourceCache, &caches);
    log.line("patron reserva de streaming: %zu; cache de recursos: %zu", reservations, caches);
    if (!reservation || !cache) return std::nullopt;
    if (read32(reservation + 2) != Reservation || read32(cache + 1) != CacheSlots || read32(cache + 23) != CacheTotal) {
        log.line("streaming: valores originales distintos de los esperados");
        return std::nullopt;
    }
    MemoryPlan plan;
    plan.originalMiB = Reservation >> 20;
    plan.appliedMiB = std::max(plan.originalMiB, std::min(targetMiB, 2047u));
    if (plan.appliedMiB != plan.originalMiB)
        plan.patches = {{reservation + 2, Reservation, plan.appliedMiB << 20},
                        {cache + 1, CacheSlots, MoreSlots},
                        {cache + 23, CacheTotal, MoreTotal}};
    return plan;
}
}
