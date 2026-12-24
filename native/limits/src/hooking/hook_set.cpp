#include "hooking/hook_set.h"
#include <MinHook.h>

namespace ur {
HookSet::HookSet() {
    MH_STATUS status = MH_Initialize();
    ready_ = status == MH_OK || status == MH_ERROR_ALREADY_INITIALIZED;
}

bool HookSet::add(void* target, void* detour, void** original) {
    if (!ready_ || MH_CreateHook(target, detour, original) != MH_OK) return false;
    if (MH_EnableHook(target) != MH_OK) {
        MH_RemoveHook(target);
        return false;
    }
    targets_.push_back(target);
    return true;
}

void HookSet::removeAll() {
    for (void* target : targets_) {
        MH_DisableHook(target);
        MH_RemoveHook(target);
    }
    targets_.clear();
}
}
