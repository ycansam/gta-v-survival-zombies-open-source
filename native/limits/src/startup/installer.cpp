#include "startup/installer.h"
#include "pools/census/allocate_hook.h"
#include "pools/resize/size_hook.h"
#include "scanning/image.h"
#include "scanning/signatures.h"
#include "streaming/memory_patches.h"
#include "streaming/texture_budget.h"

namespace ur {
namespace {
constexpr unsigned MaxAttempts = 200;

void safeMode(Engine& e, const std::string& reason) {
    e.log.line("MODO SEGURO: %s. No se amplia nada.", reason.c_str());
    e.status.set(channel::SafeMode, reason);
}

void applyAll(Engine& e, const MemoryPlan& plan, const char* what, void (Status::*record)(std::uint32_t, std::uint32_t)) {
    bool ok = true;
    for (const Patch32& patch : plan.patches) ok = apply(patch) && ok;
    (e.status.*record)(plan.originalMiB, ok ? plan.appliedMiB : plan.originalMiB);
    e.log.line("%s: %u -> %u MiB (%s)", what, plan.originalMiB, plan.appliedMiB, ok ? "escrito" : "FALLO al escribir");
}

void reportTiming(Engine& e) {
    for (const GlobalPool& pool : e.globals.all()) {
        bool exists = e.globals.address(e.memory, pool) != nullptr;
        e.log.line("al arrancar, pool %s: %s", pool.name, exists ? "YA CREADO (llegamos tarde)" : "sin crear");
    }
}
}

namespace {
// Espera a que el código esté descifrado y localiza los pools. nullopt: hay que reintentar.
std::optional<bool> locate(Engine& e, const std::vector<Region>& code, unsigned attempt) {
    // Sonda barata: si la función de reserva no aparece, el código aún no está descifrado.
    if (Pattern(signatures::PoolAllocate).findAll(code, 1).empty()) {
        if (attempt < MaxAttempts) return std::nullopt;
        safeMode(e, "no se reconoce el codigo del juego");
        return false;
    }
    e.log.line("codigo reconocido en el intento %u", attempt);
    e.globals.locate(code, e.log);
    return true;
}
}

bool observe(Engine& e, void* gameModule, unsigned attempt) {
    std::optional<bool> found = locate(e, codeRegions(gameModule), attempt);
    if (!found) return false;
    if (*found) e.status.set(channel::Observing, "solo lectura: no modifica el juego");
    return true;
}

bool install(Engine& e, void* gameModule, unsigned attempt) {
    std::vector<Region> code = codeRegions(gameModule);
    std::optional<bool> found = locate(e, code, attempt);
    if (!found) return false;
    if (!*found) return true;
    reportTiming(e);

    const Profile& profile = e.profile;
    SizeSites sites = findSizeSites(code, e.log);
    if (!sites.function && !profile.pools.empty()) { safeMode(e, "funcion de tamano de pool no verificada"); return true; }

    std::optional<MemoryPlan> heap, stream;
    if (profile.heapMiB && !(heap = planHeap(code, profile.heapMiB, e.log))) { safeMode(e, "heap no verificado"); return true; }
    if (profile.streamMiB && !(stream = planStreaming(code, profile.streamMiB, e.log))) {
        safeMode(e, "reserva de streaming no verificada");
        return true;
    }
    std::uint64_t* budget = profile.textureMiB ? findBudgetTable(code, e.log) : nullptr;

    e.sizes.configure(profile.rules());
    bool sizing = installSizeHook(sites, e.sizes, e.log);
    if (!sizing && !profile.pools.empty()) { safeMode(e, "no se pudo enganchar el tamano de pool"); return true; }
    if (profile.census) {
        std::size_t count = 0;
        std::uint8_t* match = findUnique(code, signatures::PoolAllocate, &count);
        e.log.line("patron reserva de pool: %zu coincidencias", count);
        if (!match || !installAllocateHook(e.hooks, match - 6, e.watch)) e.log.line("censo de pools desactivado");
    }
    if (heap) applyAll(e, *heap, "heap", &Status::setHeap);
    if (stream) applyAll(e, *stream, "reserva de streaming", &Status::setStream);
    if (profile.textureMiB) raiseBudget(e.memory, budget, profile.textureMiB, e.log);

    if (profile.changesAnything()) e.status.set(channel::Active, "perfil " + profile.name);
    else e.status.set(channel::Observing, "perfil " + profile.name + ": solo observa");
    return true;
}
}
