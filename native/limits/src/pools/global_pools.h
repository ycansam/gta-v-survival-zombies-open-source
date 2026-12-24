#pragma once
#include "logging/log.h"
#include "pools/pool_view.h"
#include "scanning/pattern.h"
#include <string>
#include <vector>

namespace ur {
struct GlobalPool {
    const char* name;
    std::uint8_t* slot;     // variable global que apunta al pool
    bool allocator;         // verdadero: doble indirección y sysMemPoolAllocator
};

// Punteros globales de los pools que se pueden leer directamente; el que no salga único se omite.
class GlobalPools {
public:
    void locate(const std::vector<Region>& code, ILog& log);
    const std::vector<GlobalPool>& all() const { return pools_; }
    // Dirección del pool ya creado, o nulo.
    const void* address(const IMemory& memory, const GlobalPool& pool) const;
private:
    std::vector<GlobalPool> pools_;
};
}
