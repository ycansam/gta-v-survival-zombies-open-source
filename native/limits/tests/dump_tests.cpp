// Ejecuta el escaneo y la preparación de parches reales sobre el .text volcado, sin el juego.
#include "check.h"
#include "pools/global_pools.h"
#include "pools/resize/size_hook.h"
#include "scanning/signatures.h"
#include "streaming/memory_patches.h"
#include "streaming/texture_budget.h"
#include <cstring>
#include <fstream>
#include <memory>

namespace {
using namespace ur;
constexpr std::size_t Rva1 = 0x1000, Len1 = 0x19cd600, Rva2 = 0x3188000, Len2 = 0xcd3c00;

struct PrintLog : ILog {
    void write(const std::string& line) override { std::printf("  %s\n", line.c_str()); }
};
}

namespace test {
void dumpTests(const std::string& dumpPath) {
    std::ifstream file(dumpPath, std::ios::binary);
    if (!file) {
        std::printf("volcado no disponible: pruebas de patrones omitidas\n");
        return;
    }
    // Imagen con las dos secciones en sus RVA, para que los desplazamientos relativos resuelvan como en memoria.
    auto image = std::make_unique<std::uint8_t[]>(Rva2 + Len2);
    file.read(reinterpret_cast<char*>(image.get() + Rva1), Len1);
    file.read(reinterpret_cast<char*>(image.get() + Rva2), Len2);
    CHECK(file.gcount() == static_cast<std::streamsize>(Len2));
    std::vector<Region> code = {{image.get() + Rva1, Len1}, {image.get() + Rva2, Len2}};
    PrintLog log;

    const char* all[] = {signatures::PedPool, signatures::ObjectPool, signatures::VehiclePool, signatures::ScriptGuidPool,
                         signatures::BuildingPool, signatures::PoolAllocate, signatures::PoolSizeCall, signatures::HeapSize,
                         signatures::StreamReservation, signatures::ResourceCache, signatures::VramTable};
    for (const char* pattern : all) {
        std::size_t count = 0;
        findUnique(code, pattern, &count);
        std::printf("  %zu coincidencia(s): %s\n", count, pattern);
        CHECK(count == 1);
    }
    GlobalPools globals;
    globals.locate(code, log);
    CHECK(globals.all().size() == 6);
    SizeSites sites = findSizeSites(code, log);
    CHECK(sites.function != nullptr && sites.calls.size() == 263);
    auto heap = planHeap(code, 1024, log);
    CHECK(heap && heap->originalMiB == 478 && heap->appliedMiB == 1024 && heap->patches.size() == 1);
    CHECK(heap && !planHeap(code, 100, log)->patches.size());   // nunca baja
    auto stream = planStreaming(code, 1536, log);
    CHECK(stream && stream->originalMiB == 1024 && stream->appliedMiB == 1536 && stream->patches.size() == 3);
    CHECK(findBudgetTable(code, log) != nullptr);
}
}
