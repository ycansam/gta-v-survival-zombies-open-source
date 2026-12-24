#pragma once
#include <string>

namespace ur {
struct Paths {
    std::wstring exe, ini, log, channelFile;
};
Paths resolvePaths(void* pluginModule);
std::string readText(const std::wstring& path);
}
