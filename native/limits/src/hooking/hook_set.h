#pragma once
#include <vector>

namespace ur {
// Ganchos de MinHook que se retiran juntos.
class HookSet {
public:
    HookSet();
    bool add(void* target, void* detour, void** original);
    void removeAll();
private:
    bool ready_;
    std::vector<void*> targets_;
};
}
