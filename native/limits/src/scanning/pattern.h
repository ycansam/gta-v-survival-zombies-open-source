#pragma once
#include <cstddef>
#include <cstdint>
#include <string>
#include <vector>

namespace ur {
struct Region {
    std::uint8_t* begin;
    std::size_t size;
};

// Patrón "48 8B ? ?" con comodines.
class Pattern {
public:
    explicit Pattern(const std::string& text);
    bool valid() const { return !bytes_.empty(); }
    // Todas las coincidencias, también las solapadas, hasta 'limit'.
    std::vector<std::uint8_t*> findAll(const std::vector<Region>& regions, std::size_t limit = 8) const;
private:
    std::vector<int> bytes_;
    std::size_t anchor_ = 0;
};

// Nulo salvo que haya exactamente una coincidencia; 'count' recibe cuántas hubo.
std::uint8_t* findUnique(const std::vector<Region>& regions, const std::string& pattern, std::size_t* count = nullptr);

std::uint8_t* followRel32(std::uint8_t* rel32);
// Todas las instrucciones E8 que llaman a 'target'.
std::vector<std::uint8_t*> findCalls(const std::vector<Region>& regions, const std::uint8_t* target);
}
