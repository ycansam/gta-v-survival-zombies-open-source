#include "hooking/patch.h"
#include "scanning/signatures.h"
#include "streaming/texture_budget.h"
#include <algorithm>

namespace ur {
std::uint64_t* findBudgetTable(const std::vector<Region>& code, ILog& log) {
    std::size_t count = 0;
    std::uint8_t* match = findUnique(code, signatures::VramTable, &count);
    log.line("patron tabla de texturas: %zu coincidencias", count);
    return match ? reinterpret_cast<std::uint64_t*>(followRel32(match + 6)) : nullptr;
}

bool raiseBudget(const IMemory& memory, std::uint64_t* table, std::uint32_t targetMiB, ILog& log) {
    std::uint64_t values[BudgetEntries];
    if (!table || !memory.read(table, values, sizeof values)) return false;
    std::uint64_t top = *std::max_element(values, values + BudgetEntries);
    if (top < (512ull << 20) || top > (6ull << 30)) {
        log.line("tabla de texturas: maximo original no plausible (%llu bytes); no se toca", top);
        return false;
    }
    std::uint64_t budget = static_cast<std::uint64_t>(targetMiB) << 20;
    const std::uint64_t share[4] = {budget / 2, budget * 2 / 3, budget, budget};
    for (std::size_t i = 0; i < BudgetEntries; ++i) values[i] = std::max(values[i], share[i % 4]);
    bool written = writeBytes(table, values, sizeof values);
    log.line("tabla de texturas: maximo %llu -> %llu MiB (%s)", top >> 20,
             std::max(top, budget) >> 20, written ? "escrita" : "fallo");
    return written;
}
}
