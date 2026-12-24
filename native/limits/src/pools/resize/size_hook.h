#pragma once
#include "logging/log.h"
#include "pools/resize/size_table.h"
#include "scanning/pattern.h"

namespace ur {
struct SizeSites {
    std::uint8_t* function = nullptr;
    std::vector<std::uint8_t*> calls;   // sin la llamada de la firma, que queda intacta para otros escáneres
};

// Falla (function nula) si el patrón no es único, la entrada no es la esperada o el número de llamadas es raro.
SizeSites findSizeSites(const std::vector<Region>& code, ILog& log);
bool installSizeHook(const SizeSites& sites, SizeTable& table, ILog& log);
}
