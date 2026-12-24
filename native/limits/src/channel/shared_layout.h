#pragma once
#include <cstddef>
#include <cstdint>

// Contrato con el lector C# (src/enginelimits). Little-endian, sin relleno.
namespace ur::channel {
constexpr std::uint32_t Magic = 0x4C4C5255, Version = 1, Size = 16384;
constexpr std::size_t RowsOffset = 256, MaxRows = 64;
enum State : std::uint32_t { Starting = 0, Active = 1, SafeMode = 2, Observing = 3 };

#pragma pack(push, 1)
struct Header {
    std::uint32_t magic, version, size, sequence, state, poolCount;
    std::uint64_t privateBytes, vramUsed, vramBudget;
    std::uint32_t heapOriginalMiB, heapAppliedMiB, streamOriginalMiB, streamAppliedMiB;
    char reason[192];
};
struct Row {
    std::uint32_t hash;
    char name[44];
    std::uint32_t capOriginal, capRequested, capReal, used, peak, failures, itemSize, reserved;
};
#pragma pack(pop)

static_assert(offsetof(Header, privateBytes) == 24);
static_assert(offsetof(Header, heapOriginalMiB) == 48);
static_assert(offsetof(Header, reason) == 64);
static_assert(sizeof(Header) == RowsOffset);
static_assert(sizeof(Row) == 80);
static_assert(RowsOffset + MaxRows * sizeof(Row) <= Size);
}
