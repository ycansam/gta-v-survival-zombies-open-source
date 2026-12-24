#pragma once
#include <string>

namespace ur {
constexpr const char* SupportedVersion = "1.0.3889.0";

// Versión de archivo del ejecutable; vacía si no se puede leer.
std::string fileVersion(const std::wstring& path);
}
