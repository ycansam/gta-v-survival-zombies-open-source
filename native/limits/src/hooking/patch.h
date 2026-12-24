#pragma once
#include <cstdint>

namespace ur {
// Escribe 4 bytes solo si todavía contienen 'expected'.
struct Patch32 {
    std::uint8_t* at;
    std::uint32_t expected;
    std::uint32_t value;
};

bool writeBytes(void* at, const void* bytes, std::size_t count);
bool apply(const Patch32& patch);
}
