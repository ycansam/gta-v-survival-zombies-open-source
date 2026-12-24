#pragma once
#include "hooking/hook_set.h"

namespace ur {
// Llama a 'run' desde el hilo del juego en sus primeras consultas de hora, hasta que devuelva verdadero.
// Es la técnica de RageOpenV: ocurre ya con el código descifrado y antes de crear los pools.
bool installEarlyTrigger(HookSet& hooks, void* gameModule, bool (*run)(unsigned attempt));
}
