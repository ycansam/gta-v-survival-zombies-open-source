#include "scanning/signatures.h"
#include "streaming/memory_patches.h"
#include <algorithm>
#include <cstring>

namespace ur {
std::optional<MemoryPlan> planHeap(const std::vector<Region>& code, std::uint32_t targetMiB, ILog& log) {
    std::size_t count = 0;
    std::uint8_t* match = findUnique(code, signatures::HeapSize, &count);
    log.line("patron heap: %zu coincidencias", count);
    if (!match) return std::nullopt;
    std::uint8_t* immediate = match + 17;
    std::uint32_t bytes;
    std::memcpy(&bytes, immediate, sizeof bytes);
    std::uint32_t mib = bytes >> 20;
    // Debe ser "mov edx, imm32" con un múltiplo de 1 MiB cercano a los 478 MiB conocidos.
    if (immediate[-1] != 0xBA || (bytes & 0xFFFFF) || mib < 300 || mib > 1024) {
        log.line("heap: valor original no plausible (%u bytes)", bytes);
        return std::nullopt;
    }
    MemoryPlan plan;
    plan.originalMiB = mib;
    plan.appliedMiB = std::max(mib, std::min(targetMiB, 2047u));
    if (plan.appliedMiB != mib) plan.patches.push_back({immediate, bytes, plan.appliedMiB << 20});
    return plan;
}
}
