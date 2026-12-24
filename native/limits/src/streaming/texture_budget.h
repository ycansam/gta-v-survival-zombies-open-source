#pragma once
#include "logging/log.h"
#include "safety/memory.h"
#include "scanning/pattern.h"

namespace ur {
constexpr std::size_t BudgetEntries = 80;   // 20 filas de 4 calidades (FiveM PatchExtendedBudgeting.cpp)

std::uint64_t* findBudgetTable(const std::vector<Region>& code, ILog& log);
// Sube la tabla (mitad, dos tercios, total, total) sin bajar ninguna celda. Falso si el contenido no cuadra.
bool raiseBudget(const IMemory& memory, std::uint64_t* table, std::uint32_t targetMiB, ILog& log);
}
