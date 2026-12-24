#include "pools/resize/size_table.h"
#include "pools/joaat.h"

namespace ur {
bool ownedByScriptHook(std::uint32_t hash) {
    return hash == joaat("fwscriptguid") || hash == joaat("CScriptEntityExtension");
}

void SizeTable::configure(std::vector<SizeRule> rules) {
    rules_ = std::move(rules);
}

std::int64_t SizeTable::decide(std::uint32_t hash, std::int64_t original) {
    std::int64_t result = original;
    // Un tamaño 0 significa que el juego no crea ese pool: se respeta.
    if (original > 0 && !ownedByScriptHook(hash))
        for (const SizeRule& rule : rules_)
            if (rule.hash == hash && rule.value > result) result = rule.value;
    for (std::size_t probe = 0; hash && probe < Slots; ++probe) {
        Entry& e = entries_[(hash + probe) % Slots];
        std::uint32_t current = e.hash.load();
        if (!current && e.hash.compare_exchange_strong(current, hash)) current = hash;
        if (current != hash) continue;
        e.original.store(static_cast<std::uint32_t>(original));
        e.requested.store(static_cast<std::uint32_t>(result));
        break;
    }
    return result;
}

bool SizeTable::find(std::uint32_t hash, SizeRequest& out) const {
    for (std::size_t probe = 0; hash && probe < Slots; ++probe) {
        const Entry& e = entries_[(hash + probe) % Slots];
        std::uint32_t current = e.hash.load();
        if (!current) return false;
        if (current != hash) continue;
        out = {hash, e.original.load(), e.requested.load()};
        return true;
    }
    return false;
}

std::size_t SizeTable::requestsSeen() const {
    std::size_t n = 0;
    for (const Entry& e : entries_) n += e.hash.load() != 0;
    return n;
}
}
