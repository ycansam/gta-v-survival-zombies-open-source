#include "settings/ini_reader.h"
#include <cctype>
#include <cstdlib>
#include <sstream>

namespace ur {
namespace {
std::string trim(const std::string& s) {
    auto from = s.find_first_not_of(" \t\r\n"), to = s.find_last_not_of(" \t\r\n");
    return from == std::string::npos ? "" : s.substr(from, to - from + 1);
}
std::string lower(std::string s) {
    for (char& c : s) c = static_cast<char>(std::tolower(static_cast<unsigned char>(c)));
    return s;
}
}

IniReader::IniReader(const std::string& text) {
    std::istringstream in(text.rfind("\xEF\xBB\xBF", 0) == 0 ? text.substr(3) : text);
    std::string line, current;
    while (std::getline(in, line)) {
        line = trim(line.substr(0, line.find(';')));
        if (line.size() > 2 && line.front() == '[' && line.back() == ']') {
            current = lower(line.substr(1, line.size() - 2));
            continue;
        }
        auto equals = line.find('=');
        if (equals == std::string::npos) continue;
        std::string key = trim(line.substr(0, equals));
        sections_[current][lower(key)] = {key, trim(line.substr(equals + 1))};
    }
}

std::string IniReader::value(const std::string& section, const std::string& key, const std::string& fallback) const {
    auto s = sections_.find(lower(section));
    if (s == sections_.end()) return fallback;
    auto k = s->second.find(lower(key));
    return k == s->second.end() ? fallback : k->second.value;
}

long IniReader::number(const std::string& section, const std::string& key, long fallback) const {
    std::string text = value(section, key, "");
    char* end = nullptr;
    long parsed = std::strtol(text.c_str(), &end, 10);
    return !text.empty() && *end == '\0' ? parsed : fallback;
}

std::map<std::string, std::string> IniReader::section(const std::string& name) const {
    std::map<std::string, std::string> out;
    auto s = sections_.find(lower(name));
    if (s != sections_.end())
        for (const auto& [_, item] : s->second) out[item.key] = item.value;
    return out;
}
}
