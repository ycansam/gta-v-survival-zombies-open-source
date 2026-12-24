#include "pools/census/allocate_watch.h"

namespace ur {
void AllocateWatch::note(const void* pool, std::uint32_t used, bool failed) {
    std::size_t start = (reinterpret_cast<std::uintptr_t>(pool) >> 4) % Slots;
    for (std::size_t probe = 0; probe < Slots; ++probe) {
        Entry& e = entries_[(start + probe) % Slots];
        const void* current = e.pool.load(std::memory_order_acquire);
        if (!current && e.pool.compare_exchange_strong(current, pool)) current = pool;
        if (current != pool) continue;
        std::uint32_t peak = e.peak.load(std::memory_order_relaxed);
        while (used > peak && !e.peak.compare_exchange_weak(peak, used)) {}
        if (failed) e.failures.fetch_add(1, std::memory_order_relaxed);
        return;
    }
}

bool AllocateWatch::slot(std::size_t index, SeenPool& out) const {
    const Entry& e = entries_[index];
    out.pool = e.pool.load(std::memory_order_acquire);
    out.peak = e.peak.load();
    out.failures = e.failures.load();
    return out.pool != nullptr;
}
}
