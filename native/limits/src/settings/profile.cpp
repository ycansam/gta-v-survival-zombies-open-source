#include "settings/profile.h"
#include "pools/joaat.h"
#include <algorithm>

namespace ur {
std::vector<SizeRule> Profile::rules() const {
    std::vector<SizeRule> out;
    for (const PoolSetting& p : pools) out.push_back({joaat(p.name), p.value});
    return out;
}

Profile loadProfile(const IniReader& ini) {
    Profile p;
    p.name = ini.value("General", "Perfil", "diagnostico");
    p.safeMode = ini.number("General", "ModoSeguro", 0) != 0;
    p.census = ini.number("General", "Censo", 0) != 0;
    if (p.name == "diagnostico") return p;   // nunca cambia nada

    auto megabytes = [&](const char* key, long limit) {
        long v = ini.number("Memoria." + p.name, key, 0);
        return static_cast<std::uint32_t>(std::clamp(v, 0L, limit));
    };
    p.heapMiB = megabytes("HeapMiB", MaxHeapMiB);
    p.streamMiB = megabytes("ReservaStreamingMiB", MaxStreamMiB);
    p.textureMiB = megabytes("PresupuestoTexturasMiB", MaxTextureMiB);

    for (const auto& [name, text] : ini.section("Perfil." + p.name)) {
        long value = ini.number("Perfil." + p.name, name, 0);
        if (value < 1 || value > static_cast<long>(MaxPoolSize) || ownedByScriptHook(joaat(name)))
            p.ignored.push_back(name + "=" + text);
        else
            p.pools.push_back({name, static_cast<std::uint32_t>(value)});
    }
    return p;
}
}
