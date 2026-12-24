#include "scanning/pattern.h"
#include <cstdlib>
#include <cstring>

namespace ur {
Pattern::Pattern(const std::string& text) {
    for (std::size_t i = 0; i < text.size();) {
        if (text[i] == ' ') { ++i; continue; }
        std::size_t end = text.find(' ', i);
        if (end == std::string::npos) end = text.size();
        std::string token = text.substr(i, end - i);
        bytes_.push_back(token[0] == '?' ? -1 : static_cast<int>(std::strtoul(token.c_str(), nullptr, 16)));
        i = end;
    }
    while (anchor_ < bytes_.size() && bytes_[anchor_] < 0) ++anchor_;
    if (anchor_ == bytes_.size()) bytes_.clear();
}

std::vector<std::uint8_t*> Pattern::findAll(const std::vector<Region>& regions, std::size_t limit) const {
    std::vector<std::uint8_t*> found;
    if (!valid()) return found;
    for (const Region& region : regions) {
        if (region.size < bytes_.size()) continue;
        std::uint8_t* cursor = region.begin + anchor_;
        std::uint8_t* last = region.begin + region.size - bytes_.size() + anchor_;
        while (cursor <= last && found.size() < limit) {
            cursor = static_cast<std::uint8_t*>(std::memchr(cursor, bytes_[anchor_], last - cursor + 1));
            if (!cursor) break;
            std::uint8_t* start = cursor - anchor_;
            std::size_t i = 0;
            while (i < bytes_.size() && (bytes_[i] < 0 || start[i] == bytes_[i])) ++i;
            if (i == bytes_.size()) found.push_back(start);
            ++cursor;
        }
    }
    return found;
}

std::uint8_t* findUnique(const std::vector<Region>& regions, const std::string& pattern, std::size_t* count) {
    auto found = Pattern(pattern).findAll(regions);
    if (count) *count = found.size();
    return found.size() == 1 ? found.front() : nullptr;
}

std::uint8_t* followRel32(std::uint8_t* rel32) {
    std::int32_t offset;
    std::memcpy(&offset, rel32, sizeof offset);
    return rel32 + 4 + offset;
}

std::vector<std::uint8_t*> findCalls(const std::vector<Region>& regions, const std::uint8_t* target) {
    std::vector<std::uint8_t*> calls;
    for (const Region& region : regions) {
        if (region.size < 5) continue;
        for (std::size_t i = 0; i + 5 <= region.size; ++i)
            if (region.begin[i] == 0xE8 && followRel32(region.begin + i + 1) == target) calls.push_back(region.begin + i);
    }
    return calls;
}
}
