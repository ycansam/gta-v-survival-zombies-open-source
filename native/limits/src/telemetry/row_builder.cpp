#include "telemetry/row_builder.h"
#include "pools/joaat.h"
#include <algorithm>
#include <cstdio>
#include <cstring>

namespace ur {
namespace {
struct Census {
    const void* pool;
    PoolState state;
    std::uint32_t peak, failures;
    bool listed;
};

channel::Row named(const char* name) {
    channel::Row row{};
    row.hash = joaat(name);
    std::snprintf(row.name, sizeof row.name, "%s", name);
    return row;
}

void addRequest(channel::Row& row, const SizeTable& sizes) {
    SizeRequest request;
    if (!sizes.find(row.hash, request)) return;
    row.capOriginal = request.original;
    row.capRequested = request.requested;
}

void addState(channel::Row& row, const Census& c) {
    row.capReal = c.state.capacity;
    row.used = c.state.used;
    row.itemSize = c.state.itemSize;
    row.peak = std::max(c.peak, c.state.used);
    row.failures = c.failures;
}
}

RowBuilder::RowBuilder(const IMemory& memory, const GlobalPools& globals, const SizeTable& sizes,
                       const AllocateWatch& watch, std::vector<std::string> names)
    : memory_(memory), globals_(globals), sizes_(sizes), watch_(watch), names_(std::move(names)) {}

std::vector<channel::Row> RowBuilder::build() const {
    std::vector<Census> census;
    for (std::size_t i = 0; i < AllocateWatch::Slots; ++i) {
        SeenPool seen;
        if (!watch_.slot(i, seen)) continue;
        if (auto state = readBasePool(memory_, seen.pool)) census.push_back({seen.pool, *state, seen.peak, seen.failures, false});
    }

    std::vector<channel::Row> rows;
    for (const GlobalPool& global : globals_.all()) {
        channel::Row row = named(global.name);
        addRequest(row, sizes_);
        const void* address = globals_.address(memory_, global);
        auto state = address ? (global.allocator ? readAllocatorPool(memory_, address) : readBasePool(memory_, address))
                             : std::nullopt;
        if (state) {
            Census c{address, *state, 0, 0, false};
            for (Census& seen : census)
                if (seen.pool == address) { seen.listed = true; c.peak = seen.peak; c.failures = seen.failures; }
            addState(row, c);
        }
        rows.push_back(row);
    }

    for (const std::string& name : names_) {
        channel::Row row = named(name.c_str());
        bool present = std::any_of(rows.begin(), rows.end(), [&](const channel::Row& r) { return r.hash == row.hash; });
        if (present) continue;
        addRequest(row, sizes_);
        if (!row.capRequested) continue;
        // La capacidad real solo se atribuye si un único pool visto coincide con lo pedido.
        Census* match = nullptr;
        int matches = 0;
        for (Census& seen : census)
            if (!seen.listed && seen.state.capacity == row.capRequested) { match = &seen; ++matches; }
        if (matches == 1) { addState(row, *match); match->listed = true; }
        rows.push_back(row);
    }

    // Pools sin nombre que están casi llenos o han fallado: son los candidatos a ser el límite.
    for (const Census& c : census) {
        if (rows.size() >= channel::MaxRows) break;
        std::uint32_t top = std::max(c.peak, c.state.used);
        if (c.listed || (!c.failures && top * 10ull < c.state.capacity * 9ull)) continue;
        channel::Row row{};
        std::snprintf(row.name, sizeof row.name, "cap%u_item%u", c.state.capacity, c.state.itemSize);
        addState(row, c);
        rows.push_back(row);
    }
    if (rows.size() > channel::MaxRows) rows.resize(channel::MaxRows);
    return rows;
}
}
