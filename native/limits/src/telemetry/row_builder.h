#pragma once
#include "channel/shared_layout.h"
#include "pools/census/allocate_watch.h"
#include "pools/global_pools.h"
#include "pools/resize/size_table.h"
#include <string>
#include <vector>

namespace ur {
// Junta lo leído de los pools globales, lo pedido al crear y lo visto al reservar en filas del canal.
class RowBuilder {
public:
    RowBuilder(const IMemory& memory, const GlobalPools& globals, const SizeTable& sizes, const AllocateWatch& watch,
               std::vector<std::string> names);
    std::vector<channel::Row> build() const;
private:
    const IMemory& memory_;
    const GlobalPools& globals_;
    const SizeTable& sizes_;
    const AllocateWatch& watch_;
    std::vector<std::string> names_;   // pools a listar además de los globales
};
}
