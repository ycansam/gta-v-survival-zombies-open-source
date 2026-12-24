#include "scanning/image.h"
#include <windows.h>

namespace ur {
std::vector<Region> codeRegions(void* module) {
    auto base = static_cast<std::uint8_t*>(module);
    auto dos = reinterpret_cast<IMAGE_DOS_HEADER*>(base);
    auto nt = reinterpret_cast<IMAGE_NT_HEADERS*>(base + dos->e_lfanew);
    std::vector<Region> regions;
    IMAGE_SECTION_HEADER* section = IMAGE_FIRST_SECTION(nt);
    for (unsigned i = 0; i < nt->FileHeader.NumberOfSections; ++i, ++section) {
        if (!(section->Characteristics & IMAGE_SCN_MEM_EXECUTE)) continue;
        std::uint8_t* at = base + section->VirtualAddress;
        std::uint8_t* end = at + section->Misc.VirtualSize;
        while (at < end) {
            MEMORY_BASIC_INFORMATION info;
            if (!VirtualQuery(at, &info, sizeof info)) break;
            std::uint8_t* next = static_cast<std::uint8_t*>(info.BaseAddress) + info.RegionSize;
            if (next > end) next = end;
            bool readable = info.State == MEM_COMMIT && !(info.Protect & (PAGE_NOACCESS | PAGE_GUARD | PAGE_EXECUTE));
            if (readable) {
                if (!regions.empty() && regions.back().begin + regions.back().size == at) regions.back().size += next - at;
                else regions.push_back({at, static_cast<std::size_t>(next - at)});
            }
            at = next;
        }
    }
    return regions;
}
}
