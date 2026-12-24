#pragma once
#include "hooking/patch.h"
#include "logging/log.h"
#include "scanning/pattern.h"
#include <optional>
#include <vector>

namespace ur {
struct MemoryPlan {
    std::vector<Patch32> patches;
    std::uint32_t originalMiB = 0, appliedMiB = 0;
};

// Preparan los parches sin escribir. Vacío (nullopt) si el patrón no es único o el valor original no cuadra.
std::optional<MemoryPlan> planHeap(const std::vector<Region>& code, std::uint32_t targetMiB, ILog& log);
std::optional<MemoryPlan> planStreaming(const std::vector<Region>& code, std::uint32_t targetMiB, ILog& log);
}
