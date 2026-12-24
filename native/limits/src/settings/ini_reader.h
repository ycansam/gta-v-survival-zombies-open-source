#pragma once
#include <map>
#include <string>

namespace ur {
// INI mínimo: secciones, clave=valor y comentarios con ';'. Claves sin distinguir mayúsculas.
class IniReader {
public:
    explicit IniReader(const std::string& text);
    std::string value(const std::string& section, const std::string& key, const std::string& fallback) const;
    long number(const std::string& section, const std::string& key, long fallback) const;
    // Claves de una sección con su escritura original.
    std::map<std::string, std::string> section(const std::string& name) const;
private:
    struct Item { std::string key, value; };
    std::map<std::string, std::map<std::string, Item>> sections_;
};
}
