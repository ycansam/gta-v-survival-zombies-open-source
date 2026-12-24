#pragma once
#include "safety/memory.h"
#include <optional>

namespace ur {
struct PoolState {
    std::uint32_t capacity = 0, used = 0, itemSize = 0;
};

// rage::fwBasePool (ScriptHookVDotNet, FwBasePool.cs): flags +0x08, capacidad +0x10, tamaño +0x14, usados +0x20.
std::optional<PoolState> readBasePool(const IMemory& memory, const void* pool);
// rage::sysMemPoolAllocator (vehículos): tamaño +0x08, ocupados +0x60.
std::optional<PoolState> readAllocatorPool(const IMemory& memory, const void* pool);
}
