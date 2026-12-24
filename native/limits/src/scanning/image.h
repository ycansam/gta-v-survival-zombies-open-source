#pragma once
#include "scanning/pattern.h"

namespace ur {
// Secciones ejecutables y legibles de un módulo cargado.
std::vector<Region> codeRegions(void* module);
}
