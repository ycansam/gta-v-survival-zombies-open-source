#pragma once
#include "hooking/hook_set.h"
#include "pools/census/allocate_watch.h"

namespace ur {
// Engancha rage::fwBasePool::Allocate y anota pico y reservas fallidas. No cambia el resultado.
bool installAllocateHook(HookSet& hooks, void* function, AllocateWatch& watch);
}
