#include "safety/memory.h"
#include <windows.h>

namespace ur {
bool ProcessMemory::read(const void* from, void* to, std::size_t bytes) const {
    SIZE_T done = 0;
    return from && ReadProcessMemory(GetCurrentProcess(), from, to, bytes, &done) && done == bytes;
}
}
