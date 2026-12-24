#include "startup/composition.h"
#include "safety/game_version.h"
#include "startup/early_trigger.h"
#include "startup/installer.h"
#include "startup/paths.h"
#include <windows.h>

namespace ur {
namespace {
constexpr const wchar_t* MappingName = L"Local\\UltimoRefugioLimits";
constexpr DWORD SampleMs = 1000;
constexpr unsigned ObserveAfterSamples = 30;   // para entonces el código ya está descifrado

struct Plugin {
    Paths paths;
    FileLog log;
    Profile profile;
    ProcessMemory memory;
    HookSet hooks;
    GlobalPools globals;
    SizeTable sizes;
    AllocateWatch watch;
    Status status;
    SharedWriter writer;
    RowBuilder rows;
    Sampler sampler;
    Engine engine;

    explicit Plugin(const Paths& p)
        : paths(p), log(p.log), profile(loadProfile(IniReader(readText(p.ini)))),
          rows(memory, globals, sizes, watch, listedPools()), sampler(status, rows, writer, log),
          engine{log, status, profile, memory, hooks, globals, sizes, watch} {}

    // Se listan siempre los mismos, amplíe o no el perfil, para comparar antes y después.
    std::vector<std::string> listedPools() const {
        std::vector<std::string> names = {"fraginstgta", "phInstGta", "CMoveObject", "AttachmentExtension", "CEvent",
                                          "ctasksequencelist", "CTask", "fwDynamicEntityComponent", "Dummy Object",
                                          "CScriptEntityExtension"};
        for (const PoolSetting& s : profile.pools) names.push_back(s.name);
        return names;
    }
};

Plugin* plugin = nullptr;   // vive lo que el proceso: los ganchos apuntan a él

bool onGame(unsigned attempt) {
    return install(plugin->engine, GetModuleHandleW(nullptr), attempt);
}

bool readOnly = false;

DWORD WINAPI sampleLoop(void*) {
    bool located = false;
    for (unsigned tick = 0;; ++tick) {
        if (readOnly && !located && tick >= ObserveAfterSamples)
            located = observe(plugin->engine, GetModuleHandleW(nullptr), tick - ObserveAfterSamples);
        plugin->sampler.sample();
        Sleep(SampleMs);
    }
}
}

void attach(void* pluginModule) {
    plugin = new Plugin(resolvePaths(pluginModule));
    Plugin& p = *plugin;
    std::string version = fileVersion(p.paths.exe);
    p.log.line("UltimoRefugioLimits; ejecutable %s; perfil %s; censo %d", version.c_str(), p.profile.name.c_str(),
               p.profile.census);
    for (const std::string& entry : p.profile.ignored) p.log.line("INI ignorado: %s", entry.c_str());
    if (!p.writer.open(p.paths.channelFile, MappingName)) p.log.line("sin canal con el mod");
    p.status.set(channel::Starting, "esperando al juego");

    if (version != SupportedVersion) p.status.set(channel::SafeMode, "version " + version + " no admitida");
    else if (p.profile.safeMode) p.status.set(channel::SafeMode, "ModoSeguro=1 en el INI");
    else if (!p.profile.changesAnything() && !p.profile.census) readOnly = true;
    else if (!installEarlyTrigger(p.hooks, GetModuleHandleW(nullptr), &onGame))
        p.status.set(channel::SafeMode, "no se pudo preparar el arranque");
    p.log.line("estado: %s", p.status.header().reason);

    HANDLE thread = CreateThread(nullptr, 0, &sampleLoop, nullptr, 0, nullptr);
    if (thread) CloseHandle(thread);
}
}
