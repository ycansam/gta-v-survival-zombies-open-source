#pragma once
#include <atomic>
#include <cstdint>

namespace ur {
struct SeenPool {
    const void* pool;
    std::uint32_t peak, failures;
};

// Pools vistos al reservar. Se llama desde cualquier hilo del juego: solo atómicos, sin memoria dinámica.
class AllocateWatch {
public:
    static constexpr std::size_t Slots = 2048;
    void note(const void* pool, std::uint32_t used, bool failed);
    bool slot(std::size_t index, SeenPool& out) const;
private:
    struct Entry {
        std::atomic<const void*> pool{nullptr};
        std::atomic<std::uint32_t> peak{0}, failures{0};
    };
    Entry entries_[Slots];
};
}
