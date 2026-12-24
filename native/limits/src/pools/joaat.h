#pragma once
#include <cstdint>
#include <string_view>

namespace ur {
// rage::atStringHash: Jenkins one-at-a-time sobre minúsculas.
constexpr std::uint32_t joaat(std::string_view name) {
    std::uint32_t hash = 0;
    for (char c : name) {
        hash += static_cast<std::uint8_t>(c >= 'A' && c <= 'Z' ? c + 32 : c);
        hash += hash << 10;
        hash ^= hash >> 6;
    }
    hash += hash << 3;
    hash ^= hash >> 11;
    hash += hash << 15;
    return hash;
}
}
