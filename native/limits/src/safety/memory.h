#pragma once
#include <cstddef>
#include <cstdint>

namespace ur {
// Lecturas que fallan devolviendo falso en vez de cerrar el juego.
struct IMemory {
    virtual ~IMemory() = default;
    virtual bool read(const void* from, void* to, std::size_t bytes) const = 0;
    template <class T> bool get(const void* from, T& out) const { return read(from, &out, sizeof(T)); }
};

class ProcessMemory : public IMemory {
public:
    bool read(const void* from, void* to, std::size_t bytes) const override;
};
}
