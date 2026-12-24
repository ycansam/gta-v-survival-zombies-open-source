#pragma once
#include "pools/resize/size_table.h"
#include "settings/ini_reader.h"
#include <string>
#include <vector>

namespace ur {
struct PoolSetting {
    std::string name;
    std::uint32_t value;
};

struct Profile {
    std::string name = "diagnostico";
    bool safeMode = false, census = false;
    std::uint32_t heapMiB = 0, streamMiB = 0, textureMiB = 0;   // 0: no tocar
    std::vector<PoolSetting> pools;
    std::vector<std::string> ignored;                           // entradas rechazadas, para el registro

    bool changesAnything() const { return heapMiB || streamMiB || textureMiB || !pools.empty(); }
    std::vector<SizeRule> rules() const;
};

// Límites propios del plugin, se pida lo que se pida en el INI.
constexpr std::uint32_t MaxHeapMiB = 2047, MaxStreamMiB = 2047, MaxTextureMiB = 4096, MaxPoolSize = 100000;

Profile loadProfile(const IniReader& ini);
}
