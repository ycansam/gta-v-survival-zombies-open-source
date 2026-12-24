#pragma once
#include <atomic>
#include <cstdint>
#include <vector>

namespace ur {
struct SizeRule {
    std::uint32_t hash, value;
};

struct SizeRequest {
    std::uint32_t hash, original, requested;
};

// Decide el tamaño de cada pool (máximo entre el del juego y el del perfil) y anota lo pedido.
class SizeTable {
public:
    void configure(std::vector<SizeRule> rules);   // antes de instalar el gancho
    std::int64_t decide(std::uint32_t hash, std::int64_t original);
    bool find(std::uint32_t hash, SizeRequest& out) const;
    std::size_t requestsSeen() const;
private:
    static constexpr std::size_t Slots = 1024;
    struct Entry {
        std::atomic<std::uint32_t> hash{0}, original{0}, requested{0};
    };
    std::vector<SizeRule> rules_;
    Entry entries_[Slots];
};

// Los handles de script los fija ScriptHookV (3072): ampliarlos sin conocer sus arrays no es seguro.
bool ownedByScriptHook(std::uint32_t hash);
}
