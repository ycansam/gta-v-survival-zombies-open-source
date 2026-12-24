#pragma once
#include <cstdint>
#include <vector>

namespace ur {
// Cambia el destino de cada CALL. No toca la entrada de la función, que ScriptHookV ya tiene enganchada.
std::size_t redirectCalls(const std::vector<std::uint8_t*>& calls, const std::uint8_t* stub);
}
