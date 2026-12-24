#pragma once
#include <cstdint>

struct IDXGIAdapter3;

namespace ur {
std::uint64_t privateBytes();

// VRAM de este proceso y presupuesto del adaptador con más memoria dedicada.
class VideoMemory {
public:
    ~VideoMemory();
    bool query(std::uint64_t& used, std::uint64_t& budget);
private:
    IDXGIAdapter3* adapter_ = nullptr;
    bool tried_ = false;
};
}
