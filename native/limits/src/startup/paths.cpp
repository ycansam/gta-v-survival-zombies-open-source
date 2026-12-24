#include "startup/paths.h"
#include <windows.h>
#include <cstdio>

namespace ur {
namespace {
std::wstring modulePath(HMODULE module) {
    wchar_t buffer[MAX_PATH] = {};
    GetModuleFileNameW(module, buffer, MAX_PATH);
    return buffer;
}
std::wstring folder(const std::wstring& path) {
    return path.substr(0, path.find_last_of(L"\\/") + 1);
}
}

Paths resolvePaths(void* pluginModule) {
    Paths p;
    p.exe = modulePath(nullptr);
    std::wstring game = folder(p.exe);
    p.ini = folder(modulePath(static_cast<HMODULE>(pluginModule))) + L"UltimoRefugioLimits.ini";
    p.log = game + L"UltimoRefugioLimits.log";
    CreateDirectoryW((game + L"scripts").c_str(), nullptr);
    CreateDirectoryW((game + L"scripts\\UltimoRefugio").c_str(), nullptr);
    p.channelFile = game + L"scripts\\UltimoRefugio\\limites.bin";
    return p;
}

std::string readText(const std::wstring& path) {
    std::FILE* file = _wfopen(path.c_str(), L"rb");
    if (!file) return {};
    std::string text;
    char chunk[4096];
    for (std::size_t n; (n = std::fread(chunk, 1, sizeof chunk, file)) > 0;) text.append(chunk, n);
    std::fclose(file);
    return text;
}
}
