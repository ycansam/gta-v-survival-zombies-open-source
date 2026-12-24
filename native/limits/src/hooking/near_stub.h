#pragma once
#include <cstdint>

namespace ur {
// Salto absoluto colocado a menos de 2 GB de 'anchor', alcanzable con un CALL rel32.
std::uint8_t* makeNearJump(const std::uint8_t* anchor, const void* destination);
}
