#pragma once
#include "hooking/hook_set.h"
#include "logging/log.h"
#include "pools/census/allocate_watch.h"
#include "pools/global_pools.h"
#include "pools/resize/size_table.h"
#include "settings/profile.h"
#include "telemetry/sampler.h"

namespace ur {
struct Engine {
    ILog& log;
    Status& status;
    const Profile& profile;
    const IMemory& memory;
    HookSet& hooks;
    GlobalPools& globals;
    SizeTable& sizes;
    AllocateWatch& watch;
};

// Primero comprueba todo lo que va a escribir; si algo no cuadra, modo seguro y no escribe nada.
// Falso si el código del juego todavía no se puede reconocer (hay que reintentar).
// Solo lectura: localiza los pools sin enganchar ni escribir nada.
bool observe(Engine& e, void* gameModule, unsigned attempt);

bool install(Engine& engine, void* gameModule, unsigned attempt);
}
