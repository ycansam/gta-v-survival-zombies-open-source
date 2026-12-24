#pragma once

// Patrones y su procedencia. Todos dan 1 coincidencia en el .text volcado de la 1.0.3889.0.
namespace ur::signatures {
// ScriptHookVDotNet, source/core/Game/NativeMemory.cs (zlib).
constexpr const char* PedPool = "48 8B 05 ? ? ? ? 41 0F BF C8 0F BF 40 10";
constexpr const char* ObjectPool = "48 8B 05 ? ? ? ? 8B 78 10 85 FF";
constexpr const char* VehiclePool = "48 8B 05 ? ? ? ? F3 0F 59 F6 48 8B 08";
constexpr const char* ScriptGuidPool = "4C 8B 05 ? ? ? ? 41 3B 50 ? 7D ? 49 8B 40";
constexpr const char* BuildingPool = "83 38 FF 74 27 D1 EA F6 C2 01 74 20";
// Publicados en FiveM (PoolManagement.cpp) y PoolManager; aquí solo el dato, sin su código.
constexpr const char* PoolAllocate = "18 83 F9 FF 75 03 33 C0 C3 41";          // función en -6
constexpr const char* PoolSizeCall = "E8 ? ? ? ? 48 8D 4F 38 41 B0 01";        // destino = función de tamaño
// HeapAdjuster (gtav-HeapAdjuster-ini): inmediato del heap en +17.
constexpr const char* HeapSize = "83 C8 01 48 8D 0D ? ? ? ? 41 B1 01 45 33 C0";
// FiveM PatchExtendedBudgeting.cpp.
constexpr const char* StreamReservation = "41 B8 00 00 00 40 48 8B D5 89";      // inmediato en +2
constexpr const char* ResourceCache = "BA 00 00 05 00 48 8B C8 44 88";          // inmediatos en +1 y +23
constexpr const char* VramTable = "4C 63 C0 48 8D 05 ? ? ? ? 48 8D 14";         // rel32 en +6
}
